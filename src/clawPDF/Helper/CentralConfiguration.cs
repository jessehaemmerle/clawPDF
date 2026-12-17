using System;
using System.IO;
using System.Linq;
using System.Text;
using clawSoft.clawPDF.Core.Settings;
using Microsoft.Win32;
using NLog;
using pdfforge.DataStorage.Storage;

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

            if (!File.Exists(file))
            {
                Logger.Warn("The central configuration " + file + " is not reachable, the last known central profiles are used");
                return;
            }

            clawPDFSettings central;
            try
            {
                central = SettingsHelper.CreateEmptySettings();
                central.LoadData(new IniStorage(Encoding.UTF8), file, SettingsHelper.UpgradeSettings);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Could not read the central configuration " + file);
                return;
            }

            RemoveCentralEntries(settings);

            foreach (var profile in central.ConversionProfiles)
            {
                if (string.IsNullOrEmpty(profile.Guid))
                    continue;

                profile.IsCentral = true;
                foreach (var existing in settings.ConversionProfiles.Where(p => p.Guid == profile.Guid).ToList())
                    settings.ConversionProfiles.Remove(existing);
                settings.ConversionProfiles.Add(profile);
            }

            foreach (var mapping in central.ApplicationSettings.PrinterMappings)
            {
                if (string.IsNullOrEmpty(mapping.PrinterName))
                    continue;

                mapping.IsCentral = true;
                foreach (var existing in settings.ApplicationSettings.PrinterMappings
                             .Where(m => string.Equals(m.PrinterName, mapping.PrinterName, StringComparison.OrdinalIgnoreCase)).ToList())
                    settings.ApplicationSettings.PrinterMappings.Remove(existing);
                settings.ApplicationSettings.PrinterMappings.Add(mapping);
            }

            Logger.Info("Central configuration " + file + ": " + central.ConversionProfiles.Count + " profile(s), " +
                        central.ApplicationSettings.PrinterMappings.Count + " printer mapping(s)");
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
