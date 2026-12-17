using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security;
using System.Text;
using clawSoft.clawPDF.SetupHelper.Helper;
using clawSoft.clawPDF.Shared.Helper;
using clawSoft.clawPDF.Utilities;

namespace clawSoft.clawPDF.SetupHelper.Driver
{
    /// <summary>
    ///     Creates the printers that the central configuration file names (see CentralConfigFile).
    ///     clawPDF itself runs with the rights of the user and can't create printers. A scheduled task runs
    ///     this as LocalSystem at computer start, at every logon and once a day, so a printer that is added
    ///     to the central file appears on the computers by itself.
    ///     Printers are only added, never removed or changed.
    /// </summary>
    internal static class CentralPrinters
    {
        public const string TaskName = "clawPDF central printers";

        // a settings file with many profiles has a few hundred kilobytes
        private const long MaxFileSize = 16 * 1024 * 1024;

        /// <returns>false if a printer of the file could not be created</returns>
        public static bool Sync()
        {
            var file = CentralConfigFile.GetPath();
            if (string.IsNullOrEmpty(file))
            {
                Console.WriteLine("Central printers: no central configuration file is set.");
                return true;
            }

            if (!CentralConfigFile.CreatePrinters())
            {
                Console.WriteLine("Central printers: switched off (" + CentralConfigFile.CreatePrintersValueName + " = 0).");
                return true;
            }

            byte[] content;
            try
            {
                var info = new FileInfo(file);
                if (!info.Exists)
                {
                    // e.g. the share is not reachable (yet): the next run tries again
                    Console.WriteLine("Central printers: " + file + " is not reachable.");
                    return true;
                }

                if (info.Length > MaxFileSize)
                {
                    Console.WriteLine("Central printers: " + file + " is too large to be a settings file.");
                    return true;
                }

                content = File.ReadAllBytes(file);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Central printers: could not read " + file + ": " + ex.Message);
                return true;
            }

            var names = CentralConfigFile.ReadPrinterNames(content);
            Console.WriteLine("Central printers: " + file + " names " + names.Count + " printer(s).");

            foreach (var name in names.Where(n => !PrinterHelper.IsAllowedPrinterName(n)))
                Console.WriteLine("Central printers: '" + name + "' is not a valid printer name and is skipped.");

            var valid = names.Where(PrinterHelper.IsAllowedPrinterName).ToList();
            if (valid.Count > CentralConfigFile.MaxPrinters)
            {
                Console.WriteLine("Central printers: only the first " + CentralConfigFile.MaxPrinters + " printers are created.");
                valid = valid.Take(CentralConfigFile.MaxPrinters).ToList();
            }

            if (valid.Count == 0)
                return true;

            // without the spooler every printer would look missing
            if (!Spooler.EnsureRunning())
            {
                Console.WriteLine("Central printers: the spooler does not run, nothing is done.");
                return true;
            }

            return Actions.AddPrinters(valid);
        }

        /// <summary>Registers the scheduled task that runs "SetupHelper.exe /Printer=Central" as LocalSystem</summary>
        public static bool AddTask()
        {
            var program = Assembly.GetExecutingAssembly().Location;
            var folder = Path.GetDirectoryName(program);
            if (folder == null)
                return false;

            // the definition is written to the installation folder, where only administrators can write
            var definition = Path.Combine(folder, "CentralPrinters.task.xml");
            try
            {
                File.WriteAllText(definition, BuildTaskDefinition(program), Encoding.Unicode);
                return SchTasks.Run("/Create /TN \"" + TaskName + "\" /XML \"" + definition + "\" /F");
            }
            finally
            {
                try
                {
                    File.Delete(definition);
                }
                catch (Exception)
                {
                }
            }
        }

        public static bool RemoveTask()
        {
            return SchTasks.Run("/Delete /TN \"" + TaskName + "\" /F");
        }

        private static string BuildTaskDefinition(string program)
        {
            return
                "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n" +
                "  <RegistrationInfo>\r\n" +
                "    <Description>Creates the clawPDF printers that the central configuration file names. Printers are only added.</Description>\r\n" +
                "  </RegistrationInfo>\r\n" +
                "  <Triggers>\r\n" +
                "    <BootTrigger>\r\n" +
                "      <Enabled>true</Enabled>\r\n" +
                "      <Delay>PT1M</Delay>\r\n" +
                "    </BootTrigger>\r\n" +
                "    <LogonTrigger>\r\n" +
                "      <Enabled>true</Enabled>\r\n" +
                "      <Delay>PT30S</Delay>\r\n" +
                "    </LogonTrigger>\r\n" +
                "    <CalendarTrigger>\r\n" +
                "      <StartBoundary>2026-01-01T12:00:00</StartBoundary>\r\n" +
                "      <Enabled>true</Enabled>\r\n" +
                "      <ScheduleByDay>\r\n" +
                "        <DaysInterval>1</DaysInterval>\r\n" +
                "      </ScheduleByDay>\r\n" +
                "    </CalendarTrigger>\r\n" +
                "  </Triggers>\r\n" +
                "  <Principals>\r\n" +
                "    <Principal id=\"Author\">\r\n" +
                "      <UserId>S-1-5-18</UserId>\r\n" +
                "      <RunLevel>HighestAvailable</RunLevel>\r\n" +
                "    </Principal>\r\n" +
                "  </Principals>\r\n" +
                "  <Settings>\r\n" +
                "    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\r\n" +
                "    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n" +
                "    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n" +
                "    <AllowHardTerminate>true</AllowHardTerminate>\r\n" +
                "    <StartWhenAvailable>true</StartWhenAvailable>\r\n" +
                "    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>\r\n" +
                "    <AllowStartOnDemand>true</AllowStartOnDemand>\r\n" +
                "    <Enabled>true</Enabled>\r\n" +
                "    <Hidden>false</Hidden>\r\n" +
                "    <RunOnlyIfIdle>false</RunOnlyIfIdle>\r\n" +
                "    <WakeToRun>false</WakeToRun>\r\n" +
                "    <ExecutionTimeLimit>PT15M</ExecutionTimeLimit>\r\n" +
                "    <Priority>7</Priority>\r\n" +
                "  </Settings>\r\n" +
                "  <Actions Context=\"Author\">\r\n" +
                "    <Exec>\r\n" +
                "      <Command>" + SecurityElement.Escape(program) + "</Command>\r\n" +
                "      <Arguments>/Printer=Central</Arguments>\r\n" +
                "    </Exec>\r\n" +
                "  </Actions>\r\n" +
                "</Task>\r\n";
        }
    }
}
