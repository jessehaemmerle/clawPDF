using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using NLog;

namespace clawSoft.clawPDF.Mail
{
    /// <summary>
    ///     Opens a new e-mail by writing an unsent draft (.eml with "X-Unsent: 1") and opening it.
    ///     This is the only way to hand a prepared e-mail with attachments to the new Outlook for
    ///     Windows, which supports neither COM automation nor Simple MAPI. Classic Outlook also opens
    ///     such files as a new e-mail.
    /// </summary>
    public class EmlClient : IEmailClient
    {
        private const string DraftFolderName = "clawPDF-MailAttachments";
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private readonly bool _preferNewOutlook;

        public EmlClient(bool preferNewOutlook)
        {
            _preferNewOutlook = preferNewOutlook;
        }

        public bool IsClientInstalled => true;

        public bool ShowEmailClient(Email email)
        {
            try
            {
                var file = WriteDraft(email);
                OpenDraft(file);
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Could not open the e-mail draft");
                return false;
            }
        }

        private string WriteDraft(Email email)
        {
            var folder = Path.Combine(Path.GetTempPath(), DraftFolderName, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "E-Mail.eml");
            File.WriteAllText(file, BuildDraft(email), new UTF8Encoding(false));
            _logger.Info("E-mail draft written to " + file);
            return file;
        }

        private void OpenDraft(string file)
        {
            var newOutlook = NewOutlookExecutable;
            var handler = GetEmlHandler();

            // The documented way is opening the file with its default app. If the user works with the
            // new Outlook but .eml files are associated with another program, start the new Outlook
            // directly with the file.
            if (_preferNewOutlook && newOutlook != null &&
                handler.IndexOf("olk.exe", StringComparison.OrdinalIgnoreCase) < 0)
            {
                _logger.Info("Opening draft with " + newOutlook);
                Process.Start(new ProcessStartInfo(newOutlook, "\"" + file + "\"") { UseShellExecute = false });
                return;
            }

            _logger.Info("Opening draft with the default app for .eml files (" + handler + ")");
            Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
        }

        /// <summary>Path of the new Outlook (app execution alias), or null if it is not installed.</summary>
        public static string NewOutlookExecutable
        {
            get
            {
                var alias = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    @"Microsoft\WindowsApps\olk.exe");
                return File.Exists(alias) ? alias : null;
            }
        }

        // ---- MIME ---------------------------------------------------------------------------------

        /// <summary>Builds an unsent RFC 5322 / MIME message (multipart/mixed: HTML body + attachments).</summary>
        public static string BuildDraft(Email email)
        {
            var boundary = "----=_clawPDF_" + Guid.NewGuid().ToString("N");
            var sb = new StringBuilder();

            AppendHeader(sb, "X-Unsent", "1");
            if (!string.IsNullOrWhiteSpace(email.From))
                AppendHeader(sb, "From", email.From);
            AppendAddressHeader(sb, "To", email.To);
            AppendAddressHeader(sb, "Cc", email.Cc);
            AppendAddressHeader(sb, "Bcc", email.Bcc);
            AppendHeader(sb, "Subject", EncodeWord(email.Subject ?? ""));
            AppendHeader(sb, "MIME-Version", "1.0");
            AppendHeader(sb, "Content-Type", "multipart/mixed; boundary=\"" + boundary + "\"");
            sb.Append("\r\n");

            sb.Append("--").Append(boundary).Append("\r\n");
            sb.Append("Content-Type: text/html; charset=utf-8\r\n");
            sb.Append("Content-Transfer-Encoding: base64\r\n\r\n");
            AppendBase64(sb, Encoding.UTF8.GetBytes(ToHtml(email.Body ?? "")));

            foreach (var attachment in email.Attachments)
            {
                var name = Path.GetFileName(attachment.Filename).Replace("\"", "");
                var encodedName = EncodeWord(name);
                sb.Append("--").Append(boundary).Append("\r\n");
                sb.Append("Content-Type: ").Append(GetMimeType(name)).Append("; name=\"").Append(encodedName).Append("\"\r\n");
                sb.Append("Content-Disposition: attachment; filename=\"").Append(encodedName).Append("\"\r\n");
                sb.Append("Content-Transfer-Encoding: base64\r\n\r\n");
                AppendBase64(sb, File.ReadAllBytes(attachment.Filename));
            }

            sb.Append("--").Append(boundary).Append("--\r\n");
            return sb.ToString();
        }

