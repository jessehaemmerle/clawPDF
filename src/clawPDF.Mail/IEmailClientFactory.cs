namespace clawSoft.clawPDF.Mail
{
    public interface IEmailClientFactory
    {
        IEmailClient CreateEmailClient();

        /// <summary>
        ///     Creates the e-mail client for the given type: Auto, ClassicOutlook, NewOutlook or Mapi
        /// </summary>
        IEmailClient CreateEmailClient(string clientType);
    }
}