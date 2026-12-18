using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using clawSoft.clawPDF.Core.Settings;
using clawSoft.clawPDF.Helper;
using clawSoft.clawPDF.Shared.Assistants;
using clawSoft.clawPDF.Shared.Helper;
using clawSoft.clawPDF.Shared.Helper.Logging;
using clawSoft.clawPDF.Shared.ViewModels;
using clawSoft.clawPDF.Shared.Views;
using clawSoft.clawPDF.ViewModels.UserControls;
using Microsoft.Win32;
using pdfforge.DataStorage.Storage;

namespace clawSoft.clawPDF.Views.UserControls
{
    internal partial class DebugTab
    {
        private static readonly TranslationHelper TranslationHelper = TranslationHelper.Instance;

        public DebugTab()
        {
            InitializeComponent();
            InitializeComponent();
            if (TranslationHelper.IsInitialized) TranslationHelper.TranslatorInstance.Translate(this);
        }

        public Action<clawPDFSettings> UpdateSettings { get; set; }

        public DebugTabViewModel ViewModel => (DebugTabViewModel)DataContext;

        private void ShowLogButton_OnClick(object sender, RoutedEventArgs e)
        {
            if (File.Exists(LoggingHelper.LogFile))
            {
                Process.Start(LoggingHelper.LogFile);
            }
            else
            {
                var caption = TranslationHelper.Instance.TranslatorInstance.GetTranslation("ApplicationSettingsWindow",
                    "NoLogFile",
                    "No log file");
                var message = TranslationHelper.Instance.TranslatorInstance.GetTranslation("ApplicationSettingsWindow",
                    "NoLogFileAvailable", "There is currently no log file available.");
                MessageWindow.ShowTopMost(message, caption, MessageWindowButtons.OK, MessageWindowIcon.Warning);
            }
        }

        private void ClearLogButton_OnClick(object sender, RoutedEventArgs e)
        {
            // the logger keeps the file open: truncate it with sharing allowed instead of recreating it
            if (!File.Exists(LoggingHelper.LogFile))
                return;

            try
            {
                using (var stream = new FileStream(LoggingHelper.LogFile, FileMode.Open, FileAccess.Write,
                           FileShare.ReadWrite | FileShare.Delete))
                {
                    stream.SetLength(0);
                }
            }
            catch (IOException ex)
            {
                NLog.LogManager.GetCurrentClassLogger().Warn(ex, "Could not clear the log file");
            }
        }

        private void clawPDFTestPageButton_OnClick(object sender, RoutedEventArgs e)
        {
            if (!QuerySaveModifiedSettings())
                return;

            JobInfoQueue.Instance.AddTestPage();
        }

        private void WindowsTestPageButton_OnClick(object sender, RoutedEventArgs e)
        {
            if (!QuerySaveModifiedSettings())
                return;
            var printerHelper = new PrinterHelper();
            printerHelper.PrintWindowsTestPage(ViewModel.ApplicationSettings.PrimaryPrinter);
        }

        private bool QuerySaveModifiedSettings()
        {
            if (!AppSettingsAreModified())
                return true; //No changes -> proceed

            var message = TranslationHelper.Instance.TranslatorInstance.GetTranslation("ApplicationSettingsWindow",
                "AskSaveModifiedSettings",
                "You have modified the application settings. In order to print a test page with the new settings, you have to save them first.\r\nDo you want to save the application settings now?");
            var caption = TranslationHelper.Instance.TranslatorInstance.GetTranslation("ApplicationSettingsWindow",
                "AppSettings",
                "Application Settings");

            var response = MessageWindow.ShowTopMost(message, caption, MessageWindowButtons.YesNo,
                MessageWindowIcon.Question);
            if (response == MessageWindowResponse.Yes) //Proceed with saved settings
            {
                SaveAppSettings();
                return true;
            }

            if (response == MessageWindowResponse.No) //Proceed with old settings
                return true;
            return false; //Cancel Testprinting
        }

        private bool AppSettingsAreModified()
        {
            return !ViewModel.ApplicationSettings.Equals(SettingsHelper.Settings.ApplicationSettings);
        }

        private void SaveAppSettings()
        {
            SettingsHelper.Settings.ApplicationSettings = ViewModel.ApplicationSettings.Copy();
            SettingsHelper.ApplySettings(SettingsHelper.Settings);
        }

        private void SaveIniButton_OnClick(object sender, RoutedEventArgs e)
        {
            var saveFileDialog = new SaveFileDialog();

            saveFileDialog.Filter = TranslationHelper.Instance.TranslatorInstance.GetTranslation(
                "ApplicationSettingsWindow",
                "IniFileFilter", "INI files (*.ini)|*.ini");
            saveFileDialog.FileName = "clawPDF.ini";

            if (saveFileDialog.ShowDialog() != true)
                return;

            var ini = new IniStorage(Encoding.UTF8);
            SettingsHelper.Settings.SaveData(ini, saveFileDialog.FileName);
        }

