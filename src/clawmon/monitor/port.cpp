/*
clawmon - print to file with automatic filename assignment
Copyright (C) 2023 // Andrew Hess // clawSoft

MFILEMON - print to file with automatic filename assignment
Copyright (C) 2007-2015 Monti Lorenzo

This program is free software; you can redistribute it and/or
modify it under the terms of the GNU General Public License
as published by the Free Software Foundation; either version 2
of the License, or (at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program; if not, write to the Free Software
Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA  02110-1301, USA.
*/

#include "stdafx.h"
#include "port.h"
#include "log.h"
#include <string>
#include <vector>
#include <Shlobj.h>
#include <aclapi.h>
#include <wtsapi32.h>
#pragma comment(lib, "wtsapi32.lib")
#include <limits.h>
#include "..\common\autoclean.h"
#include "..\common\defs.h"
#include "..\common\monutils.h"

//-------------------------------------------------------------------------------------
//The user name and computer name of a print job are supplied by the (possibly remote)
//client. They are used to build file system paths and are written into the job's
//.inf control file, so they must never be trusted blindly.
static BOOL IsSafePathComponent(LPCWSTR szValue)
{
	if (!szValue || !*szValue)
		return FALSE;

	size_t len = wcslen(szValue);
	if (len > 64)
		return FALSE;

	if (wcscmp(szValue, L".") == 0 || wcscmp(szValue, L"..") == 0)
		return FALSE;

	for (LPCWSTR p = szValue; *p; ++p)
	{
		if (*p < 0x20 || wcschr(L"\\/:*?\"<>|", *p) != NULL)
			return FALSE;
	}

	return TRUE;
}

//-------------------------------------------------------------------------------------
//Values written with WritePrivateProfileString must not contain line breaks, otherwise
//a value (e.g. the document title) could inject additional keys or sections.
static std::wstring SanitizeIniValue(LPCWSTR szValue)
{
	std::wstring result = szValue ? szValue : L"";
	for (size_t i = 0; i < result.size(); ++i)
	{
		if (result[i] == L'\r' || result[i] == L'\n' || result[i] == L'\0')
			result[i] = L' ';
	}
	return result;
}

//-------------------------------------------------------------------------------------
//A directory is trusted if it is a real directory (no junction / symbolic link) that is
//owned by SYSTEM or the Administrators group, i.e. it was not planted by a normal user.
static BOOL IsTrustedDirectory(LPCWSTR szPath)
{
	DWORD dwAttr = GetFileAttributesW(szPath);
	if (dwAttr == INVALID_FILE_ATTRIBUTES ||
		(dwAttr & FILE_ATTRIBUTE_DIRECTORY) == 0 ||
		(dwAttr & FILE_ATTRIBUTE_REPARSE_POINT) != 0)
		return FALSE;

	PSID pOwner = NULL;
	PSECURITY_DESCRIPTOR pSD = NULL;
	if (GetNamedSecurityInfoW((LPWSTR)szPath, SE_FILE_OBJECT, OWNER_SECURITY_INFORMATION,
		&pOwner, NULL, NULL, NULL, &pSD) != ERROR_SUCCESS)
		return FALSE;

	BOOL bTrusted = pOwner != NULL &&
		(IsWellKnownSid(pOwner, WinLocalSystemSid) || IsWellKnownSid(pOwner, WinBuiltinAdministratorsSid));

	LocalFree(pSD);
	return bTrusted;
}

//-------------------------------------------------------------------------------------
static BOOL EnablePrivilege(
	HANDLE hToken,                      // access token handle
	LPCWSTR lpszPrivilege,              // name of privilege to enable/disable
	BOOL bEnablePrivilege,              // to enable or disable privilege
	PTOKEN_PRIVILEGES PreviousState		// previous state
)
{
	TOKEN_PRIVILEGES tp;
	LUID luid;

	if (!LookupPrivilegeValueW(NULL, lpszPrivilege, &luid))
	{
		return FALSE;
	}

	tp.PrivilegeCount = 1;
	tp.Privileges[0].Luid = luid;
	if (bEnablePrivilege)
		tp.Privileges[0].Attributes = SE_PRIVILEGE_ENABLED;
	else
		tp.Privileges[0].Attributes = 0;

	DWORD Size = sizeof(TOKEN_PRIVILEGES);
	// Enable the privilege or disable all privileges.
	if (!AdjustTokenPrivileges(hToken, FALSE, &tp, sizeof(TOKEN_PRIVILEGES),
		PreviousState, &Size))
	{
		return FALSE;
	}

	if (GetLastError() == ERROR_NOT_ALL_ASSIGNED)
	{
		return FALSE;
	}

	return TRUE;
}

//-------------------------------------------------------------------------------------
static BOOL GetPrimaryToken(LPWSTR lpszUsername, LPWSTR lpszDomain, LPWSTR lpszPassword,
	PHANDLE phToken, BOOL* bRestrictedToken)
{
	DWORD dwLength;
	*bRestrictedToken = FALSE;

	return LogonUserW(lpszUsername, lpszDomain, lpszPassword, LOGON32_LOGON_INTERACTIVE,
		LOGON32_PROVIDER_DEFAULT, phToken);
}

//-------------------------------------------------------------------------------------
CPort::CPort()
{
	Initialize();
}

//-------------------------------------------------------------------------------------
CPort::CPort(LPCWSTR szPortName)
{
	Initialize(szPortName);
}

//-------------------------------------------------------------------------------------
CPort::CPort(LPPORTCONFIG pPortConfig)
{
	Initialize(pPortConfig);
}

//-------------------------------------------------------------------------------------
void CPort::Initialize()
{
	*m_szPortName = L'\0';
	*m_szOutputPath = L'\0';
	m_szPrinterName = NULL;
	m_cchPrinterName = 0;
	m_pPattern = NULL;
	m_bOverwrite = FALSE;
	m_pUserCommand = NULL;
	*m_szExecPath = L'\0';
	m_bWaitTermination = FALSE;
	m_dwWaitTimeout = 0;
	m_bPipeData = FALSE;
	m_bHideProcess = FALSE;
	m_bRunAsPUser = TRUE;
	*m_szFileName = L'\0';
	m_hFile = INVALID_HANDLE_VALUE;
	m_hWriteThread = NULL;
	m_hWorkEvt = NULL;
	m_hDoneEvt = NULL;
	m_nJobId = 0;
	m_pJobInfo1 = NULL;
	m_pJobInfo2 = NULL;
	m_cbJobInfo1 = 0;
	m_cbJobInfo2 = 0;
	m_bPipeActive = FALSE;
	InitializeCriticalSection(&m_threadData.csBuffer);
	*m_szUser = L'\0';
	wcscpy_s(m_szDomain, LENGTHOF(m_szDomain), L".");
	*m_szPassword = L'\0';
	m_hToken = NULL;
	m_bRestrictedToken = FALSE;
	m_bLogonInvalidated = TRUE;
	m_bSpoolInUserProfile = FALSE;
	m_bNetworkJob = FALSE;
	*infpath = L'\0';
	*pspath = L'\0';
}

//-------------------------------------------------------------------------------------
void CPort::Initialize(LPCWSTR szPortName)
{
	Initialize();
	//_TRUNCATE: a string that is too long (or has no end) is cut, it must never terminate the spooler
	wcsncpy_s(m_szPortName, LENGTHOF(m_szPortName), szPortName, _TRUNCATE);
}

