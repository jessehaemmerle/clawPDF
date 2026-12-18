using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Navigation;
using clawSoft.clawPDF.Helper;
using clawSoft.clawPDF.Shared.Helper;
using clawSoft.clawPDF.Utilities;
using clawSoft.clawPDF.ViewModels.UserControls;
using Microsoft.Win32;
using pdfforge.DynamicTranslator;

namespace clawSoft.clawPDF.Views.UserControls
{
    internal partial class GeneralTab
    {
        private static readonly TranslationHelper TranslationHelper = TranslationHelper.Instance;

        public GeneralTab()
        {
            InitializeComponent();
            if (TranslationHelper.IsInitialized) TranslationHelper.TranslatorInstance.Translate(this);
        }

        public Action PreviewLanguageAction { private get; set; }

        public GeneralTabViewModel ViewModel => (GeneralTabViewModel)DataContext;

        public Visibility RequiresUacVisibility =>
            new OsHelper().UserIsAdministrator() ? Visibility.Collapsed : Visibility.Visible;

        private void LanguagePreviewButton_Click(object sender, RoutedEventArgs e)
        {
            TranslationHelper.Instance.SetTemporaryTranslation((Language)LanguageBox.SelectionBoxItem);
            TranslationHelper.Instance.TranslatorInstance.Translate(this);
            TranslationHelper.Instance.TranslateProfileList(SettingsHelper.Settings.ConversionProfiles);
            //overwrite items of comboboxes with translated items
            ChangeDefaultPrinterComboBox.ItemsSource = ViewModel.AskSwitchPrinterValues;
            ChangeDefaultPrinterComboBox.SelectedValue = ViewModel.ApplicationSettings.AskSwitchDefaultPrinter;
            ChangePrinterDialogTopMostComboBox.ItemsSource = ViewModel.AskPrinterDialogTopMostValues;
            ChangePrinterDialogTopMostComboBox.SelectedValue = ViewModel.ApplicationSettings.PrinterDialogTopMost;
            PreviewLanguageAction();
        }

        private void CentralConfigBrowseButton_OnClick(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = TranslationHelper.TranslatorInstance.GetTranslation("ApplicationSettingsWindow", "IniFileFilter",
                    "INI files (*.ini)|*.ini"),
                CheckFileExists = true
            };

            try
            {
                // start in the folder of the current file, if there is one
                var current = CentralConfiguration.ExpandUserPath(ViewModel.CentralConfigFile);
                var folder = current.Length == 0 ? null : Path.GetDirectoryName(current);
                if (!string.IsNullOrEmpty(folder) && Path.IsPathRooted(folder))
                    dialog.InitialDirectory = folder;
            }
            catch (ArgumentException)
            {
                // not a usable path: the dialog starts where Windows suggests
            }

            if (dialog.ShowDialog() == true)
                ViewModel.CentralConfigFile = dialog.FileName;
        }

        private void DownloadHyperlink_OnRequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            Process.Start(Urls.clawPDFWebsiteURL);
            e.Handled = true;
        }
    }
}