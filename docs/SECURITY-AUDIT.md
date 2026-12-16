# Security audit – clawPDF 0.9.3

Scope: the complete source tree (port monitor `clawmon`, `clawPDF.Bridge`, `clawPDF`,
`clawPDF.Core`, `clawPDF.Settings`, `clawPDF.Utilities`, `clawPDF.Mail`, `ftplib`,
`PDFProcessor`, `SetupHelper`) and the bundled third-party binaries.

Threat model: clawPDF installs a port monitor that runs as **SYSTEM** inside the print
spooler and starts `clawPDF.Bridge.exe` (also SYSTEM), which in turn starts `clawPDF.exe`
in the user's session. Every value of a print job (document title, user name, client
computer name, the PostScript data) is controlled by whoever prints, including remote
clients when the printer is shared.

## Fixed in this branch

| # | Severity | Component | Issue | Fix |
|---|----------|-----------|-------|-----|
| 1 | Critical | clawmon | Path traversal: the job's user name (client controlled) is concatenated into the spool path `%SystemRoot%\Temp\clawPDF_<user>\Spool`. SYSTEM then creates directories and writes the job data / `.inf` file there. | User name is validated (`IsSafePathComponent`), jobs with invalid names are rejected. |
| 2 | Critical | clawmon | Privileged file operations in user-writable directories: the spool directory below `%USERPROFILE%\AppData\Local\Temp` is written as SYSTEM, so a junction / object-manager symlink planted by the user redirects SYSTEM file writes (local privilege escalation). | Spool directory, `.ps` and `.inf` are created while impersonating the printing user. |
| 3 | High | clawmon | `%SystemRoot%\Temp\clawPDF_<user>` (network jobs) can be pre-created by any local user (junction / own ACL). | Directory and parent must be owned by SYSTEM/Administrators and must not be reparse points, otherwise the job is rejected. `.inf` is only written with `CREATE_NEW`. |
| 4 | Critical | clawmon + Bridge | INI injection: the document title is written unfiltered into the `.inf` file; the Bridge (SYSTEM) used the *last* `Username`/`ClientComputer` value, so a title containing line breaks selected the user session clawPDF is started in. The `.inf` file is also writable by the printing user. | Line breaks are removed from all values; the Bridge receives user name and job origin on the command line from the port monitor (`/USERNAME`, `/NETWORKJOB`); its INI parser now keeps the first value and never resets a section. |
| 5 | High | clawmon | Spooler crashes (DoS of all printing): `wcscpy_s` into a 16-character buffer with the client-supplied computer name, `wcscat_s` into a `MAX_PATH` command-line buffer, NULL `pDevMode`/`JOB_INFO` dereferences. Token/handle leaks per job (`get_token_for_user`, `CreateEnvironmentBlock`). | Truncating copies, dynamic command line, NULL checks, handles closed, unused environment blocks removed. |
| 6 | Critical | Ghostscript | Bundled Ghostscript 10.01.1 has public remote-code-execution / SAFER-bypass vulnerabilities reachable with crafted PostScript (e.g. CVE-2023-36664, CVE-2024-29510 – exploited in the wild, CVE-2024-33871, CVE-2025-27830…27836). | Updated `gsdll32.dll`/`gsdll64.dll` to 10.08.1 (taken from the Artifex-signed installers). `-dSAFER` is passed explicitly and `-dNOSAFER`/`-dDELAYSAFER` in profile parameters are ignored. |
| 7 | High | clawPDF.Utilities | The per-session named pipe `clawPDF-<session>` granted *Everyone* read/write and accepted remote (SMB) clients; `NewJob|<any path>` made the victim's clawPDF process attacker files. | Pipe ACL: current user only, network logons denied. `NewJob` only accepts files inside the spool folder. Mutex moved to the `Local\` namespace with an owner-only ACL. Pipe client uses `Identification` impersonation level. |
| 8 | High | clawPDF.Core | `SpoolFileName` from the `.inf` was accepted as any absolute path; the file is read, moved and deleted. | Spool files must be inside the spool directory tree. |
| 9 | Medium | clawPDF.Core | Script action: token values (title, author, …) were inserted unescaped into the command line (`.bat` scripts → command injection via `"` and `&`). | Token values in script parameters are neutralised (`" & \| < > ^`, line breaks, trailing `\`). |
| 10 | Medium | clawPDF.Core | Print action: the file name (derived from the title) was inserted unescaped into a PostScript string passed to Ghostscript with `-c` (PostScript injection). | PostScript string escaping. |
| 11 | Medium | clawPDF.Utilities | Folder templates containing `<Title>`, `<ClientComputer>` … allowed `..` segments (write outside the target folder). | Segments consisting only of dots are replaced. |
| 12 | Low | clawPDF.Settings | Insecure defaults: SMTP without TLS, PDF encryption RC4-128. `ToString()` printed plaintext passwords. | New profiles default to SMTP STARTTLS and AES-256; passwords masked. |
| 13 | Low | SetupHelper | `net.exe` started without path from an elevated process (search-order hijacking). | Absolute path from `Environment.SystemDirectory`. |

## Open – not fixed here (need a design decision or a Windows test environment)

* **Stored secrets** (SMTP/FTP/PDF/signature passwords) are "encrypted" by the closed-source
  `lib/DataStorage.dll` with DES and a hard-coded key – this is obfuscation only. Values in
  `HKU\.DEFAULT` are readable by every user. Recommendation: DPAPI (`CurrentUser`) with a
  migration path for existing values.
* **FTP** uses WinINet without TLS – credentials and documents travel in cleartext.
  Recommendation: replace `ftplib` with an FTPS-capable client (`FtpWebRequest.EnableSsl`).
* **Token re-expansion**: metadata values (title/author) are run through the token replacer
  again, so a title such as `<Environment:USERPROFILE>` is expanded on the victim's machine.
* **Bridge** grants the network-print account full access to the SYSTEM window station
  and desktop; better run that process on a dedicated desktop.
* The outdated `src/_MSI/clawPDF_0.9.3_setup.msi` was removed; installers are now built by
  `.github/workflows/build.yml` (WiX, `installer/clawPDF.wxs`).
* `itext7` 7.2.5 / `NLog` 5.1.4 should be updated to current versions.

## Verification

* Port monitor: `x86_64-w64-mingw32-g++ -fsyntax-only` – no new diagnostics compared with the
  original code.
* C#: `clawPDF.Utilities`, `clawPDF.Settings`, `clawPDF.Mail`, `ftplib`, `PDFProcessor`,
  `clawPDF.Core` and `clawPDF.Bridge` compile against the .NET Framework 4.6.2 reference
  assemblies. The WPF application (`clawPDF`) and the MSI were not built.
* **Not done:** runtime tests on Windows (print a local job, a network job, the script /
  print / mail actions). Please test before releasing.
