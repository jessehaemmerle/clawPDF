using System;
using System.ComponentModel;
using System.Diagnostics;

namespace clawSoft.clawPDF.Utilities
{
    public enum ShellExecuteResult
    {
        Success,
        Failed,
        RunAsWasDenied
    }

    public class ShellExecuteHelper
    {
        public ShellExecuteResult RunAsAdmin(string path, string arguments)
        {
            return RunAsAdmin(path, arguments, 10000);
        }

        /// <param name="timeoutMilliseconds">How long to wait for the program to finish</param>
        public ShellExecuteResult RunAsAdmin(string path, string arguments, int timeoutMilliseconds)
        {
            var psi = new ProcessStartInfo();

            psi.FileName = path;
            psi.Arguments = arguments;
            psi.CreateNoWindow = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;

            // Use ShellExecute and RunAs starting with Windows Vista
            if (Environment.OSVersion.Version.Major >= 6)
            {
                psi.UseShellExecute = true;
                psi.Verb = "runas";
            }

            try
            {
                var process = System.Diagnostics.Process.Start(psi);

                if (process == null)
                    return ShellExecuteResult.Failed;

                if (!process.WaitForExit(timeoutMilliseconds))
                    return ShellExecuteResult.Failed;

                return process.ExitCode == 0
                    ? ShellExecuteResult.Success
                    : ShellExecuteResult.Failed;
            }
            catch (Win32Exception)
            {
                return ShellExecuteResult.RunAsWasDenied;
            }
            catch (SystemException)
            {
                return ShellExecuteResult.Failed;
            }
        }
    }
}