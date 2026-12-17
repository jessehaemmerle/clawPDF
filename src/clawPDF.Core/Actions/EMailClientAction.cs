using System;
using System.Text.RegularExpressions;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using clawSoft.clawPDF.Core.Jobs;
using clawSoft.clawPDF.Core.Settings;
using clawSoft.clawPDF.Mail;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using NLog;
using System.Collections.Generic;
using PdfToSvg;
using Org.BouncyCastle.Cms;
using System.Linq;
using System.IO;
using clawSoft.clawPDF.Utilities;

namespace clawSoft.clawPDF.Core.Actions
{
    public class EMailClientAction : IAction
    {
        private const int ActionId = 11;
        private readonly IEmailClientFactory _emailClientFactory = new EmailClientFactory();
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private readonly string _signatureText;

        public EMailClientAction(string signatureText)
        {
            _signatureText = signatureText;
        }

        public EMailClientAction(IEmailClientFactory emailClientFactory, string signatureText)
        {
            _emailClientFactory = emailClientFactory;
            _signatureText = signatureText;
        }

        public ActionResult ProcessJob(IJob job)
        {
            try
            {
                _logger.Info("Launched client e-mail action");

                var message = new Email();
                var settings = job.Profile.EmailClient;

                // values read from the printed document become tokens: <Doc.Name>
                AddDocumentValueTokens(job, settings.DocumentValues);

                message.Subject = job.TokenReplacer.ReplaceTokens(job.Profile.EmailClient.Subject);
                message.Body = job.TokenReplacer.ReplaceTokens(job.Profile.EmailClient.Content);

                if (job.Profile.EmailClient.AddSignature) message.Body += _signatureText;

                message.From = job.TokenReplacer.ReplaceTokens(settings.From ?? "").Trim();

                if (job.Profile.EmailClient.Autodetect)
                    AddDetectedRecipients(job, message);

                // nothing detected (or detection switched off): use the recipients of the profile
                if (message.To.Count == 0)
                    AddRecipients(message.To, job.TokenReplacer.ReplaceTokens(job.Profile.EmailClient.Recipients ?? ""));

                AddRecipients(message.Cc, job.TokenReplacer.ReplaceTokens(settings.Cc ?? ""));
                AddRecipients(message.Bcc, job.TokenReplacer.ReplaceTokens(settings.Bcc ?? ""));

                _logger.Info("Recipients: To=[" + string.Join("; ", message.To) + "] Cc=[" + string.Join("; ", message.Cc) +
                             "] Bcc=[" + string.Join("; ", message.Bcc) + "] From=[" + message.From + "]");

                foreach (var file in PrepareAttachments(job, settings.AttachmentFilename))
                    message.Attachments.Add(new Attachment(file));

                _logger.Info("Starting e-mail client");

                var mailClient = _emailClientFactory.CreateEmailClient(settings.ClientType);
                _logger.Info("E-mail program: " + settings.ClientType + " -> " + (mailClient?.GetType().Name ?? "none"));

                if (mailClient == null)
                {
                    _logger.Error("No compatible e-mail client installed");
                    return new ActionResult(ActionId, 101);
                }

                var success = mailClient.ShowEmailClient(message);

                if (!success)
                {
                    _logger.Warn("Could not start e-mail client");
                    return new ActionResult(ActionId, 100);
                }

                _logger.Info("Done starting e-mail client");
                return new ActionResult();
            }
            catch (Exception ex)
            {
                _logger.Error("Exception in e-mail client Action \r\n" + ex.Message);
                return new ActionResult(ActionId, 999);
            }
        }

        /// <summary>
        ///     Adds the e-mail addresses found in the converted PDF. Addresses that belong to the stationery
        ///     (letterhead, footer of the paper templates) and the sender address are ignored, otherwise the
        ///     company's own address would become a recipient once a paper is used.
        /// </summary>
        private void AddDetectedRecipients(IJob job, Email message)
        {
            var detected = new List<string>();
            foreach (var file in job.OutputFiles.Where(f => f.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)))
                detected.AddRange(ExtractEmailsFromPdf(file).Select(e => e.Trim()));
            detected = detected.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            // the addresses of the papers and of the sender are only needed if the document contains addresses
            var ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (detected.Count > 0)
            {
                if (!string.IsNullOrWhiteSpace(message.From))
                    ignored.Add(message.From.Trim());

                AddPaperAddresses(job, ignored);
            }

