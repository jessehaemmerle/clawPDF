using System;
using System.IO;
using System.Reflection;
using System.Threading;
using Microsoft.Win32;
using clawSoft.clawPDF.SetupHelper.Driver;
using clawSoft.clawPDF.SetupHelper.Helper;
using clawSoft.clawPDF.Utilities;

namespace clawSoft.clawPDF.SetupHelper
{
    internal class Program
    {
        private static void Main(string[] args)
        {
            StartLog(args);

            var showUsage = true;

            var clp = new CommandLineParser(args);

            if (clp.HasArgument("Driver"))
            {
                showUsage = false;
                try
                {
                    switch (clp.GetArgument("Driver").ToLower())
                    {
                        case "add":

                            InstallPrinter();
                            for (int i = 0; i < 3; i++)
                            {
                                if (Actions.IsRepairRequired())
                                {
                                    Console.WriteLine("No clawPDF printer found, repairing (attempt " + (i + 1) + ").");
                                    Actions.UninstallclawPDFPrinter();
                                    Actions.WaitForPrintSpooler();
                                    InstallPrinter();
                                }
                            }
                            break;

                        case "remove":
                            // /AllPrinters: uninstall, also removes the further clawPDF printers
                            Actions.UninstallclawPDFPrinter(clp.HasArgument("AllPrinters"));
                            break;

                        default:
                            showUsage = true;
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex);
                    Environment.ExitCode = 1;
                }
            }

            if (clp.HasArgument("Printer"))
            {
                showUsage = false;
                try
                {
                    string name = clp.HasArgument("Name") ? clp.GetArgument("Name") : null;
                    switch (clp.GetArgument("Printer").ToLower())
                    {
                        case "central":
                            // the printers that the central configuration file names
                            if (!CentralPrinters.Sync())
                                Environment.ExitCode = 1;
                            break;

                        case "add":
                            // several printers can be given separated by commas
                            if (!Actions.AddPrinters(Actions.SplitPrinterNames(name)))
                                Environment.ExitCode = 1;
                            break;

                        case "remove":
                            if (!Actions.RemovePrinter(name))
                                Environment.ExitCode = 1;
                            break;

                        default:
                            showUsage = true;
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex);
                    Environment.ExitCode = 1;
                }
            }

            if (clp.HasArgument("CentralPrinterTask"))
            {
                showUsage = false;
                try
                {
                    switch (clp.GetArgument("CentralPrinterTask").ToLower())
                    {
                        case "add":
                            if (!CentralPrinters.AddTask())
                                Environment.ExitCode = 1;
                            break;

                        case "remove":
                            if (!CentralPrinters.RemoveTask())
                                Environment.ExitCode = 1;
                            break;

                        default:
                            showUsage = true;
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex);
                    Environment.ExitCode = 1;
                }
            }

            if (clp.HasArgument("FileExtensions"))
            {
                showUsage = false;
                try
                {
                    switch (clp.GetArgument("FileExtensions").ToLower())
                    {
                        case "add":
                            AddExplorerIntegration();
                            break;

                        case "remove":
                            RemoveExplorerIntegration();
                            break;

                        default:
                            showUsage = true;
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex);
                    Environment.ExitCode = 1;
                }
            }

            if (clp.HasArgument("ComInterface"))
            {
                showUsage = false;
                try
                {
                    switch (clp.GetArgument("ComInterface").ToLower())
                    {
                        case "register":
                            RegisterComInterface();
                            break;

                        case "unregister":
                            UnregisterComInterface();
                            break;

                        default:
                            showUsage = true;
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex);
                    Environment.ExitCode = 1;
                }
            }

            if (showUsage)
                Usage();
        }

        private static void Usage()
        {
            Console.WriteLine("SetupHelper " + Assembly.GetExecutingAssembly().GetName().Version);
            Console.WriteLine();
            Console.WriteLine("usage:");
            Console.WriteLine("SetupHelper.exe [/Driver=Add|Remove [/AllPrinters]] [/Printer=Add|Remove /Name=Printer[,Printer2,...]] [/Printer=Central] [/CentralPrinterTask=Add|Remove] [/FileExtensions=Add|Remove] [/ComInterface=Register|Unregister]");
        }

        /// <summary>
        ///     Installs driver, port monitor and printer. While an update replaces a version up to 0.9.16,
        ///     the old port monitor is still loaded for a moment, and it can end the spooler at random when
        ///     the spooler starts. A call to the spooler fails then: the installation is tried again
        ///     instead of failing the whole setup. It can be repeated safely, existing parts are kept.
        /// </summary>
        private static bool InstallPrinter()
        {
            const int attempts = 3;

            for (var attempt = 1;; attempt++)
            {
                try
                {
                    var installed = Actions.InstallclawPDFPrinter();
                    Console.WriteLine("Installation finished: " + installed);
                    if (installed || attempt >= attempts)
                        return installed;
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Installation failed: " + ex.Message);
                    if (attempt >= attempts)
                        throw;
                }

                Console.WriteLine("Trying the installation again (attempt " + (attempt + 1) + " of " + attempts + ").");
                Thread.Sleep(2000);
                Spooler.EnsureRunning();
            }
        }