//-------------------------------------------------------------------------------------
void CPort::Initialize(LPPORTCONFIG pConfig)
{
	Initialize(pConfig->szPortName);
	wcsncpy_s(m_szOutputPath, LENGTHOF(m_szOutputPath), pConfig->szOutputPath, _TRUNCATE);
	SetFilePatternString(pConfig->szFilePattern);
	m_bOverwrite = pConfig->bOverwrite;
	SetUserCommandString(pConfig->szUserCommandPattern);
	wcsncpy_s(m_szExecPath, LENGTHOF(m_szExecPath), pConfig->szExecPath, _TRUNCATE);
	m_bWaitTermination = pConfig->bWaitTermination;
	m_dwWaitTimeout = pConfig->dwWaitTimeout;
	if (m_dwWaitTimeout > 4294967)
		m_dwWaitTimeout = 4294967;
	m_bPipeData = pConfig->bPipeData;
	m_bHideProcess = pConfig->bHideProcess;
	m_bRunAsPUser = pConfig->bRunAsPUser;
	wcsncpy_s(m_szUser, LENGTHOF(m_szUser), pConfig->szUser, _TRUNCATE);
	Trim(m_szUser);
	wcsncpy_s(m_szDomain, LENGTHOF(m_szDomain), pConfig->szDomain, _TRUNCATE);
	Trim(m_szDomain);
	if (!*m_szDomain)
		wcscpy_s(m_szDomain, LENGTHOF(m_szDomain), L".");
	wcsncpy_s(m_szPassword, LENGTHOF(m_szPassword), pConfig->szPassword, _TRUNCATE);

	g_pLog->Log(LOGLEVEL_ALL, L"Initializing port %s", m_szPortName);
	g_pLog->Log(LOGLEVEL_ALL, L" Output path:      %s", m_szOutputPath);
	g_pLog->Log(LOGLEVEL_ALL, L" File pattern:     %s", pConfig->szFilePattern);
	g_pLog->Log(LOGLEVEL_ALL, L" Overwrite:        %s", (m_bOverwrite ? szTrue : szFalse));
	g_pLog->Log(LOGLEVEL_ALL, L" User command:     %s", pConfig->szUserCommandPattern);
	g_pLog->Log(LOGLEVEL_ALL, L" Execute from:     %s", m_szExecPath);
	g_pLog->Log(LOGLEVEL_ALL, L" Wait termination: %s", (m_bWaitTermination ? szTrue : szFalse));
	g_pLog->Log(LOGLEVEL_ALL, L" Wait timeout:     %u", m_dwWaitTimeout);
	g_pLog->Log(LOGLEVEL_ALL, L" Use pipe:         %s", (m_bPipeData ? szTrue : szFalse));
	g_pLog->Log(LOGLEVEL_ALL, L" Run as:           %s\\%s", m_szDomain, m_szUser);
}

//-------------------------------------------------------------------------------------
CPort::~CPort()
{
	if (m_pPattern)
		delete m_pPattern;

	if (m_pUserCommand)
		delete m_pUserCommand;

	if (m_szPrinterName)
		delete[] m_szPrinterName;

	if (m_pJobInfo1)
		delete[] m_pJobInfo1;

	if (m_pJobInfo2)
		delete[] m_pJobInfo2;

	if (m_hWriteThread)
	{
		EnterCriticalSection(&m_threadData.csBuffer);
		m_threadData.lpBuffer = NULL;
		LeaveCriticalSection(&m_threadData.csBuffer);
		SetEvent(m_hWorkEvt);
		//never wait without limit here: if the write thread can't answer, unloading the monitor would hang
		if (WaitForSingleObject(m_hDoneEvt, 5000) != WAIT_OBJECT_0)
			TerminateThread(m_hWriteThread, 1);
		CloseHandle(m_hWriteThread);
		m_hWriteThread = NULL;
	}

	if (m_hWorkEvt)
		CloseHandle(m_hWorkEvt);

	if (m_hDoneEvt)
		CloseHandle(m_hDoneEvt);

	DeleteCriticalSection(&m_threadData.csBuffer);
}

//-------------------------------------------------------------------------------------
void CPort::SetFilePatternString(LPCWSTR szPattern)
{
	if (m_pPattern)
		delete m_pPattern;

	m_pPattern = new CPattern(szPattern, this, FALSE);
}

//-------------------------------------------------------------------------------------
void CPort::SetUserCommandString(LPCWSTR szPattern)
{
	if (m_pUserCommand)
		delete m_pUserCommand;

	m_pUserCommand = new CPattern(szPattern, this, TRUE);
}

//-------------------------------------------------------------------------------------
LPCWSTR CPort::FilePattern() const
{
	if (m_pPattern)
		return m_pPattern->PatternString();
	else
		return CPattern::szDefaultFilePattern;
}

//-------------------------------------------------------------------------------------
LPCWSTR CPort::UserCommandPattern() const
{
	if (m_pUserCommand)
		return m_pUserCommand->PatternString();
	else
		return CPattern::szDefaultUserCommand;
}

//-------------------------------------------------------------------------------------
BOOL CPort::StartJob(DWORD nJobId, LPWSTR szJobTitle, LPWSTR szPrinterName)
{
	UNREFERENCED_PARAMETER(szJobTitle);

	if (!m_pPattern)
		return FALSE;

	m_nJobId = nJobId;

	m_pPattern->Reset();

	//retrieve job info
	DWORD cbNeeded;

	CPrinterHandle printer(szPrinterName);

	if (!printer.Handle())
	{
		g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::StartJob: OpenPrinterW failed (%i)", GetLastError());
		return FALSE;
	}

	//JOB_INFO_1
	GetJobW(printer, nJobId, 1, NULL, 0, &cbNeeded);

	if (!m_pJobInfo1 || m_cbJobInfo1 < cbNeeded)
	{
		if (m_pJobInfo1)
			delete[] m_pJobInfo1;

		m_cbJobInfo1 = cbNeeded;
		m_pJobInfo1 = (JOB_INFO_1W*)new BYTE[cbNeeded];
	}

	if (!GetJobW(printer, nJobId, 1, (LPBYTE)m_pJobInfo1, m_cbJobInfo1, &cbNeeded))
	{
		g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::StartJob: GetJobW failed (%i)", GetLastError());
		return FALSE;
	}

	//JOB_INFO_2
	GetJobW(printer, nJobId, 2, NULL, 0, &cbNeeded);

	if (!m_pJobInfo2 || m_cbJobInfo2 < cbNeeded)
	{
		if (m_pJobInfo2)
			delete[] m_pJobInfo2;

		m_cbJobInfo2 = cbNeeded;
		m_pJobInfo2 = (JOB_INFO_2W*)new BYTE[cbNeeded];
	}

	if (!GetJobW(printer, nJobId, 2, (LPBYTE)m_pJobInfo2, m_cbJobInfo2, &cbNeeded))
	{
		g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::StartJob: GetJobW failed (%i)", GetLastError());
		return FALSE;
	}

	//determine if a job was submitted locally by comparing local netbios name
	//with that stored into m_pJobInfo
	WCHAR szComputerName[256];
	DWORD nSize = LENGTHOF(szComputerName);

	GetComputerNameW(szComputerName, &nSize);

	m_bJobIsLocal = (
		m_pJobInfo1 &&
		(
			//the machine names are exactly the same...
			_wcsicmp(szComputerName, m_pJobInfo1->pMachineName) == 0 ||
			(
				//...or we have two extra \\ in the machine name provided by the spooler
				*m_pJobInfo1->pMachineName &&
				m_pJobInfo1->pMachineName[0] == L'\\' &&
				m_pJobInfo1->pMachineName[1] == L'\\' &&
				_wcsicmp(szComputerName, m_pJobInfo1->pMachineName + 2) == 0
				)
			)
		);

	//copy printer name locally
	size_t len = wcslen(szPrinterName) + 1;

	if (!m_szPrinterName || m_cchPrinterName < len)
	{
		if (m_szPrinterName)
			delete[] m_szPrinterName;

		m_cchPrinterName = (DWORD)len;
		m_szPrinterName = new WCHAR[len];
	}

	wcscpy_s(m_szPrinterName, m_cchPrinterName, szPrinterName);

	//event to signal work to be done
	if (!m_hWorkEvt)
		if ((m_hWorkEvt = CreateEventW(NULL, FALSE, FALSE, NULL)) == NULL)
		{
			g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::StartJob: CreateEventW failed (%i)", GetLastError());
			return FALSE;
		}

	//event to signal work has been done
	if (!m_hDoneEvt)
		if ((m_hDoneEvt = CreateEventW(NULL, FALSE, FALSE, NULL)) == NULL)
		{
			g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::StartJob: CreateEventW failed (%i)", GetLastError());
			return FALSE;
		}

	//the writing thread - since we can't create an "overlapped pipe"
	//we use threads to mimick overlapped I/O, to avoid "waiting forever"
	//on a write to a broken pipe
	if (!m_hWriteThread)
	{
		DWORD dwId = 0;
		m_threadData.pPort = this;
		if ((m_hWriteThread = CreateThread(NULL, 0, WriteThreadProc, (LPVOID)&m_threadData, 0, &dwId)) == NULL)
			return FALSE;
		g_pLog->Log(LOGLEVEL_ALL, L"Worker thread started (id: 0x%0.8X)", dwId);
	}

	return TRUE;
}

