using System;
using System.Diagnostics;
using System.IO;

namespace clawSoft.clawPDF.SetupHelper.Helper
{
    /// <summary>Runs the task scheduler command line of Windows</summary>
    internal static class SchTasks
    {
        /// <returns>true if schtasks.exe reported success</returns>
        public static bool Run(string arguments)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = Path.Combine(Environment.SystemDirectory, "schtasks.exe"),
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using (var process = new Process { StartInfo = startInfo })
                {
                    // both streams are read while the program runs, so it can never block on a full pipe
                    process.OutputDataReceived += (sender, e) => Log(e.Data);
                    process.ErrorDataReceived += (sender, e) => Log(e.Data);
                    process.Start();
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();

                    if (!process.WaitForExit(60000))
                    {
                        Console.WriteLine("schtasks " + arguments + ": no answer after 60 seconds.");
                        try
                        {
                            process.Kill();
                        }
                        catch (Exception)
                        {
                        }

                        return false;
                    }

                    // waits for the rest of the output
                    process.WaitForExit();
                    Console.WriteLine("schtasks " + arguments + ": exit code " + process.ExitCode);
                    return process.ExitCode == 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("schtasks " + arguments + ": " + ex.Message);
                return false;
            }
        }

        private static void Log(string line)
        {
            if (!string.IsNullOrWhiteSpace(line))
                Console.WriteLine("schtasks: " + line.Trim());
        }
    }
}