            var used = detected.Where(e => !ignored.Contains(e)).ToList();
            foreach (var email in used)
                message.To.Add(email);

            _logger.Info("Detected e-mail addresses: [" + string.Join("; ", detected) + "], ignored (paper/sender): [" +
                         string.Join("; ", detected.Except(used, StringComparer.OrdinalIgnoreCase)) + "]");
        }

        /// <summary>
        ///     Adds the e-mail addresses printed on the papers: the paper of this job and all papers of the paper
        ///     library. The addresses of a paper are read once and remembered until the paper file changes.
        /// </summary>
        private void AddPaperAddresses(IJob job, ISet<string> addresses)
        {
            PaperAddressCache cache = null;
            try
            {
                cache = new PaperAddressCache(PaperAddressCache.DefaultFile);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "The cache of the paper addresses is not available");
            }

            foreach (var paper in GetStationeryFiles(job))
            {
                try
                {
                    var paperAddresses = cache != null
                        ? cache.GetAddresses(paper.File, paper.Length, paper.LastWriteTimeUtc, ExtractEmailsFromPdf)
                        : ExtractEmailsFromPdf(paper.File);

                    foreach (var email in paperAddresses)
                        addresses.Add(email.Trim());
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Could not read the e-mail addresses of the paper " + paper.File);
                }
            }

