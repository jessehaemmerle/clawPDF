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

            // When clawPDF runs for a print job, it is a background process: Windows does not let the
            // new e-mail window come to the front, so it would open hidden behind the printing program.
            BringToFront(mail);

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
        ///     Brings the window of the new e-mail (Outlook inspector) in front of all other windows.
        ///     Activation is restricted by Windows' foreground lock, but changing the z-order is not:
        ///     the window is made topmost for a moment, restored if minimized, and flashed in the taskbar.
        /// </summary>
        private void BringToFront(dynamic mail)
        {
            try
            {
                var inspector = mail.GetInspector;
                try
                {
                    inspector.Activate();
                }
                catch (Exception ex)
                {
                    _logger.Debug(ex, "Inspector.Activate failed");
                }

                var hwnd = IntPtr.Zero;
                try
                {
                    if (inspector is IOleWindow oleWindow)
                        oleWindow.GetWindow(out hwnd);
                }
                catch (Exception ex)
                {
                    _logger.Debug(ex, "IOleWindow.GetWindow failed");
                }

                // fallback: Outlook's inspector windows have the class "rctrl_renwnd32" and the caption
                // of the inspector
                if (hwnd == IntPtr.Zero)
                {
                    string caption = inspector.Caption;
                    if (!string.IsNullOrEmpty(caption))
                        hwnd = FindWindow("rctrl_renwnd32", caption);
                }

                if (hwnd == IntPtr.Zero)
                {
                    _logger.Error("Could not find the window of the new e-mail to bring it to the front");
                    return;
                }

                if (IsIconic(hwnd))
                    ShowWindow(hwnd, SwRestore);

                SetWindowPos(hwnd, HwndTopmost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpShowWindow);
                SetWindowPos(hwnd, HwndNoTopmost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpShowWindow);

                if (!SetForegroundWindow(hwnd))
                {
                    var flash = new FlashWInfo
                    {
                        cbSize = (uint)Marshal.SizeOf(typeof(FlashWInfo)),
                        hwnd = hwnd,
                        dwFlags = FlashwAll | FlashwTimerNoFg,
                        uCount = 3
                    };
                    FlashWindowEx(ref flash);
                }

                _logger.Info("E-mail window brought to the front");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Could not bring the e-mail window to the front");
            }
        }

        [ComImport]
        [Guid("00000114-0000-0000-C000-000000000046")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IOleWindow
        {
            void GetWindow(out IntPtr phwnd);
            void ContextSensitiveHelp([MarshalAs(UnmanagedType.Bool)] bool fEnterMode);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FlashWInfo
        {
            public uint cbSize;
            public IntPtr hwnd;
            public uint dwFlags;
            public uint uCount;
            public uint dwTimeout;
        }

        private static readonly IntPtr HwndTopmost = new IntPtr(-1);
        private static readonly IntPtr HwndNoTopmost = new IntPtr(-2);
        private const uint SwpNoSize = 0x0001;
        private const uint SwpNoMove = 0x0002;
        private const uint SwpShowWindow = 0x0040;
        private const int SwRestore = 9;
        private const uint FlashwAll = 0x00000003;
        private const uint FlashwTimerNoFg = 0x0000000C;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool FlashWindowEx(ref FlashWInfo pwfi);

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
                // not an error: the e-mail is complete, only the Outlook signature cannot be kept
                _logger.Info("Outlook does not allow reading " + name + " (0x" + ex.ErrorCode.ToString("X8") +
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