//-------------------------------------------------------------------------------------
DWORD CPort::CreateOutputFile()
{
	if (!m_pPattern)
		return ERROR_CAN_NOT_COMPLETE;

	/*start composing the output filename*/
	wcscpy_s(m_szFileName, LENGTHOF(m_szFileName), m_szOutputPath);

	/*append a backslash*/
	size_t pos = wcslen(m_szFileName);
	if (pos == 0 || m_szFileName[pos - 1] != L'\\')
	{
		wcscat_s(m_szFileName, LENGTHOF(m_szFileName), L"\\");
		pos++;
	}

	/*the search algorithm uses search strings from "search fields", if any*/
	WCHAR szSearchPath[MAX_PATH + 1];
	wcscpy_s(szSearchPath, LENGTHOF(szSearchPath), m_szFileName);

	/*the user name is supplied by the (possibly remote) client and becomes part of the
	spool path and of the command line, reject anything that is not a plain name*/
	if (!IsSafePathComponent(UserName()))
	{
		g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::CreateOutputFile: rejected job with invalid user name");
		return ERROR_INVALID_PARAMETER;
	}

	/*determine the spool directory - this has to be done as SYSTEM, because the
	processes of the printing user have to be enumerated*/
	HANDLE hUserToken = get_token_for_user(UserName());
	SetHomeDirectory(hUserToken);

	if (m_hToken)
	{
		if (!ImpersonateLoggedOnUser(m_hToken))
		{
			DWORD dwErr = GetLastError();
			g_pLog->Log(LOGLEVEL_ERRORS, L"CPort::CreateOutputFile: ImpersonateLoggedOnUser failed (%i)", dwErr);
			if (hUserToken)
				CloseHandle(hUserToken);
			return dwErr;
		}
	}

	/*the spool directory inside the user's profile is writable by the user: create
	directories and files with the user's rights, so that a junction or symbolic link
	planted there can't redirect file operations performed as SYSTEM*/
	BOOL bImpersonatingJobUser = FALSE;
	if (!m_hToken && m_bSpoolInUserProfile)
	{
		if (!ImpersonateLoggedOnUser(hUserToken))
		{
			DWORD dwErr = GetLastError();
			g_pLog->Log(LOGLEVEL_ERRORS, L"CPort::CreateOutputFile: ImpersonateLoggedOnUser (job user) failed (%i)", dwErr);
			CloseHandle(hUserToken);
			return dwErr;
		}
		bImpersonatingJobUser = TRUE;
	}

	DWORD dwRet = ERROR_SUCCESS;
	DWORD dwCreationDisposition;

	if (m_bOverwrite)
		dwCreationDisposition = CREATE_ALWAYS; // request that a new file be created
	else
		dwCreationDisposition = CREATE_NEW; // request that we're also the creators of the file

	/*start finding a file name*/
	do
	{
		m_szFileName[pos] = L'\0';
		szSearchPath[pos] = L'\0';

		/*get current value from pattern*/
		LPWSTR szFileName = m_pPattern->Value();
		LPWSTR szSearchName = m_pPattern->SearchValue();

		/*append it to output file name*/
		wcscat_s(m_szFileName, LENGTHOF(m_szFileName), szFileName);
		wcscat_s(szSearchPath, LENGTHOF(szSearchPath), szSearchName);

		/*check if parent directory exists*/
		//GetFileParent(m_szFileName, m_szParent, LENGTHOF(m_szParent));

		//if ((dwRet = RecursiveCreateFolder(m_szParent)) != ERROR_SUCCESS)
		//{
		//	g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::CreateOutputFile: can't create output directory (%i)", dwRet);
		//	dwRet = ERROR_DIRECTORY;
		//	goto cleanup;
		//}

		//is this file name usable?
		if (!m_bOverwrite && FilePatternExists(szSearchPath))
			continue;

		DWORD dwPathRet = CreateOutputPath();
		if (dwPathRet != ERROR_SUCCESS)
		{
			g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::CreateOutputFile: can't create spool directory (%i)", dwPathRet);
			dwRet = dwPathRet;
			goto cleanup;
		}

		/*spool directories outside of the user's profile (e.g. %SystemRoot%\\Temp) can be
		pre-created by any local user: make sure we don't write into a planted directory*/
		if (!m_hToken && !m_bSpoolInUserProfile && !IsSpoolDirectoryTrusted())
		{
			g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::CreateOutputFile: spool directory %s is not trusted (reparse point or wrong owner)", m_szOutputPath);
			dwRet = ERROR_ACCESS_DENIED;
			goto cleanup;
		}

		GenerateGuid();
		SetFileName();
		SetInfPath();
		SetPsPath();

		//ok we got a valid filename, create it
		if (m_bPipeData)
		{
			if (!m_pUserCommand || !*m_pUserCommand->PatternString())
			{
				g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::CreateOutputFile: empty user command, can't continue");
				dwRet = ERROR_CAN_NOT_COMPLETE;
				goto cleanup;
			}

			HANDLE hStdinR, hStdoutW, hStdoutR;
			SECURITY_ATTRIBUTES saAttr;

			saAttr.nLength = sizeof(saAttr);
			saAttr.bInheritHandle = TRUE;
			saAttr.lpSecurityDescriptor = NULL;

			//we have an external program to send data to
			//2009-06-12 batch files are executed through cmd.exe
			//with /C switch. cmd.exe won't start if we do not supply
			//a stdout handle
			if (!CreatePipe(&hStdinR, &m_hFile, &saAttr, 0) ||
				!CreatePipe(&hStdoutR, &hStdoutW, &saAttr, 0) ||
				!SetHandleInformation(m_hFile, HANDLE_FLAG_INHERIT, 0) ||
				!SetHandleInformation(hStdoutR, HANDLE_FLAG_INHERIT, 0))
			{
				g_pLog->Log(LOGLEVEL_ERRORS, this,
					L"CPort::CreateOutputFile: can't create pipes (%i)", GetLastError());
				dwRet = ERROR_FILE_INVALID;
				goto cleanup;
			}

			STARTUPINFOW si;
			ZeroMemory(&si, sizeof(si));
			si.cb = sizeof(si);
			si.hStdInput = hStdinR;
			si.hStdOutput = hStdoutW;
			si.hStdError = hStdoutW;
			if (m_bHideProcess)
				si.wShowWindow = SW_HIDE;
			else
			{
				si.wShowWindow = SW_SHOWNORMAL;
				const wchar_t* constStr = L"";
				LPWSTR variable = const_cast<LPWSTR>(constStr);
				si.lpDesktop = variable;
			}
			si.dwFlags |= STARTF_USESTDHANDLES | STARTF_USESHOWWINDOW;

			//			if (!BuildCommandLine())
			//				return ERROR_CAN_NOT_COMPLETE;

			//create child process - give up in case of failure since we need to write to process
			BOOL bRes;
			//if (m_hToken && !m_bRunAsPUser)
			//	bRes = CreateProcessAsUser(m_hToken, NULL, m_pUserCommand->Value(), NULL, NULL,
			//		TRUE, CREATE_UNICODE_ENVIRONMENT, environment, (*m_szExecPath) ? m_szExecPath : NULL, &si, &m_procInfo);
			//else if (m_bRunAsPUser)
			//	bRes = CreateProcessAsUser(utoken, NULL, m_pUserCommand->Value(), NULL, NULL,
			//		TRUE, CREATE_UNICODE_ENVIRONMENT, environment, (*m_szExecPath) ? m_szExecPath : NULL, &si, &m_procInfo);
			//else
			bRes = CreateProcessW(NULL, m_pUserCommand->Value(), NULL, NULL,
				TRUE, 0, NULL, (*m_szExecPath) ? m_szExecPath : NULL, &si, &m_procInfo);

			DWORD dwErr = GetLastError();

			//close stdout and stdin pipe after child process has inherited them
			CloseHandle(hStdoutW);
			CloseHandle(hStdinR);

			if (!bRes)
			{
				g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::CreateOutputFile: CreateProcessW failed (%i)", dwErr);
				g_pLog->Log(LOGLEVEL_ERRORS, L" User command = %s", m_pUserCommand->Value());
				g_pLog->Log(LOGLEVEL_ERRORS, L" Execute from = %s", m_szExecPath);

				WCHAR szBuf[128];
				DWORD dwCb = LENGTHOF(szBuf);
				GetUserNameW(szBuf, &dwCb);
				g_pLog->Log(LOGLEVEL_ERRORS, L" Running as   = %s", szBuf);

				CloseHandle(hStdoutR);

				dwRet = ERROR_CAN_NOT_COMPLETE;
				goto cleanup;
			}

			m_bPipeActive = TRUE;

			//start reading thread - the thread will read and discard anything that comes from
			//the external program, and finally close handle to our end of stdout
			HANDLE hReadThread = NULL;
			DWORD dwId = 0;
			if ((hReadThread = CreateThread(NULL, 0, ReadThreadProc, (LPVOID)hStdoutR, 0, &dwId)) == NULL)
			{
				g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::CreateOutputFile: CreateThread failed (%i)", GetLastError());
				dwRet = ERROR_CAN_NOT_COMPLETE;
				goto cleanup;
			}

			//we immediately close handle to the thread and leave it
			//around making its job until it's done
			CloseHandle(hReadThread);

			goto cleanup;
		}
		else
		{
			//output on a regular file
			/* moment B */
			m_hFile = CreateFileW(m_szFileName, GENERIC_WRITE, 0,
				NULL, dwCreationDisposition, FILE_ATTRIBUTE_NORMAL, NULL);

			if (m_hFile == INVALID_HANDLE_VALUE)
			{
				//did somebody already create the file between moment A and moment B?
				if (!m_bOverwrite && GetLastError() == ERROR_FILE_EXISTS)
					continue;

				g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::CreateOutputFile: CreateFileW failed (%i)", GetLastError());
				dwRet = ERROR_FILE_INVALID;
			}

			goto cleanup;
		}
	} while (m_pPattern->NextValue()); //loop until there are no more combinations for pattern

	g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::CreateOutputFile: can't get a valid filename");

	dwRet = ERROR_FILE_EXISTS;

cleanup:
	if (m_hToken || bImpersonatingJobUser)
		RevertToSelf();

	if (hUserToken)
		CloseHandle(hUserToken);

	return dwRet;
}

