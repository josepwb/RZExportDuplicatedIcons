using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using System.Collections.Generic;

class Program
{
    static void Main()
    {
        string xitemPath = "xitem.xml";
        string namePath = "name_xitem.xml";
        string outputPath = "duplicated_icons.txt";

        // Regex
        Regex colorTagRegex = new Regex(@"<C\d+>", RegexOptions.Compiled);

        // =========================
        // 1. load and fix name_xitem.xml
        // =========================
        string rawXml = File.ReadAllText(namePath);

        // fix for revo <C> tags: <C0> até <C999...>
        rawXml = Regex.Replace(rawXml, @"<C(\d+)>", "&lt;C$1&gt;");

        XDocument nameDoc = XDocument.Parse(rawXml);

        // Dictionary ID -> Name
        Dictionary<string, string> nameDict = nameDoc.Descendants("STR")
            .Select(x => new
            {
                Key = (string)x.Attribute("key"),
                Value = (string)x.Attribute("string")
            })
            .Where(x => x.Key != null && x.Key.StartsWith("ITEM_NAME_"))
            .ToDictionary(
                x => x.Key.Replace("ITEM_NAME_", ""),
                x => colorTagRegex.Replace(x.Value ?? "", "")
            );

        // =========================
        // 2. Load xitem.xml
        // =========================
        XDocument xitemDoc = XDocument.Load(xitemPath);

        var items = xitemDoc.Descendants("ITEM")
            .Select(x => new
            {
                Id = (string)x.Attribute("id"),
                Icon = (string)x.Attribute("icon"),
                Type = (string)x.Attribute("type")
            })
            .Where(x =>
                !string.IsNullOrEmpty(x.Icon) &&
                !string.Equals(x.Type?.Trim(), "weapon", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(x.Type?.Trim(), "look", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(x.Type?.Trim(), "Look", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(x.Type?.Trim(), "armor", StringComparison.OrdinalIgnoreCase))
            .ToList();

        // =========================
        // 3. Group by duplicated icons
        // =========================
        var grouped = items
            .GroupBy(x => x.Icon)
            .Where(g => g.Count() > 1);

        StringBuilder sb = new StringBuilder();

        foreach (var group in grouped)
        {
            sb.AppendLine($"Icon: {group.Key}");

            foreach (var item in group)
            {
                string name = nameDict.TryGetValue(item.Id, out var n)
                    ? n
                    : "UNKNOWN_NAME";

                sb.AppendLine($"  Item ID: {item.Id} | Name: {name}");
            }

            sb.AppendLine();
        }

        // =========================
        // 4. Export TXT
        // =========================
        File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);

        Console.WriteLine("File generated with success!");
    }
}