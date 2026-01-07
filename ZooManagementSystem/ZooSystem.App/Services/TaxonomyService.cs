using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ZooSystem.App.Services
{
    public class TaxonomyItem
    {
        public string Kingdom { get; set; }
        public string Phylum { get; set; }
        public string Class { get; set; }
        public string Order { get; set; }
        public string Family { get; set; }
        public string Genus { get; set; }
        public string ScientificName { get; set; }
        public string CommonName { get; set; } // New Enriched Field
        public string NativeRange { get; set; } // New
        public string CommonName2 { get; set; } // Halk dili
    }

    public class TaxonomyService
    {
        private List<TaxonomyItem> _taxonomyItems;

        public void LoadData(string filePath)
        {
            _taxonomyItems = new List<TaxonomyItem>();

            if (!File.Exists(filePath))
                return;

            try
            {
                var lines = File.ReadAllLines(filePath);
                if (lines.Length == 0) return;

                // Determine delimiter (Check first line)
                // Detect delimiter
                var headerLine = lines[0];
                char delimiter = headerLine.Contains(';') ? ';' : ',';

                var header = headerLine.Split(delimiter);
                var map = new Dictionary<string, int>();
                for (int i = 0; i < header.Length; i++)
                {
                    map[header[i].Trim('"').Trim()] = i;
                }

                // Helper to get value
                string Get(string[] parts, string colName)
                {
                    if (map.ContainsKey(colName) && map[colName] < parts.Length)
                        return parts[map[colName]].Trim('"').Trim();
                    return "";
                }
                
                string sciNameCol = map.Keys.FirstOrDefault(k => k.Equals("ScientificName", StringComparison.OrdinalIgnoreCase) || k.Equals("Scientific Name", StringComparison.OrdinalIgnoreCase)) ?? "";
                string genusCol = map.Keys.FirstOrDefault(k => k.Equals("Genus", StringComparison.OrdinalIgnoreCase)) ?? "";
                string speciesCol = map.Keys.FirstOrDefault(k => k.Equals("Species", StringComparison.OrdinalIgnoreCase)) ?? "";
                string familyCol = map.Keys.FirstOrDefault(k => k.Equals("Family", StringComparison.OrdinalIgnoreCase)) ?? "";
                string distCol = map.Keys.FirstOrDefault(k => k.Contains("Distribution") || k.Contains("Range")) ?? "";
                string commonCol = map.Keys.FirstOrDefault(k => k.Equals("CommonName", StringComparison.OrdinalIgnoreCase) || k.Equals("Common Name", StringComparison.OrdinalIgnoreCase)) ?? "";
                string common2Col = map.Keys.FirstOrDefault(k => k.Equals("CommonName2", StringComparison.OrdinalIgnoreCase)) ?? "";


                foreach (var line in lines.Skip(1))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var parts = ParseLine(line, delimiter);
                    if (parts.Count < map.Count) continue; // Basic safety
                    
                    // Use helper to access list items
                    string GetList(List<string> p, string colName) {
                         if (map.ContainsKey(colName) && map[colName] < p.Count)
                             return p[map[colName]].Trim('"').Trim();
                         return "";
                    }

                    string genus = genusCol != "" ? GetList(parts, genusCol) : "";
                    string species = speciesCol != "" ? GetList(parts, speciesCol) : "";
                    string sciName = sciNameCol != "" ? GetList(parts, sciNameCol) : "";
                    
                    if (string.IsNullOrEmpty(sciName) && !string.IsNullOrEmpty(genus) && !string.IsNullOrEmpty(species))
                    {
                        sciName = $"{genus} {species}";
                    }

                    if (string.IsNullOrEmpty(sciName)) continue;

                    var item = new TaxonomyItem
                    {
                        Kingdom = GetList(parts, "Kingdom"),
                        Phylum = GetList(parts, "Phylum"),
                        Class = GetList(parts, "Class"),
                        Order = GetList(parts, "Order"),
                        Family = familyCol != "" ? GetList(parts, familyCol) : "",
                        Genus = genus,
                        ScientificName = sciName,
                        NativeRange = distCol != "" ? GetList(parts, distCol) : "",
                        CommonName = commonCol != "" ? GetList(parts, commonCol) : "",
                        CommonName2 = common2Col != "" ? GetList(parts, common2Col) : ""
                    };
                    _taxonomyItems.Add(item);
                }
            }
            catch (Exception) { /* Handle read error */ }
        }

        public List<TaxonomyItem> Search(string query)
        {
            if (_taxonomyItems == null || string.IsNullOrWhiteSpace(query))
                return new List<TaxonomyItem>();

            query = query.ToLower();
            return _taxonomyItems
                .Where(t => (t.ScientificName != null && t.ScientificName.ToLower().Contains(query)) ||
                            (t.CommonName != null && t.CommonName.ToLower().Contains(query)) || // Search Common Name
                            (t.CommonName2 != null && t.CommonName2.ToLower().Contains(query)) || // Search Common Name 2
                            (t.Genus != null && t.Genus.ToLower().StartsWith(query)) ||
                            (t.Family != null && t.Family.ToLower().StartsWith(query))) 
                .Take(20)
                .ToList();
        }
        
        // Robust CSV Parser respecting quotes
        private List<string> ParseLine(string line, char delimiter)
        {
            var result = new List<string>();
            bool inQuotes = false;
            string currentField = "";

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == delimiter && !inQuotes)
                {
                    result.Add(currentField);
                    currentField = "";
                }
                else
                {
                    currentField += c;
                }
            }
            result.Add(currentField);
            return result;
        }
    }
}
