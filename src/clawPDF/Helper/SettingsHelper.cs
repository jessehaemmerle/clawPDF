using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using clawSoft.clawPDF.Core.Settings;
using clawSoft.clawPDF.Core.Settings.Enums;
using clawSoft.clawPDF.Shared.Helper;
using clawSoft.clawPDF.Shared.Helper.Logging;
using Microsoft.Win32;
using NLog;
using pdfforge.DataStorage;
using pdfforge.DataStorage.Storage;

namespace clawSoft.clawPDF.Helper
{
    /// <summary>
    ///     SettingsHelper provides static methods and properties to handle the settings.
    /// </summary>
    internal class SettingsHelper
    {
        private static clawPDFSettings _settings;

        /// <summary>
        ///     Gets the current application-wide settings instance. The settings will be loaded if required.
        ///     If the settings have not been written before, a default set of settings with one default conversion profile will be
        ///     created.
        /// </summary>
        public static clawPDFSettings Settings
        {
            get
            {
                if (_settings == null) Init();

                // the paper library is used by the conversion and by the profile settings UI
                StationeryLibrary.UserFolder = _settings.ApplicationSettings.StationeryFolder;

                return _settings;
            }
        }

        /// <summary>
        ///     Load the settings. If no valid settings exist for this user, default settings will be created.
        /// </summary>
        private static void LoadSettings()
        {
            var settingsMover = new SettingsMover();

            if (settingsMover.MoveRequired())
                settingsMover.MoveSettings();

            _settings = CreateEmptySettings();

            if (UserSettingsExist()) _settings.LoadData(_settings.GetStorage(), "", UpgradeSettings);

            if (!CheckValidSettings(_settings))
            {
                if (DefaultUserSettingsExist())
                    _settings.LoadData(new RegistryStorage(RegistryHive.Users, @".DEFAULT\" + SETTINGS_REG_PATH), "",
                        UpgradeSettings);
                else
                    _settings = CreateDefaultSettings();
            }

            CheckAndAddMissingDefaultProfile(_settings);

            if(string.IsNullOrEmpty(_settings.ApplicationProperties.ApplicationVersion.ToString()) || _settings.ApplicationProperties.ApplicationVersion < 90)
            {
                _settings = CreateDefaultSettings();
                _settings.ApplicationProperties.ApplicationVersion = 90;
            }

            // centrally managed profiles and printer mappings (group policy / Intune)
            CentralConfiguration.Apply(_settings);
            CheckAndAddMissingDefaultProfile(_settings);

            CheckPrinterMappings();

            CheckTitleReplacement();

            if (_settings.ApplicationSettings.Language == "")
            {
                var language = TranslationHelper.Instance.LanguageLoader.FindBestLanguage(CultureInfo.CurrentCulture);

                if (language != null)
                    _settings.ApplicationSettings.Language = Path.GetFileNameWithoutExtension(language.FileName);
            }

            var applicationLanguage = Settings.ApplicationSettings.Language;

            TranslationHelper.Instance.InitTranslator(applicationLanguage);
            LoggingHelper.ChangeLogLevel(_settings.ApplicationSettings.LoggingLevel);
            TranslationHelper.Instance.TranslateProfileList(Settings.ConversionProfiles);

            if (_logger.IsTraceEnabled)
            {
                _logger.Trace("Profiles:");
                foreach (var conversionProfile in _settings.ConversionProfiles) _logger.Trace(conversionProfile.Name);
            }
        }

        private static void CheckTitleReplacement()
        {
            //Remove empty search strings
            ((List<TitleReplacement>)_settings.ApplicationSettings.TitleReplacement).RemoveAll(x =>
               string.IsNullOrEmpty(x.Search));
            //Sort reverse alphabetical
            ((List<TitleReplacement>)_settings.ApplicationSettings.TitleReplacement).Sort((a, b) =>
               string.Compare(b.Search, a.Search, StringComparison.InvariantCultureIgnoreCase));
        }

        private static void CheckPrinterMappings()
        {
            var printerHelper = new PrinterHelper();
            var printers = printerHelper.GetclawPDFPrinters();

            // if there are no printers, something is broken and we need to fix that first
            if (!printers.Any())
                return;

            var mappings = Settings.ApplicationSettings.PrinterMappings;
            var mapped = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var mapping in mappings.ToArray())
            {
                // printer names are not case-sensitive in Windows
                var installed = FindPrinter(printers, mapping.PrinterName);

                if (installed == null)
                {
                    // Remove uninstalled printers from mapping. Central mappings come back with the central
                    // configuration once the printer is installed, a user's mapping is lost: tell why in the log.
                    var text = "The printer '" + mapping.PrinterName +
                               "' is not installed on this computer, its printer settings are removed. " +
                               "Add the printer under Settings > Printers or with SetupHelper.exe /Printer=Add.";
                    if (mapping.IsCentral)
                        _logger.Info(text);
                    else
                        _logger.Warn(text);
                    mappings.Remove(mapping);
                    continue;
                }

                if (!mapped.Add(installed))
                {
                    // a second mapping for the same printer: the first one wins
                    mappings.Remove(mapping);
                    continue;
                }

                mapping.PrinterName = installed;
            }

            //Assign DefaultProfile for all installed printers without mapped profile.
            foreach (var printer in printers)
                if (!mapped.Contains(printer))
                    mappings.Add(new PrinterMapping(printer, ProfileGuids.DEFAULT_PROFILE_GUID));

            //Check primary printer
            var primaryPrinter = FindPrinter(printers, Settings.ApplicationSettings.PrimaryPrinter);
            Settings.ApplicationSettings.PrimaryPrinter =
                primaryPrinter ?? printerHelper.GetApplicableclawPDFPrinter("clawPDF", "clawPDF") ?? "";
        }

