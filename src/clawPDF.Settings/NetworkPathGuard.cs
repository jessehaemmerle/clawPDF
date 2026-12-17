using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace clawSoft.clawPDF.Core.Settings
{
    /// <summary>
    ///     Keeps clawPDF responsive when a network location does not answer (laptop outside the office, VPN
    ///     not connected, server down). Windows can block a single file access to such a location for 20
    ///     seconds and more, and clawPDF asks several times per print job (central configuration, paper library).
    ///     Calls for network locations run with a time limit. After a timeout, the location counts as not
    ///     reachable for a while, so the following calls return at once. Local drives are called directly.
    /// </summary>
    public static class NetworkPathGuard
    {
        private static readonly Dictionary<string, DateTime> Unreachable =
            new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        /// <summary>How long a call to a network location may take</summary>
        public static TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>How long a location that did not answer is skipped</summary>
        public static TimeSpan RetryAfter { get; set; } = TimeSpan.FromSeconds(60);

        /// <summary>
        ///     Runs a file system call for the given path. Exceptions of the call are passed on unchanged.
        /// </summary>
        /// <returns>false if the network location did not answer in time; result is then the default value</returns>
        public static bool TryRun<T>(string path, Func<T> call, out T result)
        {
            return TryRunAt(GetNetworkRoot(path), call, out result);
        }

        /// <summary>
        ///     Runs a call for a network location that was determined with <see cref="GetNetworkRoot" />
        ///     (null: local, the call runs directly).
        /// </summary>
        public static bool TryRunAt<T>(string root, Func<T> call, out T result)
        {
            result = default(T);

            if (root == null)
            {
                result = call();
                return true;
            }

            lock (Unreachable)
            {
                DateTime until;
                if (Unreachable.TryGetValue(root, out until))
                {
                    if (DateTime.UtcNow < until)
                        return false;
                    Unreachable.Remove(root);
                }
            }

            // A thread of its own, not the thread pool: the pool could be busy, and waiting for a free
            // pool thread must not look like a location that does not answer.
            var value = default(T);
            Exception error = null;
            var done = new ManualResetEventSlim(false);
            var worker = new Thread(() =>
            {
                try
                {
                    value = call();
                }
                catch (Exception ex)
                {
                    error = ex;
                }
                finally
                {
                    done.Set();
                }
            })
            {
                IsBackground = true,
                Name = "NetworkPathGuard"
            };
            worker.Start();

            if (!done.Wait(Timeout))
            {
                // the call stays blocked in the background until Windows gives up; its outcome is dropped
                lock (Unreachable)
                {
                    Unreachable[root] = DateTime.UtcNow + RetryAfter;
                }

                return false;
            }

            if (error != null)
                ExceptionDispatchInfo.Capture(error).Throw();

            result = value;
            return true;
        }

        /// <summary>
        ///     The share (\\server\share) or network drive of a path, or null for local drives and paths that
        ///     can't be classified
        /// </summary>
        public static string GetNetworkRoot(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            try
            {
                var root = Path.GetPathRoot(path.Trim());
                if (string.IsNullOrEmpty(root))
                    return null;

                if (root.StartsWith(@"\\", StringComparison.Ordinal))
                    return root.TrimEnd('\\');

                if (root.Length < 2 || root[1] != ':')
                    return null;

                switch (new DriveInfo(root.Substring(0, 2)).DriveType)
                {
                    case DriveType.Network:
                    case DriveType.NoRootDirectory:
                    case DriveType.Unknown:
                        return root.Substring(0, 2);
                    default:
                        return null;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Forgets which locations did not answer (for tests)</summary>
        public static void Reset()
        {
            lock (Unreachable)
            {
                Unreachable.Clear();
            }
        }
    }
}
