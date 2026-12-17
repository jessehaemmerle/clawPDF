using System;
using System.IO;
using System.Linq;
using clawSoft.clawPDF.Core.Settings;
using Microsoft.Win32;
using NLog;

namespace clawSoft.clawPDF.Helper
{
    /// <summary>
    ///     Centrally managed profiles and printer settings.
    ///     An administrator exports clawPDF settings to an INI file (Settings → Debug → "Save settings to
    ///     file") and publishes its path machine-wide, e.g. by group policy or Intune:
    ///     HKLM\SOFTWARE\Policies\clawSoft\clawPDF (or HKLM\SOFTWARE\clawSoft\clawPDF), value CentralConfigFile.
    ///     At every start the profiles and printer mappings of that file are added to the user's settings
    ///     (marked as central). They replace user profiles with the same GUID and user mappings for the same
    ///     printer. Central entries that were removed from the file disappear. If the file is not reachable,
    ///     the last known central entries are kept.
    /// </summary>
    internal static class CentralConfiguration
    {
        public const string ValueName = "CentralConfigFile";
        private static readonly string[] RegistryKeys = { @"SOFTWARE\Policies\clawSoft\clawPDF", @"SOFTWARE\clawSoft\clawPDF" };
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        /// <summary>Path of the central configuration file, or "" if none is configured</summary>
        public static string GetConfigFile()
        {
            foreach (var keyName in RegistryKeys)
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using (var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (var key = hklm.OpenSubKey(keyName))
                    {
                        var value = key?.GetValue(ValueName) as string;
                        if (!string.IsNullOrWhiteSpace(value))
                            return Environment.ExpandEnvironmentVariables(value.Trim());
                    }
                }
                catch (Exception)
                {
                    // registry view not available
                }
            }

            return "";
        }

        /// <summary>Merges the central profiles and printer mappings into the given settings</summary>
        public static void Apply(clawPDFSettings settings)
        {
            Apply(settings, GetConfigFile());
        }

        internal static void Apply(clawPDFSettings settings, string file)
        {
            if (string.IsNullOrEmpty(file))
            {
                // central management was switched off: remove what came from it
                RemoveCentralEntries(settings);
                return;
            }

            clawPDFSettings central;
            try
            {
                // A share that does not answer (laptop outside the office) must not hold up every print
                // job: the file is read with a time limit, see NetworkPathGuard.
                if (!NetworkPathGuard.TryRun(file, () => Load(file), out central))
                {
                    Logger.Warn("The central configuration " + file + " does not answer, the last known central profiles are used");
                    return;
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Could not read the central configuration " + file);
                return;
            }

            if (central == null)
            {
                Logger.Warn("The central configuration " + file + " is not reachable, the last known central profiles are used");
                return;
            }

            RemoveCentralEntries(settings);

            // the loaded configuration is reused when the settings are loaded again: hand out copies
            foreach (var source in central.ConversionProfiles)
            {
                if (string.IsNullOrEmpty(source.Guid))
                    continue;

                var profile = source.Copy();
                profile.IsCentral = true;
                foreach (var existing in settings.ConversionProfiles.Where(p => p.Guid == profile.Guid).ToList())
                    settings.ConversionProfiles.Remove(existing);
                settings.ConversionProfiles.Add(profile);
            }

            foreach (var source in central.ApplicationSettings.PrinterMappings)
            {
                if (string.IsNullOrEmpty(source.PrinterName))
                    continue;

                var mapping = source.Copy();
                mapping.IsCentral = true;
                foreach (var existing in settings.ApplicationSettings.PrinterMappings
                             .Where(m => string.Equals(m.PrinterName, mapping.PrinterName, StringComparison.OrdinalIgnoreCase)).ToList())
                    settings.ApplicationSettings.PrinterMappings.Remove(existing);
                settings.ApplicationSettings.PrinterMappings.Add(mapping);
            }

            Logger.Info("Central configuration " + file + ": " + central.ConversionProfiles.Count + " profile(s), " +
                        central.ApplicationSettings.PrinterMappings.Count + " printer mapping(s)");
        }

        private static readonly object CacheLock = new object();
        private static string _cachedFile;
        private static string _cachedStamp;
        private static clawPDFSettings _cached;

        /// <summary>
        ///     Reads the central configuration. clawPDF loads its settings twice at every start: the file is only
        ///     read and parsed again if its size or modification time changed.
        /// </summary>
        /// <returns>null if the file does not exist</returns>
        private static clawPDFSettings Load(string file)
        {
            string stamp;
            try
            {
                var info = new FileInfo(file);
                if (!info.Exists)
                    return null;
                stamp = info.LastWriteTimeUtc.Ticks + "|" + info.Length;
            }
            catch (Exception)
            {
                // not a usable path
                return null;
            }

            lock (CacheLock)
            {
                if (_cached != null && _cachedStamp == stamp && string.Equals(_cachedFile, file, StringComparison.OrdinalIgnoreCase))
                    return _cached;
            }

            clawPDFSettings central;
            if (!SettingsHelper.TryLoadSettingsFromIni(file, out central))
                throw new IOException("The file could not be read.");

            lock (CacheLock)
            {
                _cachedFile = file;
                _cachedStamp = stamp;
                _cached = central;
            }

            return central;
        }

        private static void RemoveCentralEntries(clawPDFSettings settings)
        {
            foreach (var profile in settings.ConversionProfiles.Where(p => p.IsCentral).ToList())
                settings.ConversionProfiles.Remove(profile);
            foreach (var mapping in settings.ApplicationSettings.PrinterMappings.Where(m => m.IsCentral).ToList())
                settings.ApplicationSettings.PrinterMappings.Remove(mapping);
        }
    }
}
