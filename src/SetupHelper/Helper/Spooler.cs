using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Threading;

namespace clawSoft.clawPDF.SetupHelper.Helper
{
    /// <summary>
    ///     Stops and starts the Windows print spooler.
    ///     Stopping must really end the spooler process: only then the port monitor DLL is released and can be
    ///     replaced. A port monitor can keep the process from ending after the service reported "stopped"
    ///     (clawmon up to 0.9.16 did so once it had printed). The process is therefore given a moment and
    ///     terminated if it does not end. Print jobs are kept by Windows in spool files and survive this.
    /// </summary>
    internal class Spooler
    {
        private const string ServiceName = "Spooler";
        private const string ProcessName = "spoolsv";

        private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(30);
        // how long the process may take to end by itself, and how long to wait for it after that
        private static readonly TimeSpan ProcessExitTimeout = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan ProcessEndTimeout = TimeSpan.FromSeconds(90);
        private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(180);
        private const int MaxFailedStarts = 5;

        // set once the service turned out not to be startable
        private static bool _cannotStart;

        public static void stop()
        {
            var watch = Stopwatch.StartNew();
            try
            {
                using (var service = new ServiceController(ServiceName))
                {
                    var processId = GetProcessId(service);

                    if (service.Status == ServiceControllerStatus.Stopped && processId == 0)
                    {
                        Console.WriteLine("Spooler: already stopped.");
                        return;
                    }

                    if (service.Status != ServiceControllerStatus.Stopped &&
                        service.Status != ServiceControllerStatus.StopPending)
                    {
                        RememberDependentServices(service);
                        try
                        {
                            // stops the services that depend on the spooler as well
                            service.Stop();
                        }
                        catch (InvalidOperationException ex)
                        {
                            Console.WriteLine("Spooler: stop request failed: " + ex.Message);
                        }
                    }

                    var stopped = WaitForStatus(service, ServiceControllerStatus.Stopped, StopTimeout);
                    Console.WriteLine("Spooler: service " + (stopped ? "stopped" : "did not stop") + " after " +
                                      watch.ElapsedMilliseconds + " ms.");

                    EndProcess(processId);
                    EndStrayProcesses(service);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Spooler: could not stop: " + ex.Message);
            }
            finally
            {
                Console.WriteLine("Spooler: stop took " + watch.ElapsedMilliseconds + " ms.");
            }
        }

        public static void start()
        {
            EnsureRunning();
        }

        /// <summary>
        ///     Starts the spooler if needed and waits until it runs. A spooler that hangs while stopping is ended first.
        /// </summary>
        /// <returns>true if the spooler runs</returns>
        public static bool EnsureRunning()
        {
            var watch = Stopwatch.StartNew();
            var stuckSince = (TimeSpan?)null;
            var failedStarts = 0;

            try
            {
                using (var service = new ServiceController(ServiceName))
                {
                    while (watch.Elapsed < StartTimeout)
                    {
                        service.Refresh();

                        switch (service.Status)
                        {
                            case ServiceControllerStatus.Running:
                                if (watch.ElapsedMilliseconds > 500)
                                    Console.WriteLine("Spooler: running after " + watch.ElapsedMilliseconds + " ms.");
                                RestartDependentServices();
                                return true;

                            case ServiceControllerStatus.Stopped:
                                stuckSince = null;

                                // A spooler that can't be started (e.g. the service is disabled) must not
                                // keep the setup waiting again and again.
                                if (_cannotStart)
                                    return false;
                                if (service.StartType == ServiceStartMode.Disabled)
                                {
                                    Console.WriteLine("Spooler: the service is disabled and can't be started.");
                                    _cannotStart = true;
                                    return false;
                                }

                                // a process left over from an earlier stop still holds the port monitor
                                EndStrayProcesses(service);
                                try
                                {
                                    service.Start();
                                }
                                catch (InvalidOperationException ex)
                                {
                                    Console.WriteLine("Spooler: start request failed: " + ex.Message);
                                    if (++failedStarts >= MaxFailedStarts)
                                    {
                                        Console.WriteLine("Spooler: giving up to start the service.");
                                        _cannotStart = true;
                                        return false;
                                    }

                                    Thread.Sleep(1000);
                                }

                                break;

                            case ServiceControllerStatus.StopPending:
                                if (stuckSince == null)
                                    stuckSince = watch.Elapsed;
                                else if (watch.Elapsed - stuckSince.Value > ProcessExitTimeout)
                                {
                                    Console.WriteLine("Spooler: hangs while stopping.");
                                    EndProcess(GetProcessId(service), TimeSpan.Zero, ProcessEndTimeout);
                                    stuckSince = null;
                                }

                                break;
                        }

                        Thread.Sleep(250);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Spooler: could not start: " + ex.Message);
            }

            Console.WriteLine("Spooler: not running after " + watch.ElapsedMilliseconds + " ms.");
            return false;
        }

        private static bool WaitForStatus(ServiceController service, ServiceControllerStatus status, TimeSpan timeout)
        {
            var watch = Stopwatch.StartNew();
            while (watch.Elapsed < timeout)
            {
                service.Refresh();
                if (service.Status == status)
                    return true;
                Thread.Sleep(250);
            }

            service.Refresh();
            return service.Status == status;
        }

        private static void EndProcess(int processId)
        {
            EndProcess(processId, ProcessExitTimeout, ProcessEndTimeout);
        }

        /// <summary>
        ///     Waits until the spooler process is gone. If it does not end by itself, it is terminated.
        ///     The process is watched by its id: a process that is ending can't be opened any more, not
        ///     even to wait for it.
        /// </summary>
        private static void EndProcess(int processId, TimeSpan grace, TimeSpan limit)
        {
            if (processId == 0 || !IsSpoolerProcess(processId))
                return;

            var watch = Stopwatch.StartNew();
            if (WaitUntilGone(processId, grace))
                return;

            Console.WriteLine("Spooler: the process " + processId + " does not end, terminating it.");
            try
            {
                // needed to end a system process when not running as LocalSystem
                Process.EnterDebugMode();
            }
            catch (Exception)
            {
            }

            try
            {
                using (var process = Process.GetProcessById(processId))
                {
                    process.Kill();
                }
            }
            catch (Exception ex)
            {
                // e.g. the process is already ending; Windows removes it after a while
                Console.WriteLine("Spooler: could not terminate the process: " + ex.Message);
            }

            if (WaitUntilGone(processId, limit))
                Console.WriteLine("Spooler: the process ended after " + watch.ElapsedMilliseconds + " ms.");
            else
                Console.WriteLine("Spooler: the process " + processId + " still exists after " +
                                  watch.ElapsedMilliseconds + " ms.");
        }

        private static bool WaitUntilGone(int processId, TimeSpan timeout)
        {
            var watch = Stopwatch.StartNew();
            while (IsSpoolerProcess(processId))
            {
                if (watch.Elapsed >= timeout)
                    return false;
                Thread.Sleep(100);
            }

            return true;
        }

        /// <summary>true while a spooler process with this id exists (never another process that got the id)</summary>
        private static bool IsSpoolerProcess(int processId)
        {
            try
            {
                using (var process = Process.GetProcessById(processId))
                {
                    return string.Equals(process.ProcessName, ProcessName, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (ArgumentException)
            {
                // no process with this id
                return false;
            }
            catch (InvalidOperationException)
            {
                // ended meanwhile
                return false;
            }
        }

        /// <summary>
        ///     Ends spooler processes that still exist although the service is stopped: they hang while ending
        ///     and keep the port monitor DLL loaded.
        /// </summary>
        private static void EndStrayProcesses(ServiceController service)
        {
            try
            {
                service.Refresh();
                if (service.Status != ServiceControllerStatus.Stopped)
                    return;

                foreach (var process in Process.GetProcessesByName(ProcessName))
                {
                    int id;
                    using (process)
                    {
                        // the spooler is a service: session 0
                        if (process.SessionId != 0)
                            continue;
                        id = process.Id;
                    }

                    EndProcess(id, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(15));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Spooler: could not look for left-over processes: " + ex.Message);
            }
        }

        private static readonly List<string> DependentServices = new List<string>();

        // Stopping the spooler stops the services that depend on it. Those that start automatically
        // (e.g. a fax service) are started again afterwards; services started on demand are left alone.
        private static void RememberDependentServices(ServiceController service)
        {
            try
            {
                foreach (var dependent in service.DependentServices)
                    using (dependent)
                    {
                        if (dependent.Status == ServiceControllerStatus.Running &&
                            dependent.StartType == ServiceStartMode.Automatic &&
                            !DependentServices.Contains(dependent.ServiceName))
                            DependentServices.Add(dependent.ServiceName);
                    }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Spooler: could not read the dependent services: " + ex.Message);
            }
        }

        private static void RestartDependentServices()
        {
            foreach (var name in DependentServices.ToArray())
            {
                try
                {
                    using (var dependent = new ServiceController(name))
                    {
                        if (dependent.Status == ServiceControllerStatus.Stopped)
                        {
                            dependent.Start();
                            Console.WriteLine("Spooler: started the dependent service " + name + " again.");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Spooler: could not start the dependent service " + name + ": " + ex.Message);
                }
            }

            DependentServices.Clear();
        }

        /// <summary>The id of the process that hosts the spooler service, 0 if there is none</summary>
        private static int GetProcessId(ServiceController service)
        {
            try
            {
                var status = new SERVICE_STATUS_PROCESS();
                int needed;
                if (QueryServiceStatusEx(service.ServiceHandle, SC_STATUS_PROCESS_INFO, ref status,
                        Marshal.SizeOf(typeof(SERVICE_STATUS_PROCESS)), out needed))
                    return status.dwProcessId;
            }
            catch (Exception)
            {
            }

            return 0;
        }

        private const int SC_STATUS_PROCESS_INFO = 0;

        [StructLayout(LayoutKind.Sequential)]
        private struct SERVICE_STATUS_PROCESS
        {
            public int dwServiceType;
            public int dwCurrentState;
            public int dwControlsAccepted;
            public int dwWin32ExitCode;
            public int dwServiceSpecificExitCode;
            public int dwCheckPoint;
            public int dwWaitHint;
            public int dwProcessId;
            public int dwServiceFlags;
        }

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool QueryServiceStatusEx(SafeHandle hService, int infoLevel,
            ref SERVICE_STATUS_PROCESS lpBuffer, int cbBufSize, out int pcbBytesNeeded);
    }
}