        private static string FindPrinter(IEnumerable<string> printers, string name)
        {
            var trimmed = (name ?? "").Trim();
            return printers.FirstOrDefault(p => string.Equals(p, trimmed, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        ///     The printers of the given settings that are not installed on this computer (as clawPDF printers)
        /// </summary>
        public static IList<string> GetMissingPrinters(clawPDFSettings settings)
        {
            var printers = new PrinterHelper().GetclawPDFPrinters();
            return settings.ApplicationSettings.PrinterMappings
                .Select(m => (m.PrinterName ?? "").Trim())
                .Where(n => n.Length > 0 && FindPrinter(printers, n) == null)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        ///     Loads settings from an INI file (e.g. one saved under Settings > Debug). The file is read as UTF-8;
        ///     files saved in the Windows codepage (ANSI, e.g. by an older editor) are recognised, so umlauts in
        ///     printer and profile names survive.
        /// </summary>
        public static clawPDFSettings LoadSettingsFromIni(string file)
        {
            clawPDFSettings settings;
            TryLoadSettingsFromIni(file, out settings);
            return settings;
        }

        /// <returns>false if the file could not be read; the settings are then empty or incomplete</returns>
        public static bool TryLoadSettingsFromIni(string file, out clawPDFSettings settings)
        {
            settings = CreateEmptySettings();

            // read the file once (it is often on a network share) and parse it from memory
            byte[] content;
            try
            {
                content = File.ReadAllBytes(file);
            }
            catch (Exception)
            {
                return false;
            }

            return settings.LoadData(new IniContentStorage(content, DetectIniEncoding(content, file)), file, UpgradeSettings);
        }

        /// <summary>Reads INI data that is already in memory with the INI reader of the data storage</summary>
        private class IniContentStorage : IStorage
        {
            private readonly byte[] _content;
            private readonly IniStorage _ini;

            public IniContentStorage(byte[] content, Encoding encoding)
            {
                _content = content;
                _ini = new IniStorage(encoding);
            }

            public void SetData(Data data)
            {
                _ini.SetData(data);
            }

            public void ReadData()
            {
                ReadData("");
            }

            public void ReadData(string path)
            {
                // the same reader that IniStorage uses for a file
                _ini.ReadData(new MemoryStream(_content), true);
            }

            public void WriteData()
            {
                throw new NotSupportedException();
            }

            public void WriteData(string path)
            {
                throw new NotSupportedException();
            }
        }

        /// <summary>UTF-16 and UTF-8 (with or without BOM) are kept, anything that is not valid UTF-8 is ANSI</summary>
        public static Encoding DetectIniEncoding(string file)
        {
            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(file);
            }
            catch (Exception)
            {
                return Encoding.UTF8;
            }

            return DetectIniEncoding(bytes, file);
        }

        private static Encoding DetectIniEncoding(byte[] bytes, string file)
        {
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode;
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                return Encoding.BigEndianUnicode;

            try
            {
                new UTF8Encoding(false, true).GetString(bytes);
                return Encoding.UTF8;
            }
            catch (DecoderFallbackException)
            {
                _logger.Info("The file " + file + " is not UTF-8 encoded, it is read with the Windows codepage");
                return Encoding.Default;
            }
        }

        /// <summary>
        ///     Initialize the settings.
        /// </summary>
        public static void Init()
        {
            if (_settings == null)
                LoadSettings();
        }

        /// <summary>
        ///     Reload the settings
        /// </summary>
        public static void ReloadSettings()
        {
            LoadSettings();
        }

        /// <summary>
        ///     Applies a new set of settings to make it globally available
        /// </summary>
        /// <param name="settings">The new setting class</param>
        public static void ApplySettings(clawPDFSettings settings)
        {
            _settings = settings;
            StationeryLibrary.UserFolder = settings.ApplicationSettings.StationeryFolder;
        }

        /// <summary>
        ///     Check if the settings provided are valid, i.e. contain at least one profile.
        /// </summary>
        /// <param name="settings">The settings to inspect</param>
        /// <returns>true, if they appear valid.</returns>
        public static bool CheckValidSettings(clawPDFSettings settings)
        {
            return settings.ConversionProfiles.Count > 0;
        }

        /// <summary>
        ///     Saves the settings. An Exception will be thrown if the settings have not been previously loaded
        /// </summary>
        public static void SaveSettings()
        {
            if (_settings == null)
                throw new NullReferenceException("The settings have not been loaded before");

            CheckGuids();

            // clawPDF saves at the end of every print job. Saving deletes the whole settings key, writes
            // it again and flushes the registry to disk: skip that if nothing changed.
            if (StoredSettingsAreCurrent())
            {
                _logger.Debug("Settings are unchanged and need not be saved");
                return;
            }

            _logger.Debug("Saving settings");
            _settings.SaveData("");

            if (_logger.IsTraceEnabled)
            {
                _logger.Trace("Profiles:");
                foreach (var conversionProfile in _settings.ConversionProfiles) _logger.Trace(conversionProfile.Name);
            }
        }

        /// <summary>
        ///     true if the registry holds exactly the values that saving would write. In any doubt
        ///     (other storage, key missing, any difference or error) the answer is false and the settings are saved.
        /// </summary>
        private static bool StoredSettingsAreCurrent()
        {
            try
            {
                var storage = _settings.GetStorage() as RegistryStorage;
                if (storage == null || storage.RegistryHive != RegistryHive.CurrentUser ||
                    !string.Equals(storage.BaseKey, SETTINGS_REG_PATH, StringComparison.OrdinalIgnoreCase))
                    return false;

                if (!UserSettingsExist())
                    return false;

                var current = Data.CreateDataStorage();
                _settings.StoreValues(current, "");

                var stored = Data.CreateDataStorage();
                var reader = new RegistryStorage(RegistryHive.CurrentUser, SETTINGS_REG_PATH);
                reader.SetData(stored);
                reader.ReadData("");

                return HaveSameValues(current, stored);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Could not compare the stored settings");
                return false;
            }
        }

        private static bool HaveSameValues(Data first, Data second)
        {
            var firstValues = Flatten(first);
            var secondValues = Flatten(second);

            if (firstValues.Count != secondValues.Count)
                return false;

            foreach (var pair in firstValues)
            {
                string other;
                if (!secondValues.TryGetValue(pair.Key, out other) || !string.Equals(pair.Value, other, StringComparison.Ordinal))
                    return false;
            }

            return true;
        }

        private static Dictionary<string, string> Flatten(Data data)
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (var section in data.GetSections())
            foreach (var pair in data.GetValues(section))
                values[section + pair.Key] = pair.Value ?? "";

            return values;
        }

        /// <summary>
        ///     Sets new random GUID for profiles if the GUID is empty or exists twice
        /// </summary>
        private static void CheckGuids()
        {
            var guidList = new List<string>();
            foreach (var profile in _settings.ConversionProfiles)
            {
                if (string.IsNullOrWhiteSpace(profile.Guid)
                    || guidList.Contains(profile.Guid))
                    profile.Guid = Guid.NewGuid().ToString();
                guidList.Add(profile.Guid);
            }
        }

        /// <summary>
        ///     Functions checks, if a default profile exists and adds one.
        /// </summary>
        private static void CheckAndAddMissingDefaultProfile(clawPDFSettings settings)
        {
            var defaultProfile = settings.GetProfileByGuid(ProfileGuids.DEFAULT_PROFILE_GUID);
            if (defaultProfile == null)
            {
                defaultProfile = new ConversionProfile();
                defaultProfile.Name = "<Default Profile>";
                defaultProfile.Guid = ProfileGuids.DEFAULT_PROFILE_GUID;
                settings.ConversionProfiles.Add(defaultProfile);
            }

            SetDefaultProperties(defaultProfile, false);
        }

        /// <summary>
        ///     Creates a settings object with default settings and profiles
        /// </summary>
        /// <returns>The initialized settings object</returns>
        private static clawPDFSettings CreateDefaultSettings()
        {
            var settings = CreateEmptySettings();

            settings.ApplicationSettings.PrimaryPrinter = FindPrimaryPrinter();

            CheckAndAddMissingDefaultProfile(settings);

            #region add default profiles

            //HighComressionProfile
            var highCompressionProfile = new ConversionProfile();
            highCompressionProfile.Name = "High Compression (small files)";
            highCompressionProfile.Guid = ProfileGuids.HIGH_COMPRESSION_PROFILE_GUID;

            highCompressionProfile.OutputFormat = OutputFormat.Pdf;
            highCompressionProfile.PdfSettings.CompressColorAndGray.Enabled = true;
            highCompressionProfile.PdfSettings.CompressColorAndGray.Compression = CompressionColorAndGray.JpegMaximum;

            highCompressionProfile.PdfSettings.CompressMonochrome.Enabled = true;
            highCompressionProfile.PdfSettings.CompressMonochrome.Compression = CompressionMonochrome.RunLengthEncoding;

            highCompressionProfile.JpegSettings.Dpi = 100;
            highCompressionProfile.JpegSettings.Color = JpegColor.Color24Bit;
            highCompressionProfile.JpegSettings.Quality = 50;

            highCompressionProfile.PngSettings.Dpi = 100;
            highCompressionProfile.PngSettings.Color = PngColor.Color24Bit;

            highCompressionProfile.TiffSettings.Dpi = 100;
            highCompressionProfile.TiffSettings.Color = TiffColor.Color24Bit;

            SetDefaultProperties(highCompressionProfile, true);
            settings.ConversionProfiles.Add(highCompressionProfile);

            //HighQualityProfile
            var highQualityProfile = new ConversionProfile();
            highQualityProfile.Name = "High Quality (large files)";
            highQualityProfile.Guid = ProfileGuids.HIGH_QUALITY_PROFILE_GUID;

            highQualityProfile.OutputFormat = OutputFormat.Pdf;
            highQualityProfile.PdfSettings.CompressColorAndGray.Enabled = true;
            highQualityProfile.PdfSettings.CompressColorAndGray.Compression = CompressionColorAndGray.Zip;
            highQualityProfile.PdfSettings.CompressMonochrome.Enabled = true;
            highQualityProfile.PdfSettings.CompressMonochrome.Compression = CompressionMonochrome.Zip;

            highQualityProfile.JpegSettings.Dpi = 300;
            highQualityProfile.JpegSettings.Quality = 100;
            highQualityProfile.JpegSettings.Color = JpegColor.Color24Bit;

            highQualityProfile.PngSettings.Dpi = 300;
            highQualityProfile.PngSettings.Color = PngColor.Color32BitTransp;

            highQualityProfile.TiffSettings.Dpi = 300;
            highQualityProfile.TiffSettings.Color = TiffColor.Color24Bit;

            SetDefaultProperties(highQualityProfile, true);
            settings.ConversionProfiles.Add(highQualityProfile);

            //JpegProfile
            var jpegProfile = new ConversionProfile();
            jpegProfile.Name = "JPEG (graphic file)";
            jpegProfile.Guid = ProfileGuids.JPEG_PROFILE_GUID;

            jpegProfile.OutputFormat = OutputFormat.Jpeg;
            jpegProfile.JpegSettings.Dpi = 150;
            jpegProfile.JpegSettings.Color = JpegColor.Color24Bit;
            jpegProfile.JpegSettings.Quality = 75;

            SetDefaultProperties(jpegProfile, true);
            settings.ConversionProfiles.Add(jpegProfile);

            //PdfAProfile
            var pdfaProfile = new ConversionProfile();
            pdfaProfile.Name = "PDF/A (long term preservation)";
            pdfaProfile.Guid = ProfileGuids.PDFA_PROFILE_GUID;

            pdfaProfile.OutputFormat = OutputFormat.PdfA2B;
            pdfaProfile.PdfSettings.CompressColorAndGray.Enabled = true;
            pdfaProfile.PdfSettings.CompressColorAndGray.Compression = CompressionColorAndGray.Automatic;
            pdfaProfile.PdfSettings.CompressMonochrome.Enabled = true;
            pdfaProfile.PdfSettings.CompressMonochrome.Compression = CompressionMonochrome.CcittFaxEncoding;

            SetDefaultProperties(pdfaProfile, true);
            settings.ConversionProfiles.Add(pdfaProfile);

            //PdfImage24Profile
            var pdfImage24Profile = new ConversionProfile();
            pdfImage24Profile.Name = "PDF/Image (print as image)";
            pdfImage24Profile.Guid = ProfileGuids.PDFImage24_PROFILE_GUID;

            pdfImage24Profile.OutputFormat = OutputFormat.PdfImage24;
            pdfImage24Profile.PdfSettings.CompressColorAndGray.Enabled = true;
            pdfImage24Profile.PdfSettings.CompressColorAndGray.Compression = CompressionColorAndGray.Automatic;
            pdfImage24Profile.PdfSettings.CompressMonochrome.Enabled = true;
            pdfImage24Profile.PdfSettings.CompressMonochrome.Compression = CompressionMonochrome.CcittFaxEncoding;

            SetDefaultProperties(pdfImage24Profile, true);
            settings.ConversionProfiles.Add(pdfImage24Profile);

            //PdfOCR24Profile
            var pdfOCR24Profile = new ConversionProfile();
            pdfOCR24Profile.Name = "PDF/OCR (overlay with text)";
            pdfOCR24Profile.Guid = ProfileGuids.PDFOCR24_PROFILE_GUID;

            pdfOCR24Profile.OutputFormat = OutputFormat.PdfOCR24;
            pdfOCR24Profile.OCRSettings.OCRLanguage = "eng+deu";
            pdfOCR24Profile.PdfSettings.CompressColorAndGray.Enabled = true;
            pdfOCR24Profile.PdfSettings.CompressColorAndGray.Compression = CompressionColorAndGray.Automatic;
            pdfOCR24Profile.PdfSettings.CompressMonochrome.Enabled = true;
            pdfOCR24Profile.PdfSettings.CompressMonochrome.Compression = CompressionMonochrome.CcittFaxEncoding;

            SetDefaultProperties(pdfOCR24Profile, true);
            settings.ConversionProfiles.Add(pdfOCR24Profile);

            //OCRTextProfile
            var ocrTextProfile = new ConversionProfile();
            ocrTextProfile.Name = "OCR/TXT (print as text)";
            ocrTextProfile.Guid = ProfileGuids.OCRText_PROFILE_GUID;

            ocrTextProfile.OutputFormat = OutputFormat.OCRTxt;
            ocrTextProfile.OCRSettings.OCRLanguage = "eng+deu";

            SetDefaultProperties(ocrTextProfile, true);
            settings.ConversionProfiles.Add(ocrTextProfile);

            //DocxProfile
            //var docxProfile = new ConversionProfile();
            //docxProfile.Name = "DOCX (Office Open XML)";
            //docxProfile.Guid = ProfileGuids.DOCX_PROFILE_GUID;

            //docxProfile.OutputFormat = OutputFormat.DOCX;

            //SetDefaultProperties(docxProfile, true);
            //settings.ConversionProfiles.Add(docxProfile);

            //XPSProfile
            //var xpsProfile = new ConversionProfile();
            //xpsProfile.Name = "XPS (Open XML Paper)";
            //xpsProfile.Guid = ProfileGuids.XPS_PROFILE_GUID;

            //xpsProfile.OutputFormat = OutputFormat.XPS;

            //SetDefaultProperties(xpsProfile, true);
            //settings.ConversionProfiles.Add(xpsProfile);

            //svgProfile
            var svgProfile = new ConversionProfile();
            svgProfile.Name = "SVG (Scalable Vector Graphics)";
            svgProfile.Guid = ProfileGuids.SVG_PROFILE_GUID;

            svgProfile.OutputFormat = OutputFormat.SVG;

            SetDefaultProperties(svgProfile, true);
            settings.ConversionProfiles.Add(svgProfile);

            //PngProfile
            var pngProfile = new ConversionProfile();
            pngProfile.Name = "PNG (graphic file)";
            pngProfile.Guid = ProfileGuids.PNG_PROFILE_GUID;

            pngProfile.OutputFormat = OutputFormat.Png;
            pngProfile.PngSettings.Dpi = 150;
            pngProfile.PngSettings.Color = PngColor.Color24Bit;

            SetDefaultProperties(pngProfile, true);
            settings.ConversionProfiles.Add(pngProfile);

            //PrintProfile
            var printProfile = new ConversionProfile();
            printProfile.Name = "Print after saving";
            printProfile.Guid = ProfileGuids.PRINT_PROFILE_GUID;

            printProfile.Printing.Enabled = true;
            printProfile.Printing.SelectPrinter = SelectPrinter.ShowDialog;

            SetDefaultProperties(printProfile, true);
            settings.ConversionProfiles.Add(printProfile);

            //TiffProfile
            var tiffProfile = new ConversionProfile();
            tiffProfile.Name = "TIFF (multipage graphic file)";
            tiffProfile.Guid = ProfileGuids.TIFF_PROFILE_GUID;

            tiffProfile.OutputFormat = OutputFormat.Tif;
            tiffProfile.TiffSettings.Dpi = 150;
            tiffProfile.TiffSettings.Color = TiffColor.Color24Bit;

            SetDefaultProperties(tiffProfile, true);
            settings.ConversionProfiles.Add(tiffProfile);

            #endregion add default profiles

            var startReplacements = new[]
            {
                "Microsoft Word - ",
                "Microsoft PowerPoint - ",
                "Microsoft Excel - "
            };

            var endReplacements = new[]
            {
                ".oxps",
                ".xml",
                ".xltx",
                ".xltm",
                ".xlt",
                ".xlsx",
                ".xlsm",
                ".xlsb",
                ".xls",
                ".xlam",
                ".xla",
                ".wmf",
                ".txt - Editor",
                ".txt",
                ".tiff",
                ".tif",
                ".thmx",
                ".slk",
                ".rtf",
                ".prn",
                ".pptx",
                ".pptm",
                ".ppt",
                ".ppsx",
                ".ppsm",
                ".pps",
                ".ppam",
                ".ppa",
                ".potx",
                ".potm",
                ".pot",
                ".png",
                ".pdf",
                ".odt",
                ".ods",
                ".odp",
                ".mhtml",
                ".mht",
                ".jpg",
                ".jpeg",
                ".html",
                ".htm",
                ".emf",
                ".dotx",
                ".dotm",
                ".dot",
                ".docx",
                ".docm",
                ".doc",
                ".dif",
                ".csv",
                ".bmp",
                " - Editor"
            };

            var titleReplacement = new List<TitleReplacement>();

            foreach (var replacement in startReplacements)
                titleReplacement.Add(new TitleReplacement(ReplacementType.Start, replacement, ""));

            foreach (var replacement in endReplacements)
                titleReplacement.Add(new TitleReplacement(ReplacementType.End, replacement, ""));

            settings.ApplicationSettings.TitleReplacement = titleReplacement;

            var language = FindDefaultLanguage();
            if (language != null)
                settings.ApplicationSettings.Language = language;

            settings.SortConversionProfiles();

            if (string.IsNullOrWhiteSpace(settings.ApplicationSettings.LastUsedProfileGuid))
                settings.ApplicationSettings.LastUsedProfileGuid = ProfileGuids.DEFAULT_PROFILE_GUID;

            settings.ApplicationProperties.SettingsVersion = SETTINGS_VERSION;

            return settings;
        }

        private static void SetDefaultProperties(ConversionProfile profile, bool isDeletable)
        {
            profile.Properties.Renamable = false;
            profile.Properties.Deletable = isDeletable;
            profile.Properties.Editable = true;
        }

        /// <summary>
        ///     Finds the default language that was defined during the setup.
        /// </summary>
        /// <returns>The name of the language. If it was not set or the language does not exist, null is returned.</returns>
        private static string FindDefaultLanguage()
        {
            string language = null;

            //look for language in intended registry location
            const string key = @"HKEY_CURRENT_USER\" + SETTINGS_REG_PATH + @"\ApplicationSettings";
            var o = Registry.GetValue(key, "Language", null);
            if (o != null)
            {
                language = o.ToString();
            }
            else
            //Get inno setup language
            {
                var regKeys = new List<string>
                {
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Uninstall\" + APP_GUID,
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + APP_GUID
                };

                foreach (var regKey in regKeys)
                    if (language == null)
                    {
                        o = Registry.GetValue(regKey, "Inno Setup: SetupLanguage", null);
                        if (o != null)
                            language = o.ToString();
                    }
            }

            //check for existing translation file
            if (language != null)
                if (TranslationHelper.Instance.HasTranslation(language))
                    return language;

            return null;
        }

        public static ConversionProfile GetDefaultProfile()
        {
            return _settings.GetProfileByGuid(ProfileGuids.DEFAULT_PROFILE_GUID);
        }

        /// <summary>
        ///     Finds the primary printer by checking the printer setting from the setup
        /// </summary>
        /// <returns>
        ///     The name of the printer that was defined in the setup. If it is empty or does not exist, the return value is
        ///     "clawPDF"
        /// </returns>
        private static string FindPrimaryPrinter()
        {
            var regKeys = new List<string>
            {
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Uninstall\" + APP_GUID,
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + APP_GUID
            };

            string printer = null;

            foreach (var regKey in regKeys)
                if (printer == null)
                {
                    var o = Registry.GetValue(regKey, "Printername", null);
                    if (o != null)
                    {
                        printer = o.ToString();
                        if (!string.IsNullOrEmpty(printer))
                            return printer;
                    }
                }

            return "clawPDF";
        }

        /// <summary>
        ///     Create an empty settings class with the proper registry storage attached
        /// </summary>
        /// <returns>An empty settings object</returns>
        public static clawPDFSettings CreateEmptySettings()
        {
            var storage = new RegistryStorage(RegistryHive.CurrentUser, SETTINGS_REG_PATH);
            storage.ClearOnWrite = true;

            var settings = CreateSettings(storage);
            return settings;
        }

        /// <summary>
        ///     Create an empty settings class with the proper registry storage attached
        /// </summary>
        /// <returns>An empty settings object</returns>
        public static clawPDFSettings CreateSettings(IStorage storage)
        {
            return new clawPDFSettings(storage);
        }

        private static bool UserSettingsExist()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(SETTINGS_REG_PATH))
            {
                return k != null;
            }
        }

