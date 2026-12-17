using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Threading;
using System.Windows.Forms;
using clawSoft.clawPDF.SetupHelper.Helper;
using clawSoft.clawPDF.Shared.Helper;

namespace clawSoft.clawPDF.SetupHelper.Driver
{
    internal class Actions
    {
        public static bool CheckIfPrinterNotInstalled()
        {
            bool resultCode;
            clawPDFInstaller installer = new clawPDFInstaller();
            try
            {
                if (installer.IsclawPDFPrinterInstalled())
                    resultCode = true;
                else
                    resultCode = false;
            }
            finally
            { }
            return resultCode;
        }

        public static bool AddPrinter(string name)
        {
            return AddPrinters(new[] { name });
        }

        /// <summary>
        ///     Adds clawPDF printers. Printers that are already installed with the clawPDF driver count as added.
        ///     The spooler is restarted once at the end if a printer was created.
        /// </summary>
        /// <returns>true if all printers are installed afterwards</returns>
        public static bool AddPrinters(IEnumerable<string> names)
        {
            var installer = new clawPDFInstaller();
            var printerHelper = new PrinterHelper();
            var installed = printerHelper.GetclawPDFPrinters();
            var allAdded = true;
            var anyAdded = false;

            foreach (var name in names.Select(n => (n ?? "").Trim()).Where(n => n.Length > 0)
                         .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (installed.Any(p => string.Equals(p, name, StringComparison.OrdinalIgnoreCase)))
                {
                    Console.WriteLine("The clawPDF printer '" + name + "' is already installed.");
                    continue;
                }

                if (!PrinterHelper.IsAllowedPrinterName(name))
                {
                    Console.WriteLine("Invalid printer name '" + name + "'.");
                    allAdded = false;
                    continue;
                }

                if (installer.AddCustomclawPDFPrinter(name))
                {
                    Console.WriteLine("Printer '" + name + "' added.");
                    anyAdded = true;
                }
                else
                {
                    allAdded = false;
                }
            }

            if (anyAdded)
            {
                Spooler.stop();
                Spooler.start();
            }

            return allAdded;
        }

        /// <summary>Splits a list of printer names separated by commas (a comma cannot be part of a printer name)</summary>
        public static string[] SplitPrinterNames(string names)
        {
            return (names ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(n => n.Trim()).Where(n => n.Length > 0).ToArray();
        }

        public static bool RemovePrinter(string name)
        {
            bool resultCode;
            clawPDFInstaller installer = new clawPDFInstaller();
            try
            {
                if (installer.DeleteCustomclawPDFPrinter(name))
                    resultCode = true;
                else
                    resultCode = false;
            }
            finally
            { }
            return resultCode;
        }

        public static bool IsRepairRequired()
        {
            var printerHelper = new PrinterHelper();
            return !printerHelper.GetclawPDFPrinters().Any();
        }

        public static void WaitForPrintSpooler()
        {
            ServiceController printSpooler = new ServiceController("Spooler");

            Stopwatch stopwatch = Stopwatch.StartNew();

            while (printSpooler.Status != ServiceControllerStatus.Running && stopwatch.ElapsedMilliseconds < 120000)
            {
                printSpooler.Refresh();
                Thread.Sleep(3000);
            }

            stopwatch.Stop();

            if (printSpooler.Status != ServiceControllerStatus.Running)
            {
            }
        }

        public static bool InstallclawPDFPrinter()
        {
            bool printerInstalled;
            string clawmonpath;
            Utilities.OsHelper osHelper = new Utilities.OsHelper();
            clawPDFInstaller installer = new clawPDFInstaller();
            try
            {
                if (Environment.Is64BitOperatingSystem && !osHelper.IsArm64())
                {
                    clawmonpath = Path.GetDirectoryName(Application.ExecutablePath) + @"\clawmon\x64\";
                }
                else if (!Environment.Is64BitOperatingSystem && !osHelper.IsArm64())
                {
                    clawmonpath = Path.GetDirectoryName(Application.ExecutablePath) + @"\clawmon\x86\";
                }
                else if (osHelper.IsArm64())
                {
                    clawmonpath = Path.GetDirectoryName(Application.ExecutablePath) + @"\clawmon\arm64\";
                }
                else
                {
                    clawmonpath = Path.GetDirectoryName(Application.ExecutablePath) + @"\clawmon\x64\";
                }

                if (installer.InstallclawPDFPrinter(clawmonpath, "clawPDF.exe"))
                    printerInstalled = true;
                else
                    printerInstalled = false;
            }
            finally
            { }
            return printerInstalled;
        }

        public static bool UninstallclawPDFPrinter()
        {
            return UninstallclawPDFPrinter(false);
        }

        /// <param name="removeAllPrinters">
        ///     Also remove the further printers that use the clawPDF driver (when clawPDF is uninstalled;
        ///     before an update they are kept)
        /// </param>
        public static bool UninstallclawPDFPrinter(bool removeAllPrinters)
        {
            clawPDFInstaller installer = new clawPDFInstaller();

            if (removeAllPrinters)
            {
                foreach (var printer in new PrinterHelper().GetclawPDFPrinters())
                {
                    if (installer.DeleteCustomclawPDFPrinter(printer))
                        Console.WriteLine("Printer '" + printer + "' removed.");
                }
            }

            installer.UninstallclawPDFPrinter();
            return true;
        }
    }
}
