using System;
using System.Collections.Generic;
using clawSoft.clawPDF.Core.Settings;
using clawSoft.clawPDF.Core.Settings.Enums;
using clawSoft.clawPDF.Helper;
using clawSoft.clawPDF.Shared.Helper;
using pdfforge.DynamicTranslator;

namespace clawSoft.clawPDF.ViewModels.UserControls
{
    internal class GeneralTabViewModel : ApplicationSettingsViewModel
    {
        private ApplicationProperties _applicationProperties;
        private IList<Language> _languages;

        public GeneralTabViewModel()
        {
            Languages = Translator.FindTranslations(TranslationHelper.Instance.TranslationPath);
        }

        public ApplicationProperties ApplicationProperties
        {
            get => _applicationProperties;

            set
            {
                _applicationProperties = value;
                RaisePropertyChanged("ApplicationProperties");
            }
        }

        public IList<Language> Languages
        {
            get => _languages;
            set
            {
                _languages = value;
                RaisePropertyChanged("Languages");
            }
        }

        public IEnumerable<AskSwitchPrinter> AskSwitchPrinterValues =>
            new List<AskSwitchPrinter>
            {
                new AskSwitchPrinter(
                    TranslationHelper.Instance.TranslatorInstance.GetTranslation("ApplicationSettingsWindow", "Ask",
                        "Ask"), true),
                new AskSwitchPrinter(
                    TranslationHelper.Instance.TranslatorInstance.GetTranslation("ApplicationSettingsWindow", "Yes",
                        "Yes"), false)
            };

        public IEnumerable<AskPrinterDialogTopMost> AskPrinterDialogTopMostValues =>
            new List<AskPrinterDialogTopMost>
            {
                new AskPrinterDialogTopMost(
                    TranslationHelper.Instance.TranslatorInstance.GetTranslation("ApplicationSettingsWindow", "Yes",
                        "Yes"), true),
                new AskPrinterDialogTopMost(
                    TranslationHelper.Instance.TranslatorInstance.GetTranslation("ApplicationSettingsWindow", "No",
                         "No"), false)
            };

        public IEnumerable<EnumValue<UpdateInterval>> UpdateIntervals =>
            TranslationHelper.Instance.TranslatorInstance.GetEnumTranslation<UpdateInterval>();

        public IEnumerable<EnumValue<Theme>> ThemeValues =>
            TranslationHelper.Instance.TranslatorInstance.GetEnumTranslation<Theme>();

        public bool LanguageIsEnabled => true;

        public string CurrentLanguage
        {
            get => ApplicationSettings.Language;
            set => ApplicationSettings.Language = value;
        }

        // the path that the administrator published for the whole computer, "" if there is none
        private readonly string _machineCentralConfigFile = CentralConfiguration.GetMachineConfigFile();

        /// <summary>false if the administrator set the path: it can only be shown then</summary>
        public bool CentralConfigIsEditable => string.IsNullOrEmpty(_machineCentralConfigFile);

        public System.Windows.Visibility CentralConfigManagedVisibility =>
            CentralConfigIsEditable ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible;

        /// <summary>The central configuration file in use: the administrator's path or the user's own setting</summary>
        public string CentralConfigFile
        {
            get
            {
                if (!CentralConfigIsEditable)
                    return _machineCentralConfigFile;
                return ApplicationSettings == null ? "" : ApplicationSettings.CentralConfigFile;
            }
            set
            {
                // the administrator's path is never stored as the user's setting
                if (!CentralConfigIsEditable || ApplicationSettings == null)
                    return;
                // stored as typed (the field is updated with every key); blanks and quotes are ignored when it is used
                ApplicationSettings.CentralConfigFile = value ?? "";
                RaisePropertyChanged("CentralConfigFile");
            }
        }

        protected override void OnSettingsChanged(EventArgs e)
        {
            base.OnSettingsChanged(e);
            RaisePropertyChanged("CentralConfigFile");

            RaisePropertyChanged("Languages");
            RaisePropertyChanged("CurrentLanguage");
            RaisePropertyChanged("LanguageIsEnabled");
            RaisePropertyChanged("CurrentUpdateInterval");
            RaisePropertyChanged("UpdateIsEnabled");
        }

        public void UpdateIntervalChanged()
        {
            RaisePropertyChanged("DisplayUpdateWarning");
        }
    }
}