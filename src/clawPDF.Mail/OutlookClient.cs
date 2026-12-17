using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using NLog;

namespace clawSoft.clawPDF.Mail
{
    public class OutlookClient : IEmailClient
    {
        private const int OlBodyFormatText = 1;
        private const int OlBodyFormatHtml = 2;
        private const int OlBodyFormatRichText = 3;

        private static bool _outlookTypeWasDetermined;
        private static Type _outlookType;

        private readonly Logger _logger = LogManager.GetCurrentClassLogger();

        private static Type OutlookType
        {
            get
            {
                if (!_outlookTypeWasDetermined)
                {
                    _outlookTypeWasDetermined = true;
                    _outlookType = Type.GetTypeFromProgID("Outlook.Application");
                }

                return _outlookType;
            }
        }

        public virtual bool IsOutlookInstalled => OutlookType != null;

        public bool IsClientInstalled => IsOutlookInstalled;

        public bool ShowEmailClient(Email email)
        {
            _logger.Info("Starting Outlook");

            if (!IsClientInstalled)
            {
                _logger.Error("Outlook is not installed!");
                return false;
            }

            try
            {
                return ShowOutlook(email);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error while starting Outlook");
                return false;
            }
        }

        private bool ShowOutlook(Email email)
        {
            dynamic outlook = Activator.CreateInstance(OutlookType);

            if (outlook == null)
                return false;

            var mail = outlook.CreateItem(0);

            // Everything that Outlook allows to be written is set BEFORE the mail is displayed, so the
            // window is complete even if a later step is blocked.
            mail.To = string.Join(";", email.To);
            mail.CC = string.Join(";", email.Cc);
            mail.BCC = string.Join(";", email.Bcc);
            mail.Subject = email.Subject;

            foreach (var attachment in email.Attachments) mail.Attachments.Add(attachment.Filename);

            // The sender has to be set before the mail is displayed, so that Outlook inserts the
            // signature of that account
            if (!string.IsNullOrWhiteSpace(email.From))
                SetSender(outlook, mail, email.From.Trim());

            // Outlook inserts the signature when the mail is displayed, so the body is added afterwards
            mail.Display();

            // From here on the e-mail window is open: problems with the body must not make the action
            // fail, otherwise a second e-mail window would be opened by the fallback.
            try
            {
                if (mail.BodyFormat == OlBodyFormatHtml)
                    AddHtmlBody(mail, email.Body);
                else
                    AddTextBody(mail, email.Body);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Could not add the text to the e-mail");
            }

            _logger.Info("Done starting Outlook");

            return true;
        }

        /// <summary>
        ///     Outlook's object model guard (Trust Center, "Programmatic Access") can block READING the body
        ///     of an item (COMException, e.g. 0x80004004 E_ABORT), while writing it is still allowed.
        /// </summary>
        private string TryReadProperty(Func<string> read, string name)
        {
            try
            {
                return read();
            }
            catch (COMException ex)
            {
                _logger.Error("Outlook does not allow reading " + name + " (0x" + ex.ErrorCode.ToString("X8") +
                             "), the text is inserted without the Outlook signature. Allow programmatic access in Outlook's Trust Center to keep the signature.");
                return null;
            }
        }

        /// <summary>
        ///     Uses the Outlook account with the given address. If there is no such account, the address
        ///     is used as "send on behalf of" (shared or delegated mailbox).
        /// </summary>
        private void SetSender(dynamic outlook, dynamic mail, string address)
        {
            try
            {
                foreach (var account in outlook.Session.Accounts)
                {
                    string smtpAddress = account.SmtpAddress;
                    if (string.Equals(smtpAddress, address, StringComparison.OrdinalIgnoreCase))
                    {
                        mail.SendUsingAccount = account;
                        _logger.Info("Sending with Outlook account " + address);
                        return;
                    }
                }

                mail.SentOnBehalfOfName = address;
                _logger.Info("Sending on behalf of " + address);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Could not set the sender " + address);
            }
        }

        private void AddHtmlBody(dynamic mail, string body)
        {
            if (!EmlClient.LooksLikeHtml(body)) body = EmlClient.TextToHtml(body);

            // the current body contains the signature that Outlook inserted
            string html = TryReadProperty(() => (string)mail.HTMLBody, "the e-mail body");

            if (html == null)
            {
                mail.HTMLBody = body.IndexOf("<html", StringComparison.OrdinalIgnoreCase) >= 0
                    ? body
                    : "<html><body>" + body + "</body></html>";
                return;
            }

            var bodyMatch = Regex.Match(html, "<body.*?>", RegexOptions.IgnoreCase | RegexOptions.Singleline);

            if (bodyMatch.Success)
            {
                var bodyTag = bodyMatch.Groups[0].Value;
                html = html.Replace(bodyTag, bodyTag + body);
            }
            else
            {
                html = "<html><body>" + body + "</body></html>";
            }

            mail.HTMLBody = html;
        }

        private void AddTextBody(dynamic mail, string body)
        {
            string current = TryReadProperty(() => (string)mail.Body, "the e-mail body");
            mail.Body = body + (current ?? "");
        }
    }
}