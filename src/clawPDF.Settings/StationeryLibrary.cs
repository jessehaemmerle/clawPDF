using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using clawSoft.clawPDF.Core.Settings.Enums;
using Microsoft.Win32;

namespace clawSoft.clawPDF.Core.Settings
{
    /// <summary>
    ///     Paper library (stationery): a folder, typically on a network share, in which every PDF file is a
    ///     paper. A paper with two pages has a first page (page 1) and a page for all following pages
    ///     (page 2); a paper with one page is used for every page.
    /// </summary>
    public static class StationeryLibrary
    {
        /// <summary>Machine-wide default, e.g. deployed by group policy: HKLM\SOFTWARE\clawSoft\clawPDF, value StationeryFolder</summary>
        public const string MachineRegistryKey = @"SOFTWARE\clawSoft\clawPDF";
        public const string MachineRegistryValue = "StationeryFolder";

        /// <summary>
        ///     Value of BackgroundPage.Stationery for "choose automatically by rules". It contains characters
        ///     that are invalid in file names, so it can never collide with a paper name.
        /// </summary>
        public const string AutomaticByRules = "<auto>";

        /// <summary>Value for "no paper" (used to override a paper of the profile, e.g. per printer)</summary>
        public const string NoPaper = "<none>";

        /// <summary>Rules file for the automatic selection, located in the library folder</summary>
        public const string RulesFileName = "Regeln.txt";

        /// <summary>The folder configured in the application settings of the current user (set by the application).</summary>
        public static string UserFolder { get; set; }