        private static bool DefaultUserSettingsExist()
        {
            using (var k = Registry.Users.OpenSubKey(@".DEFAULT\" + SETTINGS_REG_PATH))
            {
                return k != null;
            }
        }

        public static void UpgradeSettings(Data settingsData)
        {
            var upgrader = new SettingsUpgrader(settingsData);

            if (upgrader.RequiresUpgrade(SETTINGS_VERSION))
                upgrader.Upgrade(SETTINGS_VERSION);
        }

        public static ConversionProfile GetDefaultProfile(IList<ConversionProfile> conversionProfiles)
        {
            foreach (var profile in conversionProfiles)
                if (profile.IsDefault)
                    return profile;

            return null;
        }

        public static UpdateInterval GetUpdateInterval(string uI)
        {
            return (UpdateInterval)Enum.Parse(typeof(UpdateInterval), uI, true);
        }

        // ReSharper disable InconsistentNaming
        private const string APP_GUID = "{0001B4FD-9EA3-4D90-A79E-FD14BA3AB01D}";

        public const string clawPDF_REG_PATH = @"Software\clawSoft\clawPDF";
        private const string SETTINGS_REG_PATH = clawPDF_REG_PATH + @"\Settings";
        public const string LAST_USED_PROFILE_GUID = "";
        public const int SETTINGS_VERSION = 5;

        private static readonly Logger _logger = LogManager.GetCurrentClassLogger();

        // ReSharper restore InconsistentNaming
    }
}