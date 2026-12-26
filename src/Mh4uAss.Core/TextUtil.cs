using System.Text;

namespace Mh4uAss.Core;

public static class TextUtil
{
    public static string SlotString(int slots) => slots switch
    {
        0 => "---",
        1 => "O--",
        2 => "OO-",
        _ => "OOO"
    };

    public static List<string> SplitCsv(string line)
    {
        var result = new List<string>();
        line = line.Trim();
        int last = 0;
        for (int i = 0; i < line.Length; i++)
        {
            if (line[i] == ',')
            {
                result.Add(RemoveQuotes(line[last..i]));
                last = i + 1;
            }
        }
        result.Add(RemoveQuotes(line[last..]));
        return result;
    }

    public static string RemoveQuotes(string value)
    {
        if (value.Length == 0)
            return value;
        value = value.Trim();
        if (value.Length > 0 && value[0] == '"')
            value = value[1..];
        if (value.Length > 0 && value[^1] == '"')
            value = value[..^1];
        return value;
    }

    public static IEnumerable<string> ReadDataLines(string path)
    {
        foreach (string raw in File.ReadLines(path, Encoding.UTF8))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0)
                yield break;
            if (line[0] == '#')
                continue;
            yield return line;
        }
    }

    public static List<string> ReadLanguageLines(string path)
    {
        var lines = new List<string>();
        foreach (string raw in File.ReadLines(path, Encoding.UTF8))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0 || line[0] == '#')
                continue;
            lines.Add(line);
        }
        return lines;
    }

    public static void AddAbilitiesToMap(IEnumerable<AbilityPair> pairs, Dictionary<Ability, int> map, int multiplier = 1)
    {
        foreach (var pair in pairs)
        {
            if (map.ContainsKey(pair.Ability))
                map[pair.Ability] += pair.Amount * multiplier;
            else
                map[pair.Ability] = pair.Amount * multiplier;
        }
    }

    public static string StripAmpersands(string input) => input.Replace("&", "");

    public static string Format(string template, params object[] values)
    {
        string result = template;
        for (int i = 0; i < values.Length; i++)
            result = result.Replace("%" + (i + 1), Convert.ToString(values[i]) ?? "");
        return result;
    }

    public static string FindDataRoot()
    {
        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "Data"),
            Path.Combine(Directory.GetCurrentDirectory(), "Data"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Data")),
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "Data"))
        ];

        foreach (string candidate in candidates)
        {
            if (File.Exists(Path.Combine(candidate, "skills.txt")))
                return candidate;
        }

        throw new DirectoryNotFoundException("Could not find the Data folder with skills.txt.");
    }
}
