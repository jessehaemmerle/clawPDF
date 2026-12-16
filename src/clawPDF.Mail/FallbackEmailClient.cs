using NLog;

namespace clawSoft.clawPDF.Mail
{
    /// <summary>
    ///     Tries the primary client and uses the fallback if the primary one fails (e.g. classic Outlook
    ///     cannot be automated because the user switched to the new Outlook).
    /// </summary>
    public class FallbackEmailClient : IEmailClient
    {
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private readonly IEmailClient _primary;
        private readonly IEmailClient _fallback;

        public FallbackEmailClient(IEmailClient primary, IEmailClient fallback)
        {
            _primary = primary;
            _fallback = fallback;
        }

        public bool IsClientInstalled => _primary.IsClientInstalled || _fallback.IsClientInstalled;

        public bool ShowEmailClient(Email email)
        {
            if (_primary.IsClientInstalled && _primary.ShowEmailClient(email))
                return true;

            _logger.Warn(_primary.GetType().Name + " could not open the e-mail, using " + _fallback.GetType().Name);
            return _fallback.ShowEmailClient(email);
        }
    }
}
