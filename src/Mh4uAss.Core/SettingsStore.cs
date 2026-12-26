namespace Mh4uAss.Core;

/// <summary>
/// Reads and writes Athena ASS settings.cfg version 8, including previous search results.
/// </summary>
public sealed class AppSettings
{
    public int Version { get; set; } = 8;
    public int LanguageIndex { get; set; } = -1;
    public int MaxResults { get; set; } = 1000;
    public bool LastSearchGunner { get; set; }
    public int HunterTypeIndex { get; set; }
    public bool Male { get; set; } = true;
    public AppOptions Options { get; set; } = new();
    public int SortIndex { get; set; }
    public int CharmModeIndex { get; set; } = 2;
    public int Hr { get; set; } = 12;
    public int ElderStar { get; set; } = 10;
    public int WeaponSlots { get; set; }
    public int AdvancedWidth { get; set; } = 1031;
    public int AdvancedHeight { get; set; } = 587;
    public int[] BlademasterFilters { get; set; } = new int[7];
    public int[] BlademasterSkills { get; set; } = [-1, -1, -1, -1, -1, -1, -1];
    public int[] GunnerFilters { get; set; } = new int[7];
    public int[] GunnerSkills { get; set; } = [-1, -1, -1, -1, -1, -1, -1];
    public List<int> SearchedSkillIndices { get; set; } = [];
    public List<string> SavedSolutionLines { get; set; } = [];
}

public static class SettingsStore
{
    public const string DefaultFileName = "settings.cfg";

    public static AppSettings Load(string path)
    {
        var settings = new AppSettings();
        if (!File.Exists(path))
            return settings;

        try
        {
            using var reader = new StreamReader(path);
            int version = int.Parse(reader.ReadLine() ?? "0");
            settings.Version = version;
            if (version < 2 || version > 8)
                return settings;

            settings.LanguageIndex = int.Parse(reader.ReadLine() ?? "-1");
            settings.MaxResults = int.Parse(reader.ReadLine() ?? "1000");
            settings.Options.MaxResults = settings.MaxResults;
            settings.LastSearchGunner = bool.Parse(reader.ReadLine() ?? "False");
            settings.HunterTypeIndex = int.Parse(reader.ReadLine() ?? "0");
            settings.Male = bool.Parse(reader.ReadLine() ?? "True");
            settings.Options.AllowBadSkills = bool.Parse(reader.ReadLine() ?? "False");
            settings.Options.AllowArena = bool.Parse(reader.ReadLine() ?? "False");
            settings.Options.AllowEventArmor = bool.Parse(reader.ReadLine() ?? "True");
            settings.Options.AllowJapaneseDlc = bool.Parse(reader.ReadLine() ?? "False");
            settings.Options.AllowLowerTierArmor = bool.Parse(reader.ReadLine() ?? "True");
            if (version >= 4)
            {
                settings.Options.AllowExcavatedArmor = bool.Parse(reader.ReadLine() ?? "True");
                if (version >= 5)
                    settings.Options.AllowExcavatedWeapons = bool.Parse(reader.ReadLine() ?? "True");
                settings.Options.SpendSpareSlots = bool.Parse(reader.ReadLine() ?? "False");
            }
            settings.Options.PrintDecorationNames = bool.Parse(reader.ReadLine() ?? "True");
            settings.Options.SortSkillsAlphabetically = bool.Parse(reader.ReadLine() ?? "True");
            if (version >= 7)
                settings.Options.ShowRequiredSkillPoints = bool.Parse(reader.ReadLine() ?? "False");
            settings.SortIndex = int.Parse(reader.ReadLine() ?? "0");
            settings.CharmModeIndex = int.Parse(reader.ReadLine() ?? "2");
            if (version < 3)
                reader.ReadLine();
            settings.Hr = int.Parse(reader.ReadLine() ?? "12");
            settings.ElderStar = int.Parse(reader.ReadLine() ?? "10");
            settings.WeaponSlots = int.Parse(reader.ReadLine() ?? "0");
            settings.AdvancedWidth = int.Parse(reader.ReadLine() ?? "1031");
            settings.AdvancedHeight = int.Parse(reader.ReadLine() ?? "587");

            int skillCount = version >= 8 ? 7 : 6;
            for (int i = 0; i < skillCount; i++)
            {
                settings.BlademasterFilters[i] = int.Parse(reader.ReadLine() ?? "0");
                settings.BlademasterSkills[i] = int.Parse(reader.ReadLine() ?? "-1");
                settings.GunnerFilters[i] = int.Parse(reader.ReadLine() ?? "0");
                settings.GunnerSkills[i] = int.Parse(reader.ReadLine() ?? "-1");
            }

            string? searched = reader.ReadLine();
            if (searched is null)
                return settings;
            int searchedCount = int.Parse(searched);
            for (int i = 0; i < searchedCount; i++)
            {
                string? skillLine = reader.ReadLine();
                if (skillLine is null)
                    break;
                settings.SearchedSkillIndices.Add(int.Parse(skillLine));
            }

            while (reader.ReadLine() is { } line)
            {
                if (line.Length > 0)
                    settings.SavedSolutionLines.Add(line);
            }
        }
        catch
        {
            return new AppSettings();
        }

        return settings;
    }

    public static void Save(string path, AppSettings settings)
    {
        using var writer = new StreamWriter(path);
        writer.WriteLine("8");
        writer.WriteLine(settings.LanguageIndex);
        writer.WriteLine(settings.MaxResults);
        writer.WriteLine(settings.LastSearchGunner);
        writer.WriteLine(settings.HunterTypeIndex);
        writer.WriteLine(settings.Male);
        writer.WriteLine(settings.Options.AllowBadSkills);
        writer.WriteLine(settings.Options.AllowArena);
        writer.WriteLine(settings.Options.AllowEventArmor);
        writer.WriteLine(settings.Options.AllowJapaneseDlc);
        writer.WriteLine(settings.Options.AllowLowerTierArmor);
        writer.WriteLine(settings.Options.AllowExcavatedArmor);
        writer.WriteLine(settings.Options.AllowExcavatedWeapons);
        writer.WriteLine(settings.Options.SpendSpareSlots);
        writer.WriteLine(settings.Options.PrintDecorationNames);
        writer.WriteLine(settings.Options.SortSkillsAlphabetically);
        writer.WriteLine(settings.Options.ShowRequiredSkillPoints);
        writer.WriteLine(settings.SortIndex);
        writer.WriteLine(settings.CharmModeIndex);
        writer.WriteLine(settings.Hr);
        writer.WriteLine(settings.ElderStar);
        writer.WriteLine(settings.WeaponSlots);
        writer.WriteLine(settings.AdvancedWidth);
        writer.WriteLine(settings.AdvancedHeight);
        for (int i = 0; i < 7; i++)
        {
            writer.WriteLine(settings.BlademasterFilters[i]);
            writer.WriteLine(settings.BlademasterSkills[i]);
            writer.WriteLine(settings.GunnerFilters[i]);
            writer.WriteLine(settings.GunnerSkills[i]);
        }

        writer.WriteLine(settings.SearchedSkillIndices.Count);
        foreach (int skillIndex in settings.SearchedSkillIndices)
            writer.WriteLine(skillIndex);
        foreach (string line in settings.SavedSolutionLines)
            writer.WriteLine(line);
    }
}
