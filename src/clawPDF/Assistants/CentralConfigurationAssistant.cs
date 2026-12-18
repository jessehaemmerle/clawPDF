using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using clawSoft.clawPDF.Helper;
using clawSoft.clawPDF.Shared.Assistants;
using clawSoft.clawPDF.Shared.Helper;
using clawSoft.clawPDF.Shared.ViewModels;
using clawSoft.clawPDF.Shared.Views;

namespace clawSoft.clawPDF.Assistants
{
    /// <summary>
    ///     Puts a central configuration file to use that the user entered in the application settings: the
    ///     profiles and printer settings of the file are read at once (not only at the next start), and the
    ///     printers it names can be created. For a path that the administrator published for the whole
    ///     computer this is not needed: a scheduled task of the setup creates its printers.
    /// </summary>
    internal class CentralConfigurationAssistant
    {
        /// <param name="fileBefore">The central configuration file that was in use before the settings were edited</param>
        public void ApplyChangedFile(string fileBefore)
        {
            var file = CentralConfiguration.GetConfigFile(SettingsHelper.Settings.ApplicationSettings);
            if (string.Equals(file, fileBefore ?? "", StringComparison.OrdinalIgnoreCase))
                return;

            var translator = TranslationHelper.Instance.TranslatorInstance;
            var caption = translator.GetTranslation("ApplicationSettingsWindow", "CentralConfig", "Central configuration");

            if (file.Length > 0 && !CentralConfiguration.IsReachable(file))
            {
                var warning = translator.GetFormattedTranslation("ApplicationSettingsWindow", "CentralConfigNotReachable",
                    "The file\r\n\r\n{0}\r\n\r\ncan't be read at the moment. The path is saved: clawPDF uses the profiles of the file as soon as it can be read at a start.",
                    file);
                MessageWindow.ShowTopMost(warning, caption, MessageWindowButtons.OK, MessageWindowIcon.Warning);

                // what is still there comes from the file that was used before, not from this one
                CentralConfiguration.RemoveCentralEntries(SettingsHelper.Settings);
                SettingsHelper.SaveSettings();
            }

            // the saved settings are loaded again: this adds the profiles and printer settings of the new
            // file (or removes the central ones if the path was cleared)
            SettingsHelper.ReloadSettings();
            SettingsHelper.SaveSettings();

            var missing = CentralConfiguration.GetMissingPrinters(file);
            if (missing.Count == 0)
                return;

            var question = translator.GetFormattedTranslation("ApplicationSettingsWindow", "CentralPrintersQuestion",
                "The central configuration file has settings for printers that are not installed on this computer:\r\n\r\n{0}\r\n\r\nDo you want to add the printers now? This requires administrator rights.",
                string.Join("\r\n", missing.Select(n => "- " + n)));
            if (MessageWindow.ShowTopMost(question, caption, MessageWindowButtons.YesNo, MessageWindowIcon.Question) !=
                MessageWindowResponse.Yes)
                return;

            var stillMissing = missing;
            if (new UacAssistant().AddPrinters(missing))
            {
                // SetupHelper restarts the spooler after adding printers: give it a moment
                var watch = Stopwatch.StartNew();
                stillMissing = CentralConfiguration.GetMissingPrinters(file);
                while (stillMissing.Count > 0 && watch.ElapsedMilliseconds < 10000)
                {
                    Thread.Sleep(1000);
                    stillMissing = CentralConfiguration.GetMissingPrinters(file);
                }
            }

            // the settings of the new printers are taken from the file now
            SettingsHelper.ReloadSettings();
            SettingsHelper.SaveSettings();

            if (stillMissing.Count == 0)
                return;

            var failed = translator.GetFormattedTranslation("ApplicationSettingsWindow", "CentralPrintersFailed",
                "These printers could not be added:\r\n\r\n{0}\r\n\r\nTheir settings are used as soon as an administrator has added them.",
                string.Join("\r\n", stillMissing.Select(n => "- " + n)));
            MessageWindow.ShowTopMost(failed, caption, MessageWindowButtons.OK, MessageWindowIcon.Warning);
        }
    }
}