        private void LoadIniButton_OnClick(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog();

            openFileDialog.Filter = TranslationHelper.Instance.TranslatorInstance.GetTranslation(
                "ApplicationSettingsWindow",
                "IniFileFilter", "INI files (*.ini)|*.ini");
            openFileDialog.FileName = "clawPDF.ini";

            if (openFileDialog.ShowDialog() != true)
                return;

            var message = TranslationHelper.Instance.TranslatorInstance.GetTranslation("ApplicationSettingsWindow",
                "LoadSettingsFromFileWarning",
                "By loading the file all settings and profiles will be overwritten. Do you want to continue?");
            var caption = TranslationHelper.Instance.TranslatorInstance.GetTranslation("ApplicationSettingsWindow",
                "OverwriteAllSettings",
                "Overwrite all settings");
            if (MessageWindow.ShowTopMost(message, caption, MessageWindowButtons.YesNo, MessageWindowIcon.Warning) !=
                MessageWindowResponse.Yes)
                return;

            var settings = SettingsHelper.LoadSettingsFromIni(openFileDialog.FileName);

            if (!SettingsHelper.CheckValidSettings(settings))
            {
                message = TranslationHelper.Instance.TranslatorInstance.GetTranslation("ApplicationSettingsWindow",
                    "InvalidSettingsWarning",
                    "The file does not appear to contain valid clawPDF settings.");
                caption = TranslationHelper.Instance.TranslatorInstance.GetTranslation("ApplicationSettingsWindow",
                    "InvalidSettings",
                    "Invalid settings");

                MessageWindow.ShowTopMost(message, caption, MessageWindowButtons.OK, MessageWindowIcon.Error);
                return;
            }

            // Where this user's central configuration comes from is not taken from a file: the file could
            // come from somebody else and would point clawPDF to their central profiles from now on.
            var current = ViewModel?.ApplicationSettings ?? SettingsHelper.Settings.ApplicationSettings;
            settings.ApplicationSettings.CentralConfigFile = current.CentralConfigFile;

            // the file only holds the settings of its printers: printers that do not exist on this
            // computer are created now, otherwise their settings would be dropped at the next start
            OfferToAddMissingPrinters(settings);

            SettingsHelper.ApplySettings(settings);

            if (UpdateSettings != null) UpdateSettings(settings);

            var viewModel = ViewModel;
            DataContext = null;
            viewModel.ApplicationSettings = settings.ApplicationSettings;
            DataContext = viewModel;
        }

        private static void OfferToAddMissingPrinters(clawPDFSettings settings)
        {
            var missing = SettingsHelper.GetMissingPrinters(settings);
            if (missing.Count == 0)
                return;

            var translator = TranslationHelper.Instance.TranslatorInstance;
            var caption = translator.GetTranslation("ApplicationSettingsWindow", "MissingPrinters", "Missing printers");
            var list = string.Join("\r\n", missing.Select(n => "- " + n));

            var invalid = missing.Where(n => !PrinterHelper.IsAllowedPrinterName(n)).ToList();
            var addable = missing.Except(invalid).ToList();

            if (addable.Count > 0)
            {
                var question = translator.GetFormattedTranslation("ApplicationSettingsWindow", "MissingPrintersQuestion",
                    "These printers from the file are not installed on this computer:\r\n\r\n{0}\r\n\r\nWithout the printer, its settings are removed the next time clawPDF starts. Do you want to add the printers now? This requires administrator rights.",
                    list);
                if (MessageWindow.ShowTopMost(question, caption, MessageWindowButtons.YesNo, MessageWindowIcon.Question) ==
                    MessageWindowResponse.Yes)
                    new UacAssistant().AddPrinters(addable);
                else
                    return;
            }

            // SetupHelper restarts the spooler after adding printers: give it a moment
            var stillMissing = SettingsHelper.GetMissingPrinters(settings);
            var stopwatch = Stopwatch.StartNew();
            while (stillMissing.Count > 0 && addable.Count > 0 && stopwatch.ElapsedMilliseconds < 10000)
            {
                Thread.Sleep(1000);
                stillMissing = SettingsHelper.GetMissingPrinters(settings);
            }

            if (stillMissing.Count == 0)
                return;

            var message = translator.GetFormattedTranslation("ApplicationSettingsWindow", "MissingPrintersFailed",
                "These printers could not be added:\r\n\r\n{0}\r\n\r\nTheir settings are removed the next time clawPDF starts. An administrator can add them under Settings > Printers or with SetupHelper.exe /Printer=Add /Name=...",
                string.Join("\r\n", stillMissing.Select(n => "- " + n)));
            MessageWindow.ShowTopMost(message, caption, MessageWindowButtons.OK, MessageWindowIcon.Warning);
        }
    }
}