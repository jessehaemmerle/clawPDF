using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace clawSoft.clawPDF.Core.Actions
{
    /// <summary>
    ///     Remembers the e-mail addresses printed on the papers (stationery) between print jobs.
    ///     The automatic recipient detection ignores these addresses. Reading them means parsing every
    ///     paper PDF, usually from a network share, for every e-mail. clawPDF runs once per print job, so
    ///     the addresses are stored in a small file in the user's profile. An entry is valid as long as size
    ///     and modification time of the paper are unchanged.
    /// </summary>
    public class PaperAddressCache
    {
        private const string Header = "clawPDF paper addresses 1";
        private const int MaxEntries = 200;

        private readonly string _cacheFile;
        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private bool _changed;

        public PaperAddressCache(string cacheFile)
        {
            _cacheFile = cacheFile;
            Load();
        }

        /// <summary>The cache file in the local application data of the user</summary>
        public static string DefaultFile =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "clawPDF",
                "PaperAddresses.cache");

        /// <summary>
        ///     The e-mail addresses of a paper. They are read with <paramref name="extract" /> only if the paper is
        ///     new or was changed since they were stored. Exceptions of <paramref name="extract" /> are passed on,
        ///     nothing is stored then.
        /// </summary>
        public IList<string> GetAddresses(string file, long length, DateTime lastWriteTimeUtc,
            Func<string, IEnumerable<string>> extract)
        {
            Entry entry;
            if (_entries.TryGetValue(file, out entry) && entry.Length == length && entry.Ticks == lastWriteTimeUtc.Ticks)
            {
                entry.Used = true;
                return entry.Addresses.ToList();
            }

            var addresses = extract(file)
                .Select(a => (a ?? "").Trim())
                .Where(a => a.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            // only what can be read back unchanged is stored
            if (IsStorable(file) && addresses.All(IsStorable))
            {
                _entries[file] = new Entry { Length = length, Ticks = lastWriteTimeUtc.Ticks, Addresses = addresses, Used = true };
                _changed = true;
            }

            return addresses.ToList();
        }

        /// <summary>Writes the cache file if something was added. Problems are reported by the return value only.</summary>
        public bool Save()
        {
            if (!_changed)
                return true;

            try
            {
                // keep entries of papers that were not needed this time (other profiles), but not without limit
                var keep = _entries.Where(e => e.Value.Used)
                    .Concat(_entries.Where(e => !e.Value.Used))
                    .Take(MaxEntries);

                var lines = new List<string> { Header };
                foreach (var pair in keep)
                    lines.Add(string.Join("\t",
                        pair.Value.Ticks.ToString(CultureInfo.InvariantCulture),
                        pair.Value.Length.ToString(CultureInfo.InvariantCulture),
                        pair.Key,
                        string.Join(";", pair.Value.Addresses)));

                var directory = Path.GetDirectoryName(_cacheFile);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                // written next to the cache and then swapped, so a reader never sees half a file
                var temp = _cacheFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
                File.WriteAllLines(temp, lines);
                try
                {
                    if (File.Exists(_cacheFile))
                        File.Replace(temp, _cacheFile, null);
                    else
                        File.Move(temp, _cacheFile);
                }
                finally
                {
                    if (File.Exists(temp))
                        File.Delete(temp);
                }

                _changed = false;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void Load()
        {
            try
            {
                if (!File.Exists(_cacheFile))
                    return;

                var lines = File.ReadAllLines(_cacheFile);
                if (lines.Length == 0 || lines[0] != Header)
                    return;

                foreach (var line in lines.Skip(1))
                {
                    var parts = line.Split('\t');
                    long ticks, length;
                    if (parts.Length != 4
                        || !long.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks)
                        || !long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out length)
                        || parts[2].Length == 0)
                        continue;

                    _entries[parts[2]] = new Entry
                    {
                        Ticks = ticks,
                        Length = length,
                        Addresses = parts[3].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList()
                    };
                }
            }
            catch (Exception)
            {
                // unreadable cache: the papers are read again
                _entries.Clear();
            }
        }

        // the separators of the cache file can't be part of a path or an address that is stored
        private static bool IsStorable(string text)
        {
            return text.Length > 0 && text.IndexOfAny(new[] { '\t', ';', '\r', '\n' }) < 0;
        }

        private class Entry
        {
            public long Ticks;
            public long Length;
            public IList<string> Addresses;
            public bool Used;
        }
    }
}
