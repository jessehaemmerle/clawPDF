using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace clawSoft.clawPDF.Core.Settings
{
    /// <summary>
    ///     Rules for the automatic paper selection, read from the rules file in the paper library.
    ///     One rule per line: "Paper = pattern". The pattern is a regular expression (case-insensitive)
    ///     that is searched in the document title and text. "Titel:"/"Title:" or "Text:" in front of the
    ///     pattern restricts the search to the title or the text. Lines starting with # are comments.
    ///     The first matching rule wins.
    /// </summary>
    public class StationeryRules
    {
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

        public enum Scope
        {
            TitleAndText,
            Title,
            Text
        }

        public class Rule
        {
            public int Line { get; set; }
            public string Paper { get; set; }
            public Scope Scope { get; set; }
            public Regex Pattern { get; set; }
            public string Source { get; set; }
        }

        public IList<Rule> Rules { get; } = new List<Rule>();

        /// <summary>Lines that could not be read, e.g. invalid regular expressions</summary>
        public IList<string> Errors { get; } = new List<string>();

        public static StationeryRules Parse(string content)
        {
            var result = new StationeryRules();
            var lines = (content ?? "").Replace("\r\n", "\n").Split('\n');

            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";"))
                    continue;

                var separator = line.IndexOf('=');
                if (separator <= 0)
                {
                    result.Errors.Add("Line " + (i + 1) + ": missing '=' (expected: Paper = pattern)");
                    continue;
                }

                var paper = line.Substring(0, separator).Trim();
                var pattern = line.Substring(separator + 1).Trim();
                var scope = Scope.TitleAndText;

                foreach (var prefix in new[] { "Titel:", "Title:" })
                    if (pattern.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        scope = Scope.Title;
                        pattern = pattern.Substring(prefix.Length).Trim();
                    }

                if (pattern.StartsWith("Text:", StringComparison.OrdinalIgnoreCase))
                {
                    scope = Scope.Text;
                    pattern = pattern.Substring(5).Trim();
                }

                if (paper.Length == 0 || pattern.Length == 0)
                {
                    result.Errors.Add("Line " + (i + 1) + ": paper or pattern missing");
                    continue;
                }

                try
                {
                    result.Rules.Add(new Rule
                    {
                        Line = i + 1,
                        Paper = paper,
                        Scope = scope,
                        Pattern = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline, RegexTimeout),
                        Source = line
                    });
                }
                catch (ArgumentException ex)
                {
                    result.Errors.Add("Line " + (i + 1) + ": invalid pattern: " + ex.Message);
                }
            }

            return result;
        }

        /// <summary>Returns the first rule that matches the title or text of the document, or null.</summary>
        public Rule FindMatch(string title, string text)
        {
            title = title ?? "";
            text = text ?? "";

            foreach (var rule in Rules)
            {
                try
                {
                    var matches = false;
                    if (rule.Scope != Scope.Text)
                        matches = rule.Pattern.IsMatch(title);
                    if (!matches && rule.Scope != Scope.Title)
                        matches = rule.Pattern.IsMatch(text);
                    if (matches)
                        return rule;
                }
                catch (RegexMatchTimeoutException)
                {
                    Errors.Add("Line " + rule.Line + ": timeout while searching");
                }
            }

            return null;
        }
    }
}