        private static void AppendHeader(StringBuilder sb, string name, string value)
        {
            // values may come from the printed document: never allow line breaks (header injection)
            var clean = (value ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            sb.Append(name).Append(": ").Append(clean).Append("\r\n");
        }

        private static void AppendAddressHeader(StringBuilder sb, string name, IEnumerable<string> addresses)
        {
            var list = addresses.Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()).ToList();
            if (list.Count > 0)
                AppendHeader(sb, name, string.Join(", ", list));
        }

        /// <summary>RFC 2047 encoded word for non-ASCII text, ASCII text stays as it is.</summary>
        private static string EncodeWord(string text)
        {
            text = (text ?? "").Replace("\r", " ").Replace("\n", " ");
            if (text.All(c => c >= 0x20 && c < 0x7f))
                return text;
            return "=?utf-8?B?" + Convert.ToBase64String(Encoding.UTF8.GetBytes(text)) + "?=";
        }

        private static void AppendBase64(StringBuilder sb, byte[] data)
        {
            var base64 = Convert.ToBase64String(data);
            for (var i = 0; i < base64.Length; i += 76)
                sb.Append(base64, i, Math.Min(76, base64.Length - i)).Append("\r\n");
        }

        private static readonly System.Text.RegularExpressions.Regex HtmlTagPattern =
            new System.Text.RegularExpressions.Regex(@"<\s*/?\s*(html|body|p|br|div|span|table|tr|td|b|i|u|a|img|font|strong|em|ul|ol|li|h[1-6])\b",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// <summary>
        ///     True if the text contains HTML markup. A single "&lt;" (e.g. in a value like &lt;RE-0042&gt;)
        ///     does not make a text HTML.
        /// </summary>
        public static bool LooksLikeHtml(string text)
        {
            return !string.IsNullOrEmpty(text) && HtmlTagPattern.IsMatch(text);
        }

        /// <summary>Plain text is HTML-encoded line by line, HTML is used as it is.</summary>
        public static string TextToHtml(string text)
        {
            var html = new StringBuilder();
            foreach (var line in (text ?? "").Replace("\r\n", "\n").Split('\n'))
                html.Append("<p class=\"MsoNormal\" style=\"margin:0\">")
                    .Append(line.Length == 0 ? "&nbsp;" : WebUtility.HtmlEncode(line))
                    .Append("</p>");
            return html.ToString();
        }

        private static string ToHtml(string body)
        {
            string content;
            if (LooksLikeHtml(body))
            {
                content = body;
            }
            else
            {
                content = TextToHtml(body);
            }

            if (content.IndexOf("<html", StringComparison.OrdinalIgnoreCase) >= 0)
                return content;
            return "<html><head><meta charset=\"utf-8\"></head><body>" + content + "</body></html>";
        }

        private static string GetMimeType(string fileName)
        {
            switch (Path.GetExtension(fileName).ToLowerInvariant())
            {
                case ".pdf": return "application/pdf";
                case ".png": return "image/png";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".tif":
                case ".tiff": return "image/tiff";
                case ".svg": return "image/svg+xml";
                case ".txt": return "text/plain";
                default: return "application/octet-stream";
            }
        }

        // ---- file association -----------------------------------------------------------------------

        private static string GetEmlHandler()
        {
            try
            {
                uint length = 0;
                AssocQueryString(AssocfNone, AssocstrExecutable, ".eml", null, null, ref length);
                if (length == 0)
                    return "";
                var sb = new StringBuilder((int)length);
                return AssocQueryString(AssocfNone, AssocstrExecutable, ".eml", null, sb, ref length) == 0
                    ? sb.ToString()
                    : "";
            }
            catch (Exception)
            {
                return "";
            }
        }

        private const int AssocfNone = 0;
        private const int AssocstrExecutable = 2;

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        private static extern uint AssocQueryString(int flags, int str, string pszAssoc, string pszExtra,
            [Out] StringBuilder pszOut, ref uint pcchOut);
    }
}
