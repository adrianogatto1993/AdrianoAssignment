using ExcelDataReader;
using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace UwvMapApp
{
    public static class DataLoaders
    {
        // Column names
        private const string ColumnPostcode4 = "PostcodeNummers";
        private const string ColumnMunicipality = "Gemeente";
        private const string ColumnLatitude = "Latitude";
        private const string ColumnLongitude = "Longitude";

        public static PostcodeIndex LoadPostcodeTableFromXlsx(string excelFilePath)
        {
            PostcodeIndex index = new PostcodeIndex();

            using (FileStream fileStream = File.Open(excelFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (IExcelDataReader excelReader = ExcelReaderFactory.CreateReader(fileStream))
            {
                bool headerRead = false;

                int colPostcode4 = -1;
                int colMunicipality = -1;
                int colLat = -1;
                int colLon = -1;

                while (excelReader.Read())
                {
                    // 1) Read header row (first row)
                    if (!headerRead)
                    {
                        for (int i = 0; i < excelReader.FieldCount; i++)
                        {
                            string name = (excelReader.GetValue(i)?.ToString() ?? "").Trim();

                            if (name.Equals(ColumnPostcode4, StringComparison.OrdinalIgnoreCase)) colPostcode4 = i;
                            if (name.Equals(ColumnMunicipality, StringComparison.OrdinalIgnoreCase)) colMunicipality = i;
                            if (name.Equals(ColumnLatitude, StringComparison.OrdinalIgnoreCase)) colLat = i;
                            if (name.Equals(ColumnLongitude, StringComparison.OrdinalIgnoreCase)) colLon = i;
                        }

                        if (colPostcode4 < 0 || colLat < 0 || colLon < 0)
                            throw new Exception("postcodetabel.xlsx is missing required columns.");

                        headerRead = true;
                        continue;
                    }

                    // 2) Read data rows
                    string postcode4 = (excelReader.GetValue(colPostcode4)?.ToString() ?? "").Trim();
                    if (!IsValidPostcode4(postcode4)) continue;

                    if (!TryParseDouble(excelReader.GetValue(colLat), out double lat)) continue;
                    if (!TryParseDouble(excelReader.GetValue(colLon), out double lon)) continue;

                    GeoPoint loc = new GeoPoint(lat, lon);

                    // Store the FIRST location 
                    if (!index.PostcodeLocation.ContainsKey(postcode4))
                    {
                        index.PostcodeLocation[postcode4] = loc;
                        index.BackgroundPoints.Add(loc);
                    }

                    // store a municipality
                    if (colMunicipality >= 0)
                    {
                        string municipality = (excelReader.GetValue(colMunicipality)?.ToString() ?? "").Trim();
                        if (!string.IsNullOrWhiteSpace(municipality) && !index.MunicipalityToLocation.ContainsKey(municipality))
                            index.MunicipalityToLocation[municipality] = loc;
                    }
                }
            }

            return index;
        }

        public static List<UwvRecord> LoadUwvFromCsvOrZip(string inputFilePath)
        {
            if (inputFilePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                return LoadUwvFromZip(inputFilePath);

            return LoadUwvFromCsv(inputFilePath);
        }

        private static List<UwvRecord> LoadUwvFromZip(string zipPath)
        {
            using (ZipArchive archive = ZipFile.OpenRead(zipPath))
            {
                ZipArchiveEntry? csvEntry = archive.Entries.FirstOrDefault(e =>
                    e.FullName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase));

                if (csvEntry == null)
                    throw new Exception("ZIP does not contain a CSV file.");

                using (Stream csvStream = csvEntry.Open())
                using (StreamReader reader = new StreamReader(csvStream))
                {
                    return ReadUwvCsv(reader.ReadToEnd());
                }
            }
        }

        private static List<UwvRecord> LoadUwvFromCsv(string csvPath)
        {
            string text = File.ReadAllText(csvPath);
            return ReadUwvCsv(text);
        }

        // CSV reader
        private static List<UwvRecord> ReadUwvCsv(string csvText)
        {
            if (string.IsNullOrWhiteSpace(csvText))
                return new List<UwvRecord>();

            List<UwvRecord> semicolon = ParseUwv(csvText, ';');
            List<UwvRecord> comma = ParseUwv(csvText, ',');

            return (semicolon.Count >= comma.Count) ? semicolon : comma;
        }

        private static List<UwvRecord> ParseUwv(string csvText, char delimiter)
        {
            List<UwvRecord> records = new List<UwvRecord>();

            string[] lines = csvText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;

                string[] parts = SplitCsvLine(line, delimiter);

                if (parts.Length < 10) continue;

                UwvRecord r = new UwvRecord();
                r.ProfessionName = Get(parts, 2);
                r.Postcode4 = Get(parts, 5);
                r.Municipality = Get(parts, 7);
                r.RecordType = Get(parts, 8);
                r.Count = ParseInt(Get(parts, 9));

                if (!string.IsNullOrWhiteSpace(r.ProfessionName) && r.Count > 0)
                    records.Add(r);
            }

            return records;
        }

        // CSV splitting
        private static string[] SplitCsvLine(string line, char delimiter)
        {
            List<string> parts = new List<string>();
            StringBuilder current = new StringBuilder();

            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++; 
                        continue;
                    }

                    inQuotes = !inQuotes;
                    continue;
                }

                if (c == delimiter && !inQuotes)
                {
                    parts.Add(current.ToString().Trim());
                    current.Clear();
                    continue;
                }

                current.Append(c);
            }

            parts.Add(current.ToString().Trim());

            return parts.ToArray();
        }

        public static bool TryResolveLocation(UwvRecord record, PostcodeIndex index, out GeoPoint location)
        {
            location = new GeoPoint(0, 0);

            if (IsValidPostcode4(record.Postcode4) &&
                index.PostcodeLocation.TryGetValue(record.Postcode4.Trim(), out location))
                return true;

            if (!string.IsNullOrWhiteSpace(record.Municipality) &&
                index.MunicipalityToLocation.TryGetValue(record.Municipality.Trim(), out location))
                return true;

            return false;
        }

        // -------------------- Helpers --------------------

        private static string Get(string[] parts, int index)
        {
            if (index < 0 || index >= parts.Length) return "";
            return (parts[index] ?? "").Trim();
        }

        private static int ParseInt(string text)
        {
            int value;
            int.TryParse((text ?? "").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out value);
            return value;
        }

        private static bool TryParseDouble(object? value, out double result)
        {
            result = 0;
            if (value == null) return false;

            if (value is double d)
            {
                result = d;
                return true;
            }

            string text = value.ToString()?.Trim() ?? "";
            if (text.Length == 0) return false;

            if (double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out result)) return true;
            if (double.TryParse(text, NumberStyles.Any, CultureInfo.GetCultureInfo("nl-NL"), out result)) return true;

            return false;
        }

        private static bool IsValidPostcode4(string text)
        {
            if (text == null) return false;
            text = text.Trim();
            if (text.Length != 4) return false;

            for (int i = 0; i < 4; i++)
                if (!char.IsDigit(text[i])) return false;

            return true;
        }
    }
}