        /// <summary>
        ///     SetupHelper has no console: what it reports is written to SetupHelper.log in the installation
        ///     folder (only administrators can write there), so a failed installation can be analysed.
        /// </summary>
        private static void StartLog(string[] args)
        {
            try
            {
                var folder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (folder == null)
                    return;

                var file = Path.Combine(folder, "SetupHelper.log");
                if (File.Exists(file) && new FileInfo(file).Length > 512 * 1024)
                    File.Delete(file);

                var stream = new FileStream(file, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                Console.SetOut(new LogWriter(new StreamWriter(stream) { AutoFlush = true }));
                Console.WriteLine("==== SetupHelper " + Assembly.GetExecutingAssembly().GetName().Version + " " +
                                  string.Join(" ", args) + " (" + Environment.UserName + ")");
            }
            catch (Exception)
            {
                // without a log the work is done all the same
            }
        }

        /// <summary>Prefixes every line with the time</summary>
        private class LogWriter : TextWriter
        {
            private readonly TextWriter _writer;

            public LogWriter(TextWriter writer)
            {
                _writer = writer;
            }

            public override System.Text.Encoding Encoding => _writer.Encoding;

            public override void Write(char value)
            {
                _writer.Write(value);
            }

            public override void Write(string value)
            {
                _writer.Write(value);
            }

            public override void WriteLine()
            {
                _writer.WriteLine();
            }

            public override void WriteLine(string value)
            {
                _writer.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + value);
            }
        }

        private static void AddExplorerIntegration()
        {
            if (Environment.Is64BitOperatingSystem)
            {
                CallRegAsmForShellWow6432("clawPDFShell.dll", "/codebase");
            }
            CallRegAsmForShell("clawPDFShell.dll", "/codebase");
        }

        private static void RemoveExplorerIntegration()
        {
            if (Environment.Is64BitOperatingSystem)
            {
                CallRegAsmForShellWow6432("clawPDFShell.dll", "/unregister");
            }
            CallRegAsmForShell("clawPDFShell.dll", "/unregister");
        }

        private static void RegisterComInterface()
        {
            if (Environment.Is64BitOperatingSystem)
            {
                CallRegAsmForShellWow6432("clawPDF.exe", "/codebase /tlb");
            }
            CallRegAsmForShell("clawPDF.exe", "/codebase /tlb");
        }

        private static void UnregisterComInterface()
        {
            if (Environment.Is64BitOperatingSystem)
            {
                CallRegAsmForShellWow6432("clawPDF.exe", "/unregister");
            }
            CallRegAsmForShell("clawPDF.exe", "/unregister");
        }

        private static void CallRegAsmForShellWow6432(string fileName, string parameters)
        {
            var regAsmPathWow6432 = GetRegAsmPathWow6432();

            var appDir = GetApplicationDirectory();
            var shellDll = Path.Combine(appDir, fileName);

            var shellExecuteHelper = new ShellExecuteHelper();

            var paramString = $"\"{shellDll}\" {parameters}";
            Console.WriteLine(regAsmPathWow6432 + " " + paramString);

            var result = shellExecuteHelper.RunAsAdmin(regAsmPathWow6432, paramString);
            Console.WriteLine(result.ToString());
        }

        private static void CallRegAsmForShell(string fileName, string parameters)
        {
            var regAsmPath = GetRegAsmPath();

            var appDir = GetApplicationDirectory();
            var shellDll = Path.Combine(appDir, fileName);

            var shellExecuteHelper = new ShellExecuteHelper();

            var paramString = $"\"{shellDll}\" {parameters}";
            Console.WriteLine(regAsmPath + " " + paramString);

            var result = shellExecuteHelper.RunAsAdmin(regAsmPath, paramString);
            Console.WriteLine(result.ToString());
        }

        private static string GetRegAsmPathWow6432()
        {
            var regPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Wow6432Node\Microsoft\.NETFramework";

            Console.WriteLine(regPath);

            var dotNetPath = Registry.GetValue(regPath, "InstallRoot", null)?.ToString();

            if (string.IsNullOrEmpty(dotNetPath))
                throw new InvalidOperationException("Cannot find .Net Framework in HKLM\\" + regPath);

            return Path.Combine(dotNetPath, "v4.0.30319\\RegAsm.exe");
        }

        private static string GetRegAsmPath()
        {
            var regPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\.NETFramework";

            Console.WriteLine(regPath);

            var dotNetPath = Registry.GetValue(regPath, "InstallRoot", null)?.ToString();

            if (string.IsNullOrEmpty(dotNetPath))
                throw new InvalidOperationException("Cannot find .Net Framework in HKLM\\" + regPath);

            return Path.Combine(dotNetPath, "v4.0.30319\\RegAsm.exe");
        }

        private static string GetApplicationDirectory()
        {
            return new AssemblyHelper().GetCurrentAssemblyDirectory();
        }
    }
}