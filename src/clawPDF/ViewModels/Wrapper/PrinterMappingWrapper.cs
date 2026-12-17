using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using clawSoft.clawPDF.Core.Settings;
using clawSoft.clawPDF.Properties;
using clawSoft.clawPDF.Shared.Helper;

namespace clawSoft.clawPDF.ViewModels.Wrapper
{
    internal class PrinterMappingWrapper : INotifyPropertyChanged
    {
        private ConversionProfile _conversionProfile;
        private string _primaryPrinter;
        private string _printerName;

        public PrinterMappingWrapper(PrinterMapping printerMapping, IEnumerable<ConversionProfile> profiles)
        {
            PrinterMapping = printerMapping;
            PrinterName = printerMapping.PrinterName;
            Profile = profiles.FirstOrDefault(p => p.Guid == printerMapping.ProfileGuid);
        }

        public PrinterMapping PrinterMapping { get; }

        public class PaperChoice
        {
            public string Value { get; set; }
            public string Name { get; set; }
        }

        private static string Translate(string key, string fallback)
        {
            return TranslationHelper.Instance.TranslatorInstance.GetTranslation("PrinterTab", key, fallback);
        }

        public static IList<PaperChoice> GetPaperChoices()
        {
            var choices = new List<PaperChoice>
            {
                new PaperChoice { Value = "", Name = Translate("PaperAsProfile", "(as defined in the profile)") },
                new PaperChoice { Value = StationeryLibrary.AutomaticByRules, Name = Translate("PaperAutomatic", "Automatic (by rules)") },
                new PaperChoice { Value = StationeryLibrary.NoPaper, Name = Translate("PaperNone", "No paper") }
            };
            choices.AddRange(StationeryLibrary.GetNames().Select(n => new PaperChoice { Value = n, Name = n }));
            return choices;
        }

        /// <summary>Paper for this printer (see PrinterMapping.Stationery)</summary>
        public string Stationery
        {
            get => PrinterMapping.Stationery;
            set
            {
                PrinterMapping.Stationery = value;
                OnPropertyChanged("Stationery");
                OnPropertyChanged("StationeryDisplay");
            }
        }

        public string StationeryDisplay
        {
            get
            {
                var choice = GetPaperChoices().FirstOrDefault(c => c.Value == PrinterMapping.Stationery);
                return choice != null ? choice.Name : PrinterMapping.Stationery;
            }
        }

        /// <summary>The mapping is managed centrally and will be replaced at the next start</summary>
        public bool IsCentral => PrinterMapping.IsCentral;

        public string PrinterName
        {
            get => _printerName;
            set
            {
                _printerName = value;
                PrinterMapping.PrinterName = _printerName;
                OnPropertyChanged("PrinterName");
                OnPropertyChanged("PrinterDisplayName");
                OnPropertyChanged("IsPrimaryPrinter");
            }
        }

        private bool _isInstalled = true;

        /// <summary>A clawPDF printer with this name exists on this computer</summary>
        public bool IsInstalled
        {
            get => _isInstalled;
            set
            {
                if (value == _isInstalled) return;
                _isInstalled = value;
                OnPropertyChanged("IsInstalled");
                OnPropertyChanged("PrinterDisplayName");
            }
        }

        /// <summary>The printer name, marked if the printer is not installed (its settings are dropped at the next start)</summary>
        public string PrinterDisplayName =>
            IsInstalled ? PrinterName : PrinterName + " " + Translate("NotInstalled", "(not installed)");

        public ConversionProfile Profile
        {
            get => _conversionProfile;
            set
            {
                _conversionProfile = value;
                PrinterMapping.ProfileGuid = _conversionProfile == null ? "" : _conversionProfile.Guid;
                OnPropertyChanged("Profile");
            }
        }

        public bool IsPrimaryPrinter => PrinterName != null && PrinterName == PrimaryPrinter;

        public string PrimaryPrinter
        {
            get => _primaryPrinter;
            set
            {
                if (value == _primaryPrinter) return;
                _primaryPrinter = value;
                OnPropertyChanged("PrimaryPrinter");
                OnPropertyChanged("IsPrimaryPrinter");
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        [NotifyPropertyChangedInvocator]
        protected virtual void OnPropertyChanged(string propertyName)
        {
            var handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}