//-------------------------------------------------------------------------------------
BOOL CPort::WriteToFile(LPCVOID lpBuffer, DWORD cbBuffer, LPDWORD pcbWritten)
{
	//if we're writing to a pipe, make sure proces is alive
	if (m_bPipeActive)
	{
		DWORD dwCode = 0;

		if (!GetExitCodeProcess(m_procInfo.hProcess, &dwCode) ||
			dwCode != STILL_ACTIVE)
		{
			m_bPipeActive = FALSE;
			SetLastError(ERROR_CAN_NOT_COMPLETE);
			return FALSE;
		}
	}

	//pass buffer to the write thread
	m_threadData.lpBuffer = lpBuffer;
	m_threadData.cbBuffer = cbBuffer;
	m_threadData.pcbWritten = pcbWritten;

	//wake up thread
	SetEvent(m_hWorkEvt);

	for (;;)
	{
		switch (WaitForSingleObject(m_hDoneEvt, 10000))
		{
		case WAIT_OBJECT_0:
			return TRUE;
			break;
		case WAIT_TIMEOUT:
			if (!m_bJobIsLocal || MessageBoxW(GetDesktopWindow(), szMsgUserCommandLocksSpooler, szAppTitle, MB_YESNO) == IDNO)
			{
				TerminateThread(m_hWriteThread, 1);
				CloseHandle(m_hWriteThread);
				m_hWriteThread = NULL;
				return FALSE;
			}
			break;
		default:
			return FALSE;
		}
	}
}

//-------------------------------------------------------------------------------------
DWORD WINAPI CPort::WriteThreadProc(LPVOID lpParam)
{
	LPTHREADDATA pData = (LPTHREADDATA)lpParam;

	for (;;)
	{
		//wait signal from main thread
		if (WaitForSingleObject(pData->pPort->m_hWorkEvt, INFINITE) == WAIT_OBJECT_0)
		{
			EnterCriticalSection(&pData->csBuffer);

			if (pData->lpBuffer == NULL)
			{
				LeaveCriticalSection(&pData->csBuffer);
				SetEvent(pData->pPort->m_hDoneEvt);
				return 0;
			}

			pData->bStatus = WriteFile(pData->pPort->m_hFile, pData->lpBuffer, pData->cbBuffer,
				pData->pcbWritten, NULL);

			LeaveCriticalSection(&pData->csBuffer);
		}

		//signal we're done
		SetEvent(pData->pPort->m_hDoneEvt);
	}
}

