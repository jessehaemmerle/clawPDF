using System.Collections.Generic;
using System.Windows;
using System.Linq;
using clawSoft.clawPDF.Core.Settings;
using clawSoft.clawPDF.Core.Settings.Enums;
using clawSoft.clawPDF.Shared.Helper;
using pdfforge.DynamicTranslator;

namespace clawSoft.clawPDF.Shared.Views.ActionControls
{
    public partial class BackgroundActionControl : ActionControl
    {
        private static readonly TranslationHelper TranslationHelper = TranslationHelper.Instance;

        public BackgroundActionControl()
        {
            InitializeComponent();

            DisplayName = TranslationHelper.Instance.TranslatorInstance.GetTranslation("BackgroundSettings",
                "DisplayName", "Add background (only for PDF)");
            Description = TranslationHelper.Instance.TranslatorInstance.GetTranslation("BackgroundSettings",
                "Description",
                "Add a background to your PDF documents.\r\nThe background file must be a PDF file and may contain multiple pages.");

            TranslationHelper.Instance.TranslatorInstance.Translate(this);
            DataContextChanged += (sender, args) => LoadStationeryOptions();
            Loaded += (sender, args) => LoadStationeryOptions();
            PropertyChanged += (sender, args) =>
            {
                if (args.PropertyName == "CurrentProfile") LoadStationeryOptions();
            };
        }

        public class StationeryOption
        {
            public string Value { get; set; }
            public string Name { get; set; }
        }

        /// <summary>
        ///     Fills the paper list from the library folder. The paper selected in the profile is always part of
        ///     the list (even if the share is not reachable right now), so the binding never loses its value.
        /// </summary>
        private void LoadStationeryOptions()
        {
            if (CurrentProfile == null)
                return;

            var current = CurrentProfile.BackgroundPage.Stationery ?? "";
            var options = new List<StationeryOption>
            {
                new StationeryOption
                {
                    Value = "",
                    Name = TranslationHelper.Instance.TranslatorInstance.GetTranslation("BackgroundSettings",
                        "NoStationery", "(none - use the background file)")
                }
            };
            options.Add(new StationeryOption
            {
                Value = StationeryLibrary.AutomaticByRules,
                Name = TranslationHelper.Instance.TranslatorInstance.GetTranslation("BackgroundSettings",
                    "StationeryAutomatic", "Automatic (rules in Regeln.txt)")
            });
            var names = StationeryLibrary.GetNames();
            options.AddRange(names.Select(n => new StationeryOption { Value = n, Name = n }));

            if (current != "" && current != StationeryLibrary.AutomaticByRules && !names.Contains(current))
                options.Add(new StationeryOption
                {
                    Value = current,
                    Name = current + " " + TranslationHelper.Instance.TranslatorInstance.GetTranslation("BackgroundSettings",
                        "StationeryNotFound", "(not found in the paper library)")
                });

            StationeryComboBox.ItemsSource = options;
            StationeryComboBox.SelectedValue = current;
        }

        public static IEnumerable<EnumValue<BackgroundRepetition>> BackgroundRepetitionValues =>
            TranslationHelper.TranslatorInstance.GetEnumTranslation<BackgroundRepetition>();

        public override bool IsActionEnabled
        {
            get
            {
                if (CurrentProfile == null)
                    return false;
                return CurrentProfile.BackgroundPage.Enabled;
            }
            set => CurrentProfile.BackgroundPage.Enabled = value;
        }

        private void SelectBackgroundFileButton_OnClick(object sender, RoutedEventArgs e)
        {
            var title = TranslationHelper.Instance.TranslatorInstance.GetTranslation("BackgroundSettings",
                "SelectBackgroundFile", "Select background file");
            var filter =
                TranslationHelper.Instance.TranslatorInstance.GetTranslation("BackgroundSettings", "PDFFiles",
                    "PDF files")
                + @" (*.pdf)|*.pdf|"
                + TranslationHelper.Instance.TranslatorInstance.GetTranslation("BackgroundSettings", "AllFiles",
                    "All files")
                + @" (*.*)|*.*";

            FileDialogHelper.ShowSelectFileDialog(BackgroundFileTextBox, title, filter);
        }
    }
}