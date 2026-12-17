using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace clawSoft.clawPDF.Utilities
{
    /// <summary>
    ///     The central configuration file (an INI file with clawPDF settings, published machine-wide by group
    ///     policy or Intune). clawPDF reads its profiles and printer settings from it, and the setup helper
    ///     creates the printers it names, so the file is the only place where a printer has to be added.
    ///     This class has the parts both programs need: where the file is and which printers it names.
    /// </summary>
    public static class CentralConfigFile
    {
        /// <summary>Registry value with the path of the file</summary>
        public const string ValueName = "CentralConfigFile";

        /// <summary>Registry value that switches the creation of the printers off when it is 0</summary>
        public const string CreatePrintersValueName = "CentralPrinters";

        /// <summary>More printers than this are not created from one file</summary>
        public const int MaxPrinters = 50;

        private static readonly string[] RegistryKeys = { @"SOFTWARE\Policies\clawSoft\clawPDF", @"SOFTWARE\clawSoft\clawPDF" };

        /// <summary>Path of the central configuration file, or "" if none is configured</summary>
        public static string GetPath()
        {
            var value = ReadMachineValue(ValueName);
            return string.IsNullOrWhiteSpace(value) ? "" : Environment.ExpandEnvironmentVariables(value.Trim());
        }

        /// <summary>false if an administrator switched the automatic creation of the printers off</summary>
        public static bool CreatePrinters()
        {
            var value = ReadMachineValue(CreatePrintersValueName);
            return value == null || value.Trim() != "0";
        }

        /// <summary>The first value found in the policy key or the plain key, in the 64 or 32 bit registry</summary>
        private static string ReadMachineValue(string name)
        {
            foreach (var keyName in RegistryKeys)
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using (var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (var key = hklm.OpenSubKey(keyName))
                    {
                        var value = key?.GetValue(name);
                        if (value != null && !string.IsNullOrWhiteSpace(Convert.ToString(value, CultureInfo.InvariantCulture)))
                            return Convert.ToString(value, CultureInfo.InvariantCulture);
                    }
                }
                catch (Exception)
                {
                    // registry view not available
                }
            }

            return null;
        }

        // clawPDF asks for the path of the file at every start. Nothing here may cost time when this class is
        // first used (no static regular expression: building one takes longer than the whole lookup).
        private const string MappingSectionPrefix = @"ApplicationSettings\PrinterMappings\";

        /// <summary>The number N of a section "ApplicationSettings\PrinterMappings\N", or -1 for another section</summary>
        private static int GetMappingIndex(string section)
        {
            if (!section.StartsWith(MappingSectionPrefix, StringComparison.Ordinal))
                return -1;

            // clawPDF looks for "0", "1", ...: a number written in another way ("01") is not an entry
            var number = section.Substring(MappingSectionPrefix.Length);
            if (number.Length == 0 || number.Length > 6 || (number.Length > 1 && number[0] == '0'))
                return -1;

            foreach (var c in number)
                if (c < '0' || c > '9')
                    return -1;

            return int.Parse(number, CultureInfo.InvariantCulture);
        }

        /// <summary>
        ///     The printers that the settings file assigns profiles to, in the order of the file and without
        ///     duplicates. Like clawPDF itself, only the first "numClasses" entries count. The names are returned
        ///     as written; the caller checks whether they are allowed printer names.
        /// </summary>
        public static IList<string> ReadPrinterNames(byte[] content)
        {
            var text = DetectEncoding(content).GetString(content);

            var names = new SortedDictionary<int, string>();
            int? count = null;
            string section = null;

            foreach (var rawLine in text.Split('\n'))
            {
                // same rules as the INI reader of clawPDF: "[section]" lines, then "key=value" with both trimmed
                var line = rawLine.TrimEnd('\r').TrimStart('\uFEFF');

                if (line.StartsWith("[", StringComparison.Ordinal) && line.IndexOf(']') >= 0)
                {
                    section = line.Substring(1, line.IndexOf(']') - 1);
                }

                var separator = line.IndexOf('=');
                if (section == null || section.Length == 0 || separator < 0)
                    continue;

                var key = line.Substring(0, separator).Trim();
                var value = line.Substring(separator + 1).Trim();

                // clawPDF rejects the whole file if it holds a name it can't store (e.g. a comment
                // line with "="): then no printer is taken from it either
                if (!IsValidEntryName(section + "\\" + key))
                    return new List<string>();

                // names are matched exactly, as clawPDF does
                if (section == @"ApplicationSettings\PrinterMappings" && key == "numClasses")
                {
                    int number;
                    count = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number) ? number : 0;
                    continue;
                }

                var index = GetMappingIndex(section);
                if (index >= 0 && key == "PrinterName")
                    names[index] = Unescape(value);
            }

            // clawPDF reads the entries 0 .. numClasses-1 and none without that number
            if (count == null)
                return new List<string>();

            return names.Where(n => n.Key < count.Value)
                .Select(n => (n.Value ?? "").Trim())
                .Where(n => n.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>The rule of the settings storage for the name of a value: letters, digits, '.', '_' and '\' as separator</summary>
        private static bool IsValidEntryName(string name)
        {
            if (string.IsNullOrEmpty(name) || name[0] == '\\' || name[name.Length - 1] == '\\' || name.Contains(@"\\"))
                return false;

            foreach (var c in name.ToLower())
                if (!char.IsLetterOrDigit(c) && c != '.' && c != '_' && c != '\\')
                    return false;

            return true;
        }

        // values are stored escaped (backslash, line breaks), as clawPDF writes them
        private static string Unescape(string value)
        {
            try
            {
                return Regex.Unescape(value);
            }
            catch (ArgumentException)
            {
                return value;
            }
        }

        /// <summary>UTF-16 and UTF-8 (with or without BOM) are kept, anything that is not valid UTF-8 is ANSI</summary>
        public static Encoding DetectEncoding(byte[] content)
        {
            if (content.Length >= 2 && content[0] == 0xFF && content[1] == 0xFE)
                return Encoding.Unicode;
            if (content.Length >= 2 && content[0] == 0xFE && content[1] == 0xFF)
                return Encoding.BigEndianUnicode;

            try
            {
                new UTF8Encoding(false, true).GetString(content);
                return Encoding.UTF8;
            }
            catch (DecoderFallbackException)
            {
                return Encoding.Default;
            }
        }
    }
}