//-------------------------------------------------------------------------------------
DWORD WINAPI CPort::ReadThreadProc(LPVOID lpParam)
{
	HANDLE hStdoutR = (HANDLE)lpParam;

	char buf[512];
	DWORD dwRead;

	//we read and simply trash anything that comes from the user command
	for (;;)
	{
		BOOL bRes;
		bRes = ReadFile(hStdoutR, buf, sizeof(buf), &dwRead, NULL);
		if (!bRes || dwRead == 0)
			break;
	}

	//done, close handle to our end of the pipe
	CloseHandle(hStdoutR);

	return 0;
}

//-------------------------------------------------------------------------------------
BOOL CPort::EndJob()
{
	if (!m_pPattern)
		return FALSE;

	//done with the file, close it and flush buffers
	FlushFileBuffers(m_hFile);
	CloseHandle(m_hFile);
	m_hFile = INVALID_HANDLE_VALUE;
	m_bPipeActive = FALSE;

	//tell the spooler we are done with the job
	CPrinterHandle printer(m_szPrinterName);

	if (printer.Handle())
		SetJobW(printer, JobId(), 0, NULL, JOB_CONTROL_DELETE);

	//start user command
	if (!m_bPipeData && m_pUserCommand && *m_pUserCommand->PatternString())
	{
		STARTUPINFOW si;

		ZeroMemory(&m_procInfo, sizeof(m_procInfo));
		ZeroMemory(&si, sizeof(si));
		si.cb = sizeof(si);

		BOOL bControlFileWritten = FALSE;

		if (!IsSafePathComponent(UserName()))
		{
			g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::EndJob: rejected job with invalid user name");
		}
		else if (m_bSpoolInUserProfile)
		{
			//the control file lives in the user's profile: write it with the user's rights
			HANDLE hUserToken = get_token_for_user(UserName());
			if (hUserToken && ImpersonateLoggedOnUser(hUserToken))
			{
				bControlFileWritten = WriteControlFile();
				RevertToSelf();
			}
			else
				g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::EndJob: can't impersonate job user (%i)", GetLastError());

			if (hUserToken)
				CloseHandle(hUserToken);
		}
		else
			bControlFileWritten = WriteControlFile();

		if (bControlFileWritten)
		{
			//the job's identity is passed on the command line (which only SYSTEM controls),
			//the .inf file may be modified by the printing user and must not be trusted for it
			std::wstring cmdLine = m_pUserCommand->Value();
			cmdLine += L" /INFODATAFILE=\"";
			cmdLine += infpath;
			cmdLine += L"\" /USERNAME=\"";
			cmdLine += UserName();
			cmdLine += m_bNetworkJob ? L"\" /NETWORKJOB=1" : L"\" /NETWORKJOB=0";

			std::vector<wchar_t> cmdBuf(cmdLine.begin(), cmdLine.end());
			cmdBuf.push_back(L'\0');

			if (!CreateProcessW(NULL, &cmdBuf[0], NULL, NULL,
				FALSE, 0, NULL, (*m_szExecPath) ? m_szExecPath : NULL, &si, &m_procInfo))
				g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::EndJob: CreateProcessW failed (%i)", GetLastError());
		}
		else
			g_pLog->Log(LOGLEVEL_ERRORS, this, L"CPort::EndJob: can't write control file %s", infpath);
	}

	//maybe wait and close handles to child process
	if (m_procInfo.hProcess)
	{
		if (m_bWaitTermination)
		{
			BOOL bDone = FALSE;

			while (!bDone)
			{
				switch (WaitForSingleObject(m_procInfo.hProcess, m_dwWaitTimeout ? m_dwWaitTimeout * 1000 : INFINITE))
				{
				case WAIT_OBJECT_0:
					bDone = TRUE;
					break;
				case WAIT_TIMEOUT:
					if (!m_bJobIsLocal || MessageBoxW(GetDesktopWindow(), szMsgUserCommandLocksSpooler, szAppTitle, MB_YESNO) == IDNO)
						bDone = TRUE;
					break;
				}
			}
		}
		CloseHandle(m_procInfo.hProcess);
		CloseHandle(m_procInfo.hThread);
	}

	*m_szFileName = L'\0';

	return TRUE;
}

//-------------------------------------------------------------------------------------
void CPort::SetConfig(LPPORTCONFIG pConfig)
{
	g_pLog->SetLogLevel(pConfig->nLogLevel);
	Initialize(pConfig);
	m_bLogonInvalidated = TRUE;
}

//-------------------------------------------------------------------------------------
LPCWSTR CPort::UserName() const
{
	return (m_pJobInfo1 && m_pJobInfo1->pUserName)
		? m_pJobInfo1->pUserName
		: (LPWSTR)L"";
}

//-------------------------------------------------------------------------------------
DWORD CPort::TotalPages() const
{
	if (!m_pJobInfo1 || m_pJobInfo1->TotalPages == 0)
	{
		return 1;
	}
	else
	{
		return  m_pJobInfo1->TotalPages;
	}
}

//-------------------------------------------------------------------------------------
DWORD CPort::TotalCopies() const
{
	return (m_pJobInfo2 && m_pJobInfo2->pDevMode)
		? m_pJobInfo2->pDevMode->dmCopies
		: 0;
}

//-------------------------------------------------------------------------------------
LPCWSTR CPort::ComputerName() const
{
	if (m_pJobInfo1 && m_pJobInfo1->pMachineName)
	{
		//strip backslashes off
		LPWSTR pBuf = m_pJobInfo1->pMachineName;

		while (*pBuf == L'\\')
			pBuf++;

		return pBuf;
	}
	else
		return L"";
}

//-------------------------------------------------------------------------------------
LPWSTR CPort::JobTitle() const
{
	return (m_pJobInfo1 && m_pJobInfo1->pDocument)
		? m_pJobInfo1->pDocument
		: (LPWSTR)L"";
}

