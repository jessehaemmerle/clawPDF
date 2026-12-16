using System;
using System.Text;
using clawSoft.clawPDF.Core.Settings.Enums;
using pdfforge.DataStorage;

// Custom Code starts here
// START_CUSTOM_SECTION:INCLUDES

// END_CUSTOM_SECTION:INCLUDES
// Custom Code ends here. Do not edit below

// ! This file is generated automatically.
// ! Do not edit it outside the sections for custom code.
// ! These changes will be deleted during the next generation run

namespace clawSoft.clawPDF.Core.Settings
{
    /// <summary>
    ///     Adds a page background to the resulting document
    /// </summary>
    public class BackgroundPage
    {
        public BackgroundPage()
        {
            Init();
        }

        /// <summary>
        ///     Enables the BackgroundPage action
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        ///     Filename of the PDF that will be used as background
        /// </summary>
        public string File { get; set; }

        /// <summary>
        ///     If true, the background will be placed on the attachment as well
        /// </summary>
        public bool OnAttachment { get; set; }

        /// <summary>
        ///     If true, the background will be placed on the cover as well
        /// </summary>
        public bool OnCover { get; set; }

        /// <summary>
        ///     Defines the way the background document is repeated. Valid values are: NoRepetition, RepeatAllPages, RepeatLastPage
        /// </summary>
        public BackgroundRepetition Repetition { get; set; }

        /// <summary>
        ///     Name of a paper (stationery) from the paper library folder. If set, it is used instead of File.
        /// </summary>
        public string Stationery
        {
            get => _stationery;
            set => _stationery = value ?? "";
        }

        private string _stationery = "";

        private void Init()
        {
            Enabled = false;
            File = "";
            OnAttachment = false;
            OnCover = false;
            Repetition = BackgroundRepetition.RepeatLastPage;
            Stationery = "";
        }

        public void ReadValues(Data data, string path)
        {
            try
            {
                Enabled = bool.Parse(data.GetValue(@"" + path + @"Enabled"));
            }
            catch
            {
                Enabled = false;
            }

            try
            {
                File = Data.UnescapeString(data.GetValue(@"" + path + @"File"));
            }
            catch
            {
                File = "";
            }

            try
            {
                OnAttachment = bool.Parse(data.GetValue(@"" + path + @"OnAttachment"));
            }
            catch
            {
                OnAttachment = false;
            }

            try
            {
                OnCover = bool.Parse(data.GetValue(@"" + path + @"OnCover"));
            }
            catch
            {
                OnCover = false;
            }

            try
            {
                Repetition = (BackgroundRepetition)Enum.Parse(typeof(BackgroundRepetition),
                    data.GetValue(@"" + path + @"Repetition"));
            }
            catch
            {
                Repetition = BackgroundRepetition.RepeatLastPage;
            }

            try
            {
                Stationery = Data.UnescapeString(data.GetValue(@"" + path + @"Stationery"));
            }
            catch
            {
                Stationery = "";
            }
        }

        public void StoreValues(Data data, string path)
        {
            data.SetValue(@"" + path + @"Enabled", Enabled.ToString());
            data.SetValue(@"" + path + @"File", Data.EscapeString(File));
            data.SetValue(@"" + path + @"OnAttachment", OnAttachment.ToString());
            data.SetValue(@"" + path + @"OnCover", OnCover.ToString());
            data.SetValue(@"" + path + @"Repetition", Repetition.ToString());
            data.SetValue(@"" + path + @"Stationery", Data.EscapeString(Stationery));
        }

        public BackgroundPage Copy()
        {
            var copy = new BackgroundPage();

            copy.Enabled = Enabled;
            copy.File = File;
            copy.OnAttachment = OnAttachment;
            copy.OnCover = OnCover;
            copy.Repetition = Repetition;
            copy.Stationery = Stationery;

            return copy;
        }

        public override bool Equals(object o)
        {
            if (!(o is BackgroundPage)) return false;
            var v = o as BackgroundPage;

            if (!Enabled.Equals(v.Enabled)) return false;
            if (!File.Equals(v.File)) return false;
            if (!OnAttachment.Equals(v.OnAttachment)) return false;
            if (!OnCover.Equals(v.OnCover)) return false;
            if (!Repetition.Equals(v.Repetition)) return false;
            if (!Stationery.Equals(v.Stationery)) return false;

            return true;
        }

        public override string ToString()
        {
            var sb = new StringBuilder();

            sb.AppendLine("Enabled=" + Enabled);
            sb.AppendLine("File=" + File);
            sb.AppendLine("OnAttachment=" + OnAttachment);
            sb.AppendLine("OnCover=" + OnCover);
            sb.AppendLine("Repetition=" + Repetition);
            sb.AppendLine("Stationery=" + Stationery);

            return sb.ToString();
        }

        public override int GetHashCode()
        {
            // ReSharper disable once BaseObjectGetHashCodeCallInGetHashCode
            return base.GetHashCode();
        }

        // Custom Code starts here
        // START_CUSTOM_SECTION:GENERAL
        // END_CUSTOM_SECTION:GENERAL
        // Custom Code ends here. Do not edit below
    }
}