            if (cache != null && !cache.Save())
                _logger.Debug("The cache of the paper addresses could not be written");
        }

        private class StationeryFile
        {
            public string File;
            public long Length;
            public DateTime LastWriteTimeUtc;
        }

        private static IEnumerable<StationeryFile> GetStationeryFiles(IJob job)
        {
            var files = new List<StationeryFile>();

            var background = job.Profile.BackgroundPage;
            if (background.Enabled && !string.IsNullOrEmpty(background.File))
            {
                try
                {
                    var info = new FileInfo(background.File);
                    if (info.Exists)
                        files.Add(new StationeryFile { File = background.File, Length = info.Length, LastWriteTimeUtc = info.LastWriteTimeUtc });
                }
                catch (Exception)
                {
                    // not a usable path: there is no paper file to read
                }
            }

            // the listing of the library already tells size and date of every paper
            foreach (var paper in StationeryLibrary.GetPapers())
            {
                var file = StationeryLibrary.GetListedFile(paper);
                if (file != null && !files.Any(f => string.Equals(f.File, file, StringComparison.OrdinalIgnoreCase)))
                    files.Add(new StationeryFile { File = file, Length = paper.Length, LastWriteTimeUtc = paper.LastWriteTimeUtc });
            }

            return files;
        }

        private const string DocumentTokenPrefix = "Doc.";
        private const string AttachmentFolderName = "clawPDF-MailAttachments";
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

        private static void AddRecipients(ICollection<string> list, string recipients)
        {
            foreach (var recipient in recipients.Replace(',', ';').Split(';'))
                if (!string.IsNullOrWhiteSpace(recipient) && !list.Contains(recipient.Trim()))
                    list.Add(recipient.Trim());
        }

        /// <summary>
        ///     Reads "Name=Regular expression" definitions (one per line) and adds the first match of each
        ///     expression in the text of the converted PDF as token &lt;Doc.Name&gt;. The value is taken from
        ///     the group named "value", else from the first group, else from the whole match.
        /// </summary>
        private void AddDocumentValueTokens(IJob job, string definitions)
        {
            if (string.IsNullOrWhiteSpace(definitions))
                return;

            var pdf = job.OutputFiles.FirstOrDefault(f => f.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase));
            string text = null;

            if (pdf == null)
                _logger.Warn("Document values can only be read from PDF output");
            else
                try
                {
                    text = ExtractTextFromPdf(pdf);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Could not read the text of " + pdf);
                }

            foreach (var line in definitions.Replace("\r\n", "\n").Split('\n'))
            {
                var separator = line.IndexOf('=');
                if (separator <= 0)
                    continue;

                var name = line.Substring(0, separator).Trim();
                var pattern = line.Substring(separator + 1).Trim();
                if (name.Length == 0 || pattern.Length == 0)
                    continue;

                var value = "";
                if (text != null)
                {
                    try
                    {
                        var match = new Regex(pattern, RegexOptions.Multiline, RegexTimeout).Match(text);
                        if (match.Success)
                        {
                            var group = match.Groups["value"];
                            if (!group.Success)
                                group = match.Groups.Count > 1 ? match.Groups[1] : match.Groups[0];
                            value = Regex.Replace(group.Value, @"\s+", " ").Trim();
                        }
                    }
                    catch (ArgumentException ex)
                    {
                        _logger.Warn("Invalid regular expression for document value '" + name + "': " + ex.Message);
                    }
                    catch (RegexMatchTimeoutException)
                    {
                        _logger.Warn("Timeout while searching the document value '" + name + "'");
                    }
                }

                _logger.Debug("Document value " + name + " = " + value);
                job.TokenReplacer.AddStringToken(DocumentTokenPrefix + name, value);
            }
        }

        /// <summary>
        ///     Without a file name template the output files are attached as they are. Otherwise each file
        ///     is copied to a temporary folder under the name built from the template (e.g.
        ///     "Rechnung_&lt;Doc.Rechnungsnummer&gt;"), keeping its extension.
        /// </summary>
        private IEnumerable<string> PrepareAttachments(IJob job, string filenameTemplate)
        {
            if (string.IsNullOrWhiteSpace(filenameTemplate))
                return job.OutputFiles;

            var baseName = FileUtil.Instance.MakeValidFileName(job.TokenReplacer.ReplaceTokens(filenameTemplate)).Trim().TrimEnd('.');
            if (baseName.Length == 0)
                return job.OutputFiles;
            if (baseName.Length > 150)
                baseName = baseName.Substring(0, 150);

            var root = Path.Combine(Path.GetTempPath(), AttachmentFolderName);
            CleanUpOldAttachments(root);
            var folder = Path.Combine(root, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);

            var attachments = new List<string>();
            var counter = 0;
            foreach (var file in job.OutputFiles)
            {
                counter++;
                var name = job.OutputFiles.Count > 1 ? baseName + "_" + counter : baseName;
                var target = Path.Combine(folder, name + Path.GetExtension(file));
                File.Copy(file, target, true);
                attachments.Add(target);
            }

            return attachments;
        }

        private void CleanUpOldAttachments(string root)
        {
            try
            {
                if (!Directory.Exists(root))
                    return;

                foreach (var directory in Directory.GetDirectories(root))
                    if (Directory.GetCreationTime(directory) < DateTime.Now.AddDays(-1))
                        Directory.Delete(directory, true);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Could not clean up old attachments");
            }
        }

        private static string ExtractTextFromPdf(string pdfPath)
        {
            var text = new System.Text.StringBuilder();
            using (var reader = new PdfReader(pdfPath))
            using (var pdfDocument = new iText.Kernel.Pdf.PdfDocument(reader))
            {
                for (var i = 1; i <= pdfDocument.GetNumberOfPages(); i++)
                {
                    text.AppendLine(PdfTextExtractor.GetTextFromPage(pdfDocument.GetPage(i),
                        new LocationTextExtractionStrategy()));
                }
            }

            return text.ToString();
        }

        public static List<string> ExtractEmailsFromPdf(string pdfPath)
        {
            var emails = new List<string>();

            using (PdfReader reader = new PdfReader(pdfPath))
            {
                using (iText.Kernel.Pdf.PdfDocument pdfDocument = new iText.Kernel.Pdf.PdfDocument(reader))
                {
                    var pageCount = pdfDocument.GetNumberOfPages();
                    var regexPattern = new Regex(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b");

                    for (int i = 1; i <= pageCount; i++)
                    {
                        var pageContent = PdfTextExtractor.GetTextFromPage(pdfDocument.GetPage(i), new SimpleTextExtractionStrategy());
                        var matches = regexPattern.Matches(pageContent);

                        foreach (Match match in matches)
                        {
                            emails.Add(match.Value);
                        }
                    }
                }
            }

            return emails;
        }

        public static bool CheckEmailClientInstalled()
        {
            var emailClientFactory = new EmailClientFactory();
            return emailClientFactory.CreateEmailClient() != null;
        }
    }
}