//-------------------------------------------------------------------------------------
LPWSTR CPort::Bin() const
{
	LPWSTR szBinName = nullptr;
	if (!m_pJobInfo2 || !m_pJobInfo2->pDevMode || (m_pJobInfo2->pDevMode->dmFields & DM_DEFAULTSOURCE) == 0)
	{
		szBinName = new WCHAR[1];
		szBinName[0] = L'\0';
		return szBinName;
	}

	switch (m_pJobInfo2->pDevMode->dmDefaultSource)
	{
	case DMBIN_AUTO:
		szBinName = new WCHAR[5];
		wcscpy_s(szBinName, 5, L"AUTO");
		break;
	case DMBIN_CASSETTE:
		szBinName = new WCHAR[9];
		wcscpy_s(szBinName, 9, L"CASSETTE");
		break;
	case DMBIN_ENVELOPE:
		szBinName = new WCHAR[9];
		wcscpy_s(szBinName, 9, L"ENVELOPE");
		break;
	case DMBIN_ENVMANUAL:
		szBinName = new WCHAR[11];
		wcscpy_s(szBinName, 11, L"ENVMANUAL");
		break;
	case DMBIN_FORMSOURCE:
		szBinName = new WCHAR[11];
		wcscpy_s(szBinName, 11, L"FORMSOURCE");
		break;
	case DMBIN_LARGECAPACITY:
		szBinName = new WCHAR[15];
		wcscpy_s(szBinName, 15, L"LARGECAPACITY");
		break;
	case DMBIN_LARGEFMT:
		szBinName = new WCHAR[11];
		wcscpy_s(szBinName, 11, L"LARGEFMT");
		break;
	case DMBIN_LOWER:
		szBinName = new WCHAR[7];
		wcscpy_s(szBinName, 7, L"LOWER");
		break;
	case DMBIN_MANUAL:
		szBinName = new WCHAR[8];
		wcscpy_s(szBinName, 8, L"MANUAL");
		break;
	case DMBIN_MIDDLE:
		szBinName = new WCHAR[8];
		wcscpy_s(szBinName, 8, L"MIDDLE");
		break;
	case DMBIN_TRACTOR:
		szBinName = new WCHAR[9];
		wcscpy_s(szBinName, 9, L"TRACTOR");
		break;
	case DMBIN_SMALLFMT:
		szBinName = new WCHAR[11];
		wcscpy_s(szBinName, 11, L"SMALLFMT");
		break;
	case DMBIN_UPPER:
		szBinName = new WCHAR[7];
		wcscpy_s(szBinName, 7, L"UPPER");
		break;
	default:
		if (m_pJobInfo2->pDevMode->dmDefaultSource >= DMBIN_USER)
		{
			WCHAR szUserBinName[16];
			swprintf_s(szUserBinName, LENGTHOF(szUserBinName), L"USER%hi", m_pJobInfo2->pDevMode->dmDefaultSource);
			size_t nLength = wcslen(szUserBinName);
			szBinName = new WCHAR[nLength + 1];
			wcscpy_s(szBinName, nLength + 1, szUserBinName);
		}
		else
		{
			WCHAR szBinNumber[4];
			swprintf_s(szBinNumber, LENGTHOF(szBinNumber), L"%hi", m_pJobInfo2->pDevMode->dmDefaultSource);
			size_t nLength = wcslen(szBinNumber);
			szBinName = new WCHAR[nLength + 1];
			wcscpy_s(szBinName, nLength + 1, szBinNumber);
		}
	}

	return szBinName;
}

//-------------------------------------------------------------------------------------
DWORD CPort::Logon()
{
	if (!m_bLogonInvalidated)
		return ERROR_SUCCESS;

	if (m_hToken)
	{
		CloseHandle(m_hToken);
		m_hToken = NULL;
	}

	if (!*m_szUser)
		return ERROR_SUCCESS;

	BOOL bUNC = wcschr(m_szUser, L'@') != NULL;

	if (!bUNC && !*m_szDomain)
	{
		g_pLog->Log(LOGLEVEL_WARNINGS, L"CPort::Logon: empty domain");
		return ERROR_BAD_ARGUMENTS;
	}

	if (!GetPrimaryToken(m_szUser, bUNC ? NULL : m_szDomain, m_szPassword, &m_hToken, &m_bRestrictedToken))
	{
		DWORD dwErr = GetLastError();
		g_pLog->Log(LOGLEVEL_WARNINGS, L"CPort::Logon: GetPrimaryToken failed - user = \"%s\", domain = \"%s\" (%i)",
			m_szUser,
			m_szDomain,
			dwErr);
		return dwErr;
	}

	m_bLogonInvalidated = FALSE;

	return ERROR_SUCCESS;
}

//-------------------------------------------------------------------------------------
DWORD CPort::RecursiveCreateFolder(LPCWSTR szPath)
{
	WCHAR szPathBuf[MAX_PATH + 1];
	WCHAR szParent[MAX_PATH + 1];
	LPCWSTR pPath = szPath;
	size_t len;

	/*strip off leading backslashes*/
	len = wcslen(szPath);
	if (len > 0 && ISSLASH(szPath[len - 1]))
	{
		/*make a copy of szPath only if needed*/
		wcscpy_s(szPathBuf, LENGTHOF(szPathBuf), szPath);
		pPath = szPathBuf;
		while (len > 0 && ISSLASH(szPathBuf[len - 1]))
		{
			szPathBuf[len - 1] = L'\0';
			len--;
		}
	}
	/*only drive letter left or the directory already exists*/
	if (len < 3 || DirectoryExists(pPath))
		return ERROR_SUCCESS;
	else
	{
		GetFileParent(pPath, szParent, LENGTHOF(szParent));
		if (wcscmp(pPath, szParent) == 0)
			return ERROR_SUCCESS;
		/*our parent must exist before we can get created*/
		DWORD dwRet = RecursiveCreateFolder(szParent);
		if (dwRet != ERROR_SUCCESS)
			return dwRet;
		if (!CreateDirectoryW(pPath, NULL))
			return GetLastError();
		return ERROR_SUCCESS;
	}
}

//-------------------------------------------------------------------------------------
DWORD CPort::CreateOutputPath()
{
	if (m_hToken)
	{
		if (!ImpersonateLoggedOnUser(m_hToken))
		{
			DWORD dwErr = GetLastError();
			g_pLog->Log(LOGLEVEL_ERRORS, L"CPort::CreateOutputPath: ImpersonateLoggedOnUser failed (%i)", dwErr);
			return dwErr;
		}
	}

	DWORD dwRet = RecursiveCreateFolder(m_szOutputPath);

	if (m_hToken)
		RevertToSelf();

	return dwRet;
}

//-------------------------------------------------------------------------------------
//A token is only usable to write into the user's profile if it is a normal user token:
//at least medium integrity, not restricted and not an AppContainer. Browser and app
//sandboxes (Edge, Chrome, Teams, ...) run processes of the user with tokens that may not
//create files in the profile, which led to "access denied" print jobs.
static BOOL IsUsableUserToken(HANDLE hToken)
{
	if (IsTokenRestricted(hToken))
		return FALSE;

	DWORD isAppContainer = 0;
	DWORD cb = 0;
	if (GetTokenInformation(hToken, TokenIsAppContainer, &isAppContainer, sizeof(isAppContainer), &cb) && isAppContainer)
		return FALSE;

	BYTE buffer[256];
	if (!GetTokenInformation(hToken, TokenIntegrityLevel, buffer, sizeof(buffer), &cb))
		return FALSE;

	PTOKEN_MANDATORY_LABEL pLabel = (PTOKEN_MANDATORY_LABEL)buffer;
	PUCHAR pCount = GetSidSubAuthorityCount(pLabel->Label.Sid);
	if (!pCount || *pCount == 0)
		return FALSE;

	DWORD integrity = *GetSidSubAuthority(pLabel->Label.Sid, (DWORD)(*pCount - 1));
	return integrity >= SECURITY_MANDATORY_MEDIUM_RID;
}

