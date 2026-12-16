using System.Text;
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
    ///     Opens the default E-mail client with the converted document as attachment
    /// </summary>
    public class EmailClient
    {
        public EmailClient()
        {
            Init();
        }

        /// <summary>
        ///     Add the clawPDF signature to the mail
        /// </summary>
        public bool AddSignature { get; set; }

        /// <summary>
        ///     Body text of the E-mail
        /// </summary>
        public string Content { get; set; }

        /// <summary>
        ///     Enables the EmailClient action
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        ///     The list of receipients of the E-mail, i.e. info@someone.com; me@mywebsite.org
        /// </summary>
        public string Recipients { get; set; }

        /// <summary>
        ///     Automatic detection of email(s) in the PDF document
        /// </summary>
        public bool Autodetect { get; set; }

        /// <summary>
        ///     Subject line of the E-mail
        /// </summary>
        public string Subject { get; set; }

        /// <summary>
        ///     CC recipients of the E-mail, separated by commas or semicolons (tokens allowed)
        /// </summary>
        public string Cc { get; set; }

        /// <summary>
        ///     BCC recipients of the E-mail, separated by commas or semicolons (tokens allowed)
        /// </summary>
        public string Bcc { get; set; }

        /// <summary>
        ///     Sender: e-mail address of an Outlook account or of a mailbox to send on behalf of (tokens allowed)
        /// </summary>
        public string From { get; set; }

        /// <summary>
        ///     File name of the attachment without extension (tokens allowed). Empty: name of the output file
        /// </summary>
        public string AttachmentFilename { get; set; }

        /// <summary>
        ///     Values read from the printed document, one per line: Name=Regular expression. Available as token <Doc.Name>
        /// </summary>
        public string DocumentValues { get; set; }

        /// <summary>
        ///     E-mail program: Auto, ClassicOutlook, NewOutlook (draft file) or Mapi
        /// </summary>
        public string ClientType
        {
            get => _clientType;
            set => _clientType = string.IsNullOrEmpty(value) ? "Auto" : value;
        }

        private string _clientType = "Auto";

        private void Init()
        {
            AddSignature = true;
            Content = "";
            Enabled = false;
            Recipients = "";
            Subject = "";
            Cc = "";
            Bcc = "";
            From = "";
            AttachmentFilename = "";
            DocumentValues = "";
            ClientType = "Auto";
        }

        public void ReadValues(Data data, string path)
        {
            try
            {
                AddSignature = bool.Parse(data.GetValue(@"" + path + @"AddSignature"));
            }
            catch
            {
                AddSignature = true;
            }

            try
            {
                Content = Data.UnescapeString(data.GetValue(@"" + path + @"Content"));
            }
            catch
            {
                Content = "";
            }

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
                Recipients = Data.UnescapeString(data.GetValue(@"" + path + @"Recipients"));
            }
            catch
            {
                Recipients = "";
            }

            try
            {
                Autodetect = bool.Parse(data.GetValue(@"" + path + @"Autodetect"));
            }
            catch
            {
                Autodetect = true;
            }

            try
            {
                Subject = Data.UnescapeString(data.GetValue(@"" + path + @"Subject"));
            }
            catch
            {
                Subject = "";
            }

            try
            {
                Cc = Data.UnescapeString(data.GetValue(@"" + path + @"Cc"));
            }
            catch
            {
                Cc = "";
            }

            try
            {
                Bcc = Data.UnescapeString(data.GetValue(@"" + path + @"Bcc"));
            }
            catch
            {
                Bcc = "";
            }

            try
            {
                From = Data.UnescapeString(data.GetValue(@"" + path + @"From"));
            }
            catch
            {
                From = "";
            }

            try
            {
                AttachmentFilename = Data.UnescapeString(data.GetValue(@"" + path + @"AttachmentFilename"));
            }
            catch
            {
                AttachmentFilename = "";
            }

            try
            {
                DocumentValues = Data.UnescapeString(data.GetValue(@"" + path + @"DocumentValues"));
            }
            catch
            {
                DocumentValues = "";
            }

            try
            {
                ClientType = Data.UnescapeString(data.GetValue(@"" + path + @"ClientType"));
                if (string.IsNullOrEmpty(ClientType)) ClientType = "Auto";
            }
            catch
            {
                ClientType = "Auto";
            }
        }

        public void StoreValues(Data data, string path)
        {
            data.SetValue(@"" + path + @"AddSignature", AddSignature.ToString());
            data.SetValue(@"" + path + @"Content", Data.EscapeString(Content));
            data.SetValue(@"" + path + @"Enabled", Enabled.ToString());
            data.SetValue(@"" + path + @"Recipients", Data.EscapeString(Recipients));
            data.SetValue(@"" + path + @"Autodetect", Autodetect.ToString());
            data.SetValue(@"" + path + @"Subject", Data.EscapeString(Subject));
            data.SetValue(@"" + path + @"Cc", Data.EscapeString(Cc));
            data.SetValue(@"" + path + @"Bcc", Data.EscapeString(Bcc));
            data.SetValue(@"" + path + @"From", Data.EscapeString(From));
            data.SetValue(@"" + path + @"AttachmentFilename", Data.EscapeString(AttachmentFilename));
            data.SetValue(@"" + path + @"DocumentValues", Data.EscapeString(DocumentValues));
            data.SetValue(@"" + path + @"ClientType", Data.EscapeString(ClientType));
        }

        public EmailClient Copy()
        {
            var copy = new EmailClient();

            copy.AddSignature = AddSignature;
            copy.Content = Content;
            copy.Enabled = Enabled;
            copy.Recipients = Recipients;
            copy.Autodetect = Autodetect;
            copy.Subject = Subject;
            copy.Cc = Cc;
            copy.Bcc = Bcc;
            copy.From = From;
            copy.AttachmentFilename = AttachmentFilename;
            copy.DocumentValues = DocumentValues;
            copy.ClientType = ClientType;

            return copy;
        }

        public override bool Equals(object o)
        {
            if (!(o is EmailClient)) return false;
            var v = o as EmailClient;

            if (!AddSignature.Equals(v.AddSignature)) return false;
            if (!Content.Equals(v.Content)) return false;
            if (!Enabled.Equals(v.Enabled)) return false;
            if (!Recipients.Equals(v.Recipients)) return false;
            if (!Autodetect.Equals(v.Autodetect)) return false;
            if (!Subject.Equals(v.Subject)) return false;
            if (!Cc.Equals(v.Cc)) return false;
            if (!Bcc.Equals(v.Bcc)) return false;
            if (!From.Equals(v.From)) return false;
            if (!AttachmentFilename.Equals(v.AttachmentFilename)) return false;
            if (!DocumentValues.Equals(v.DocumentValues)) return false;
            if (!ClientType.Equals(v.ClientType)) return false;

            return true;
        }

        public override string ToString()
        {
            var sb = new StringBuilder();

            sb.AppendLine("AddSignature=" + AddSignature);
            sb.AppendLine("Content=" + Content);
            sb.AppendLine("Enabled=" + Enabled);
            sb.AppendLine("Recipients=" + Recipients);
            sb.AppendLine("Autodetect=" + Autodetect);
            sb.AppendLine("Subject=" + Subject);
            sb.AppendLine("Cc=" + Cc);
            sb.AppendLine("Bcc=" + Bcc);
            sb.AppendLine("From=" + From);
            sb.AppendLine("AttachmentFilename=" + AttachmentFilename);
            sb.AppendLine("DocumentValues=" + DocumentValues);
            sb.AppendLine("ClientType=" + ClientType);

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