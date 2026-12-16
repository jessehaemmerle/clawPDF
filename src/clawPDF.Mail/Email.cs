using System.Collections.Generic;

namespace clawSoft.clawPDF.Mail
{
    public class Email
    {
        public Email()
        {
            To = new List<string>();
            Cc = new List<string>();
            Bcc = new List<string>();
            Attachments = new List<Attachment>();
        }

        public ICollection<string> To { get; }
        /// <summary>
        ///     CC recipients
        /// </summary>
        public ICollection<string> Cc { get; }

        /// <summary>
        ///     BCC recipients
        /// </summary>
        public ICollection<string> Bcc { get; }

        /// <summary>
        ///     Sender address: an Outlook account or a mailbox to send on behalf of. Empty: default account.
        ///     Only supported by Outlook.
        /// </summary>
        public string From { get; set; }

        public string Subject { get; set; }
        public string Body { get; set; }
        public ICollection<Attachment> Attachments { get; }
    }
}