//-------------------------------------------------------------------------------------
//Token of the interactive Windows session of the user (the token used for programs on the
//user's desktop). The spooler runs as LocalSystem and may call WTSQueryUserToken.
static HANDLE GetSessionTokenForUser(LPCWSTR pUsername)
{
	HANDLE hResult = NULL;
	PWTS_SESSION_INFOW pSessions = NULL;
	DWORD nSessions = 0;

	if (!WTSEnumerateSessionsW(WTS_CURRENT_SERVER_HANDLE, 0, 1, &pSessions, &nSessions))
		return NULL;

	//prefer an active session, then any other session of the user (e.g. disconnected RDP)
	for (int pass = 0; pass < 2 && hResult == NULL; pass++)
	{
		for (DWORD i = 0; i < nSessions && hResult == NULL; i++)
		{
			if ((pass == 0) != (pSessions[i].State == WTSActive))
				continue;

			LPWSTR pSessionUser = NULL;
			DWORD cbUser = 0;
			if (!WTSQuerySessionInformationW(WTS_CURRENT_SERVER_HANDLE, pSessions[i].SessionId, WTSUserName, &pSessionUser, &cbUser))
				continue;

			if (pSessionUser && _wcsicmp(pSessionUser, pUsername) == 0)
			{
				HANDLE hImpersonation = NULL;
				if (WTSQueryUserToken(pSessions[i].SessionId, &hImpersonation))
				{
					HANDLE hPrimary = NULL;
					if (DuplicateTokenEx(hImpersonation, MAXIMUM_ALLOWED, NULL, SecurityImpersonation, TokenPrimary, &hPrimary))
					{
						if (IsUsableUserToken(hPrimary))
							hResult = hPrimary;
						else
							CloseHandle(hPrimary);
					}
					CloseHandle(hImpersonation);
				}
			}

			if (pSessionUser)
				WTSFreeMemory(pSessionUser);
		}
	}

	WTSFreeMemory(pSessions);
	return hResult;
}

/*
Copyright (C) 1997-2012, Ghostgum Software Pty Ltd.  All rights reserved.
This code (get_token_for_user) is part of RedMon (redmon.c).
Changed: the session token is preferred, all processes are searched (not only the first 128),
and only normal user tokens are accepted (no sandboxed, restricted or low integrity tokens).
*/
HANDLE CPort::get_token_for_user(LPCTSTR pUsername)
{
	/* no user */
	if (pUsername == NULL || *pUsername == L'\0')
		return NULL;

	HANDLE hSessionToken = GetSessionTokenForUser(pUsername);
	if (hSessionToken != NULL)
	{
		g_pLog->Log(LOGLEVEL_ALL, L" User token: Windows session of %s", pUsername);
		return hSessionToken;
	}

	HANDLE hToken, hFullToken = NULL;
	std::vector<DWORD> dwProcesses(4096);
	DWORD dwProcs = 0;

	/* Go over the list for running processes, and find one which */
	/* has the same user and a normal (not sandboxed) token */
	if (EnumProcesses(&dwProcesses[0], (DWORD)(sizeof(DWORD) * dwProcesses.size()), &dwProcs)) {
		DWORD nProcs = dwProcs / sizeof(DWORD);
		for (DWORD i = 0; (hFullToken == NULL) && (i < nProcs); i++) {
			HANDLE hProc =
				OpenProcess(PROCESS_QUERY_INFORMATION,
					FALSE, dwProcesses[i]);
			if (hProc != NULL) {
				if (OpenProcessToken(hProc, TOKEN_READ, &hToken)) {
					TOKEN_USER* pTU;
					DWORD dw = 0;
					GetTokenInformation(hToken, TokenUser, NULL, 0, &dw);
					if (dw > 0 && IsUsableUserToken(hToken)) {
						HGLOBAL hglobal = GlobalAlloc(GPTR, dw);
						pTU = (TOKEN_USER*)GlobalLock(hglobal);
						if (GetTokenInformation(hToken, TokenUser, pTU,
							dw, &dw)) {
							WCHAR cName[256], cDomain[256];
							DWORD dwName = 256, dwDomain = 256;
							SID_NAME_USE use;
							if (LookupAccountSidW(NULL, pTU->User.Sid, cName,
								&dwName, cDomain, &dwDomain, &use)) {
								if (_wcsicmp(cName, pUsername) == 0) {
									HANDLE hTemp;
									/* Found a process of the same user */
									/* Create a token */
									if (OpenProcessToken(hProc,
										TOKEN_ASSIGN_PRIMARY |
										TOKEN_DUPLICATE |
										TOKEN_IMPERSONATE |
										TOKEN_QUERY, &hTemp)) {
										if (!DuplicateTokenEx(hTemp,
											MAXIMUM_ALLOWED, NULL,
											SecurityImpersonation,
											TokenPrimary,
											&hFullToken))
											hFullToken = NULL;
										CloseHandle(hTemp);
									}
								}
							}
						}
						GlobalUnlock(hglobal);
						GlobalFree(hglobal);
					}
					CloseHandle(hToken);
					hToken = NULL;
				}
				CloseHandle(hProc);
			}
		}
	}

	if (hFullToken)
		g_pLog->Log(LOGLEVEL_ALL, L" User token: process of %s", pUsername);
	else
		g_pLog->Log(LOGLEVEL_ERRORS, L" No usable token found for user %s", pUsername);

	/* When we got here, there's either a user token or NULL */
	return hFullToken;
}

void CPort::WriteToIniFile(LPCWSTR section, LPCWSTR key, LPCWSTR value, LPCTSTR path)
{
	WritePrivateProfileStringW(section, key, value, path);
}

wchar_t* CPort::convertCharArrayToLPCWSTR(const char* charArray)
{
	size_t charArrayLen = strlen(charArray);
	size_t bufferSize = MultiByteToWideChar(CP_ACP, 0, charArray, (int)charArrayLen, NULL, 0);
	wchar_t* wString = new wchar_t[bufferSize + 1];
	MultiByteToWideChar(CP_ACP, 0, charArray, (int)charArrayLen, wString, (int)bufferSize);
	wString[bufferSize] = L'\0';
	return wString;
}

#include <random>

void CPort::GenerateGuid()
{
	GUID guid;
	CoCreateGuid(&guid);

	wchar_t uuid_str[39];
	StringFromGUID2(*(const GUID*)&guid, uuid_str, sizeof(uuid_str) / sizeof(uuid_str[0]));

	wcscpy_s(m_uniqFileName, 260, uuid_str);
}

void CPort::SetFileName()
{
	wcsncpy_s(m_nszFileName, 260, m_uniqFileName, _TRUNCATE);
}

void CPort::SetInfPath()
{
	WCHAR t1[261];
	WCHAR t2[261];
	WCHAR t3[261];

	wcsncpy_s(t1, 261, m_nszFileName, _TRUNCATE);
	wcsncat_s(t1, 261, L".inf", _TRUNCATE);

	wcsncpy_s(t2, 261, m_szOutputPath, _TRUNCATE);
	wcsncat_s(t2, 261, L"\\", _TRUNCATE);
	wcsncat_s(t2, 261, t1, _TRUNCATE);

	wcsncpy_s(infpath, 261, t2, _TRUNCATE);
}

void CPort::SetPsPath()
{
	WCHAR t1[261];
	WCHAR t2[261];
	WCHAR t3[261];

	wcsncpy_s(t1, 261, m_nszFileName, _TRUNCATE);
	wcsncat_s(t1, 261, L".ps", _TRUNCATE);

	wcsncpy_s(t2, 261, m_szOutputPath, _TRUNCATE);
	wcsncat_s(t2, 261, L"\\", _TRUNCATE);
	wcsncat_s(t2, 261, t1, _TRUNCATE);

	wcsncpy_s(pspath, 261, t2, _TRUNCATE);
	wcsncpy_s(m_szFileName, 261, pspath, _TRUNCATE);
}

