using SystemInterface.Microsoft.Win32;
using SystemWrapper.Microsoft.Win32;

namespace clawSoft.clawPDF.Mail
{
    public class EmailClientFactory : IEmailClientFactory
    {
        private readonly IRegistry _registryWrap;

        public EmailClientFactory()
        {
            _registryWrap = new RegistryWrap();
        }

        public EmailClientFactory(IRegistry registryWrap)
        {
            _registryWrap = registryWrap;
        }

        public const string ClientTypeAuto = "Auto";
        public const string ClientTypeClassicOutlook = "ClassicOutlook";
        public const string ClientTypeNewOutlook = "NewOutlook";
        public const string ClientTypeMapi = "Mapi";

        public IEmailClient CreateEmailClient(string clientType)
        {
            switch (clientType)
            {
                case ClientTypeClassicOutlook:
                {
                    var outlook = CreateOutlookClient();
                    return outlook.IsOutlookInstalled ? outlook : null;
                }
                case ClientTypeNewOutlook:
                    return new EmlClient(true);
                case ClientTypeMapi:
                {
                    var mapiClient = CreateMapiClient();
                    if (!mapiClient.IsMapiClientInstalled)
                        return null;
                    mapiClient.StartInOwnThread = true;
                    return mapiClient;
                }
                default:
                    return CreateEmailClient();
            }
        }

        /// <summary>
        ///     True if the user switched to the new Outlook for Windows (toggle in Outlook), or if only the
        ///     new Outlook is installed. The new Outlook supports neither COM automation nor Simple MAPI.
        /// </summary>
        public bool UsesNewOutlook()
        {
            var toggle = _registryWrap.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Office\16.0\Outlook\Preferences", "UseNewOutlook", null);
            if (toggle != null && toggle.ToString() == "1")
                return EmlClient.NewOutlookExecutable != null;

            return EmlClient.NewOutlookExecutable != null && !CreateOutlookClient().IsOutlookInstalled;
        }

        public IEmailClient CreateEmailClient()
        {
            if (UsesNewOutlook())
                return new EmlClient(true);

            var defaultMailClientName = FindDefaultMailClientName();

            if (defaultMailClientName != null)
            {
                var outlookClient = CreateOutlookClient();
                // if automating classic Outlook fails, open the e-mail as a draft file instead
                if (defaultMailClientName.Contains("Outlook") && outlookClient.IsOutlookInstalled)
                    return new FallbackEmailClient(outlookClient, new EmlClient(false));
            }

            var mapiClient = CreateMapiClient();
            if (mapiClient.IsMapiClientInstalled)
            {
                mapiClient.StartInOwnThread = true;

                return mapiClient;
            }

            // no MAPI client registered: let the default app for .eml files open the draft
            return new EmlClient(false);
        }

        protected virtual OutlookClient CreateOutlookClient()
        {
            return new OutlookClient();
        }

        protected virtual MapiClient CreateMapiClient()
        {
            return new MapiClient(_registryWrap);
        }

        private string FindDefaultMailClientName()
        {
            var mailClient = _registryWrap.GetValue(@"HKEY_CURRENT_USER\SOFTWARE\Clients\Mail", "", null);
            if (mailClient != null)
                return mailClient.ToString();

            mailClient = _registryWrap.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Clients\Mail", "", null);
            if (mailClient != null)
                return mailClient.ToString();

            return null;
        }
    }
}