        /// <summary>The folder in use: the user's setting, otherwise the machine-wide default.</summary>
        public static string Folder
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(UserFolder))
                    return UserFolder.Trim();
                return ReadMachineFolder();
            }
        }

        /// <summary>A paper of the library with the file details that tell whether it changed</summary>
        public class Paper
        {
            /// <summary>Name of the paper: the file name without extension</summary>
            public string Name { get; set; }

            /// <summary>Name of the file in the library folder</summary>
            public string FileName { get; set; }

            public long Length { get; set; }
            public DateTime LastWriteTimeUtc { get; set; }
        }

        // The settings windows ask for the paper list for every row they draw: one listing of the folder
        // (often a network share) is reused for a moment instead of listing it again each time.
        private static readonly TimeSpan ListingLifetime = TimeSpan.FromSeconds(2);
        private static readonly object ListingLock = new object();
        private static string _listingFolder;
        private static DateTime _listingTime;
        private static IList<Paper> _listing;

        /// <summary>Names of all papers (PDF file names without extension), sorted. Empty if the folder is not available.</summary>
        public static IList<string> GetNames()
        {
            return GetPapers().Select(p => p.Name).ToList();
        }

        /// <summary>
        ///     All papers of the library, sorted by name. Empty if the folder is not available or (for a
        ///     network location) does not answer in time.
        /// </summary>
        public static IList<Paper> GetPapers()
        {
            var folder = Folder;
            if (string.IsNullOrEmpty(folder))
                return new List<Paper>();

            lock (ListingLock)
            {
                if (_listing != null && string.Equals(_listingFolder, folder, StringComparison.OrdinalIgnoreCase)
                                     && DateTime.UtcNow - _listingTime < ListingLifetime)
                    return _listing.ToList();
            }

            IList<Paper> papers;
            try
            {
                // one listing delivers names, sizes and dates: no further access per file is needed
                if (!NetworkPathGuard.TryRun(folder, () => ListPapers(folder), out papers))
                    papers = new List<Paper>();
            }
            catch (Exception)
            {
                papers = new List<Paper>();
            }

            lock (ListingLock)
            {
                _listingFolder = folder;
                _listingTime = DateTime.UtcNow;
                _listing = papers;
            }

            return papers.ToList();
        }

        private static IList<Paper> ListPapers(string folder)
        {
            return new DirectoryInfo(folder).GetFiles("*.pdf")
                .Select(f => new Paper
                {
                    Name = Path.GetFileNameWithoutExtension(f.Name),
                    FileName = f.Name,
                    Length = f.Length,
                    LastWriteTimeUtc = f.LastWriteTimeUtc
                })
                .OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        /// <summary>
        ///     The file that <see cref="GetFile" /> returns for the paper, or null if the listed file is not
        ///     that file (e.g. another extension that only matched the listing)
        /// </summary>
        public static string GetListedFile(Paper paper)
        {
            var file = GetFile(paper.Name);
            if (file == null || !string.Equals(Path.GetFileName(file), paper.FileName, StringComparison.OrdinalIgnoreCase))
                return null;

            return file;
        }

        /// <summary>
        ///     Full path of the paper with the given name, or null if the name is not a plain file name
        ///     (no path separators or "..") or no library folder is configured.
        /// </summary>
        public static string GetFile(string name)
        {
            var folder = Folder;
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrEmpty(folder))
                return null;

            name = name.Trim();
            if (name != Path.GetFileName(name) || name.Trim('.').Length == 0 ||
                name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                return null;

            return Path.Combine(folder, name + ".pdf");
        }

        /// <summary>
        ///     If the profile uses a paper from the library, its background file is set to that paper:
        ///     first page on page 1, last page of the paper on all following pages.
        ///     Returns false if a paper is selected but cannot be resolved.
        /// </summary>
        public static bool ApplyTo(ConversionProfile profile)
        {
            var background = profile.BackgroundPage;
            if (!background.Enabled || string.IsNullOrWhiteSpace(background.Stationery))
                return true;

            // automatic selection needs the document text and happens when the PDF is processed
            if (background.Stationery == AutomaticByRules)
                return !string.IsNullOrEmpty(Folder);

            var file = GetFile(background.Stationery);
            if (file == null)
                return false;

            background.File = file;
            background.Repetition = BackgroundRepetition.RepeatLastPage;
            return true;
        }

        /// <summary>
        ///     Applies a paper choice that overrides the profile (from a printer or the print window):
        ///     "" keeps the profile's setting, NoPaper switches the paper off, everything else selects it.
        /// </summary>
        public static void ApplyChoice(ConversionProfile profile, string choice)
        {
            if (string.IsNullOrEmpty(choice))
                return;

            if (choice == NoPaper)
            {
                profile.BackgroundPage.Enabled = false;
                return;
            }

            profile.BackgroundPage.Enabled = true;
            profile.BackgroundPage.Stationery = choice;
        }

        /// <summary>Reads the rules file of the library. Returns empty rules if there is none.</summary>
        public static StationeryRules ReadRules()
        {
            var folder = Folder;
            if (string.IsNullOrEmpty(folder))
                return StationeryRules.Parse("");

            var file = Path.Combine(folder, RulesFileName);
            if (!File.Exists(file))
            {
                var rules = StationeryRules.Parse("");
                rules.Errors.Add("Rules file not found: " + file);
                return rules;
            }

            return StationeryRules.Parse(ReadText(file));
        }

        /// <summary>
        ///     Chooses the paper for a document by the rules of the library. Returns the PDF file of the paper
        ///     or null (no rule matches, or the paper of the matching rule does not exist).
        /// </summary>
        public static string ChoosePaperFile(string title, string text, out string description)
        {
            var rules = ReadRules();
            var rule = rules.FindMatch(title, text);
            var problems = rules.Errors.Count > 0 ? " Problems in " + RulesFileName + ": " + string.Join("; ", rules.Errors) : "";

            if (rule == null)
            {
                description = "No rule matches, no paper." + problems;
                return null;
            }

            var file = GetFile(rule.Paper);
            if (file == null || !File.Exists(file))
            {
                description = "Rule in line " + rule.Line + " (" + rule.Source + ") selects the paper \"" + rule.Paper +
                              "\", but " + (file ?? "this name") + " does not exist." + problems;
                return null;
            }

            description = "Rule in line " + rule.Line + " (" + rule.Source + ") selects the paper \"" + rule.Paper + "\"." + problems;
            return file;
        }

        /// <summary>UTF-8 (with or without BOM); files saved as ANSI (e.g. by older editors) are read as Windows-1252.</summary>
        private static string ReadText(string file)
        {
            var bytes = File.ReadAllBytes(file);
            try
            {
                var text = new System.Text.UTF8Encoding(false, true).GetString(bytes);
                return text.TrimStart('\uFEFF');
            }
            catch (System.Text.DecoderFallbackException)
            {
                return System.Text.Encoding.GetEncoding(1252).GetString(bytes);
            }
        }

        private static string ReadMachineFolder()
        {
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using (var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (var key = hklm.OpenSubKey(MachineRegistryKey))
                    {
                        var value = key?.GetValue(MachineRegistryValue) as string;
                        if (!string.IsNullOrWhiteSpace(value))
                            return value.Trim();
                    }
                }
                catch (Exception)
                {
                    // registry view not available
                }
            }

            return "";
        }
    }
}