BOOL CPort::WriteControlFile()
{
	WORD wBOM = 0xFEFF;
	DWORD NumberOfBytesWritten;
	//CREATE_NEW: never write into a file that somebody else has placed there
	HANDLE hFile = ::CreateFile(infpath, GENERIC_WRITE, 0, NULL, CREATE_NEW, FILE_ATTRIBUTE_NORMAL, NULL);
	if (hFile == INVALID_HANDLE_VALUE)
		return FALSE;
	WriteFile(hFile, &wBOM, sizeof(WORD), &NumberOfBytesWritten, NULL);
	CloseHandle(hFile);

	WriteToIniFile(_T("0"), _T("SessionId"), _T("1"), infpath);
	WriteToIniFile(_T("0"), _T("WinStation"), _T("Console"), infpath);
	WriteToIniFile(_T("0"), _T("Username"), SanitizeIniValue(UserName()).c_str(), infpath);
	WriteToIniFile(_T("0"), _T("ClientComputer"), SanitizeIniValue(ComputerName()).c_str(), infpath);

	WCHAR ps[261];
	wcsncpy_s(ps, 261, m_nszFileName, _TRUNCATE);
	wcsncat_s(ps, 261, L".ps", _TRUNCATE);
	WriteToIniFile(_T("0"), _T("SpoolFileName"), ps, infpath);
	WriteToIniFile(_T("0"), _T("PrinterName"), SanitizeIniValue(m_szPrinterName).c_str(), infpath);

	wchar_t bJobId[100];
	_itow_s(JobId(), bJobId, 10);
	WriteToIniFile(_T("0"), _T("JobId"), bJobId, infpath);
	WriteToIniFile(_T("0"), _T("DocumentTitle"), SanitizeIniValue(JobTitle()).c_str(), infpath);

	wchar_t bTotalPages[10];
	_itow_s(TotalPages(), bTotalPages, 10);
	WriteToIniFile(_T("0"), _T("TotalPages"), bTotalPages, infpath);

	wchar_t bTotalCopies[10];
	_itow_s(TotalCopies(), bTotalCopies, 10);
	WriteToIniFile(_T("0"), _T("Copies"), bTotalCopies, infpath);

	WriteToIniFile(_T("0"), _T("Typ"), _T("ps"), infpath);
	WriteToIniFile(_T("0"), _T("JobCounter"), _T("0"), infpath);

	return TRUE;
}

void CPort::SetHomeDirectory(HANDLE hToken)
{
	wchar_t hostname[256];
	DWORD hostnameLength = sizeof(hostname) / sizeof(wchar_t);
	GetComputerNameW(hostname, &hostnameLength);

	for (wchar_t* p = hostname; *p; ++p)
	{
		*p = towlower(*p);
	}

	m_bSpoolInUserProfile = FALSE;

	//the client computer name can be longer than MAX_COMPUTERNAME_LENGTH (and is
	//controlled by the client): copy it with truncation instead of crashing the spooler
	wchar_t jobhostname[256];
	wcsncpy_s(jobhostname, LENGTHOF(jobhostname), ComputerName(), _TRUNCATE);
	for (wchar_t* p = jobhostname; *p; ++p)
	{
		*p = towlower(*p);
	}

	int result = wcscmp(jobhostname, hostname);
	m_bNetworkJob = (result != 0);

	if (result == 0)
	{
		WCHAR szHomeDirBuf[MAX_PATH] = { 0 };
		HRESULT hr = SHGetFolderPath(NULL, CSIDL_PROFILE, hToken, 0, szHomeDirBuf);
		if (hr == S_OK)
		{
			g_pLog->Log(LOGLEVEL_ALL, L" Local Print Job");
			WCHAR szTempDir[MAX_PATH] = { 0 };
			wcsncpy_s(szTempDir, MAX_PATH, szHomeDirBuf, _TRUNCATE);
			wcsncat_s(szTempDir, MAX_PATH, L"\\AppData\\Local\\Temp\\clawPDF\\Spool", _TRUNCATE);
			wcsncpy_s(m_szOutputPath, MAX_PATH, szTempDir, _TRUNCATE);
			wcsncpy_s(m_nszOutputPath, MAX_PATH, szTempDir, _TRUNCATE);
			m_bSpoolInUserProfile = (hToken != NULL);
			g_pLog->Log(LOGLEVEL_ALL, L" TempDirectory:         %s", szTempDir);
		}
		else
		{
			g_pLog->Log(LOGLEVEL_ALL, L" Fallback Temp Folder");
			WCHAR szTempDir[MAX_PATH] = { 0 };
			WCHAR temp[MAX_PATH] = { 0 };
			GetEnvironmentVariableW(L"TEMP", temp, MAX_PATH);
			wcsncpy_s(szTempDir, MAX_PATH, temp, _TRUNCATE);
			wcsncat_s(szTempDir, MAX_PATH, L"\\clawPDF_", _TRUNCATE);
			wcsncat_s(szTempDir, MAX_PATH, UserName(), _TRUNCATE);
			wcsncat_s(szTempDir, MAX_PATH, L"\\Spool\\", _TRUNCATE);
			wcsncpy_s(m_szOutputPath, MAX_PATH, szTempDir, _TRUNCATE);
			wcsncpy_s(m_nszOutputPath, MAX_PATH, szTempDir, _TRUNCATE);
			g_pLog->Log(LOGLEVEL_ALL, L" TempDirectory:         %s", szTempDir);
		}
	}
	else
	{
		g_pLog->Log(LOGLEVEL_ALL, L" Network Print Job");
		WCHAR szTempDir[MAX_PATH] = { 0 };
		WCHAR temp[MAX_PATH] = { 0 };
		GetEnvironmentVariableW(L"TEMP", temp, MAX_PATH);
		wcsncpy_s(szTempDir, MAX_PATH, temp, _TRUNCATE);
		wcsncat_s(szTempDir, MAX_PATH, L"\\clawPDF_", _TRUNCATE);
		wcsncat_s(szTempDir, MAX_PATH, UserName(), _TRUNCATE);
		wcsncat_s(szTempDir, MAX_PATH, L"\\Spool\\", _TRUNCATE);
		wcsncpy_s(m_szOutputPath, MAX_PATH, szTempDir, _TRUNCATE);
		wcsncpy_s(m_nszOutputPath, MAX_PATH, szTempDir, _TRUNCATE);
		g_pLog->Log(LOGLEVEL_ALL, L" TempDirectory:         %s", szTempDir);
	}
}
//-------------------------------------------------------------------------------------
//Checks the spool directory and its parent (e.g. %SystemRoot%\Temp\clawPDF_<user>\Spool)
//when the files are written as SYSTEM outside of the user's profile.
BOOL CPort::IsSpoolDirectoryTrusted()
{
	WCHAR szDir[MAX_PATH + 1];
	WCHAR szParent[MAX_PATH + 1];

	wcsncpy_s(szDir, LENGTHOF(szDir), m_szOutputPath, _TRUNCATE);
	size_t len = wcslen(szDir);
	while (len > 3 && ISSLASH(szDir[len - 1]))
		szDir[--len] = L'\0';

	if (len <= 3 || !IsTrustedDirectory(szDir))
		return FALSE;

	GetFileParent(szDir, szParent, LENGTHOF(szParent));
	len = wcslen(szParent);
	while (len > 3 && ISSLASH(szParent[len - 1]))
		szParent[--len] = L'\0';

	return len > 3 && IsTrustedDirectory(szParent);
}
