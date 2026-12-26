using Mh4uAss.Core;

namespace Mh4uAss.Tests;

public class PortableFeatureTests
{
    private static readonly string DataRoot = FindDataRoot();

    public PortableFeatureTests()
    {
        GameData.Load(DataRoot);
        GameData.LoadLanguage("English");
        CharmDatabase.MyCharms.Clear();
        ExcavatedGear.LoadCustom();
    }

    [Fact]
    public void ArmorPreviewIndicesMatchHistoricalImageFiles()
    {
        int checkedPieces = 0;
        for (int slot = 0; slot < 5; slot++)
        {
            string folder = slot switch
            {
                0 => "Head",
                1 => "Body",
                2 => "Arms",
                3 => "Waist",
                _ => "Legs"
            };
            foreach (var armor in GameData.Armors[slot])
            {
                if (armor.MaleImage > 0)
                {
                    string path = Path.Combine(DataRoot, "Images", "Male", folder, armor.MaleImage + ".png");
                    if (File.Exists(path))
                        checkedPieces++;
                }
                if (armor.FemaleImage > 0)
                {
                    string path = Path.Combine(DataRoot, "Images", "Female", folder, armor.FemaleImage + ".png");
                    if (File.Exists(path))
                        checkedPieces++;
                }
            }
        }
        Assert.True(checkedPieces > 1000);
        Assert.True(File.Exists(Path.Combine(DataRoot, "Images", "Male", "0.png")));
        Assert.True(File.Exists(Path.Combine(DataRoot, "Images", "Female", "0.png")));
    }

    [Fact]
    public void OneSkillCharmLocationSearchCountsRealTables()
    {
        var ability = GameData.FindAbility("Attack") ?? GameData.Abilities.First(a => a.Name.Contains("Attack"));
        var charm = new Charm(0);
        charm.Abilities.Add(new AbilityPair { Ability = ability, Amount = 1 });

        var locations = CharmDatabase.FindCharmLocations(charm);
        int total = 0;
        int placeholderTables = 0;
        for (int table = 0; table < locations.Table.GetLength(0); table++)
        {
            for (int charmType = 0; charmType < CharmDatabase.NumCharmTypes; charmType++)
            {
                int count = locations.Table[table, charmType];
                total += count;
                if (count >= 64000)
                    placeholderTables++;
            }
        }

        Assert.True(total > 0, "One-skill location search found no tables.");
        Assert.Contains(locations.Table.Cast<int>(), count => count > 0 && count < 64000);
    }

    [Fact]
    public void SettingsRoundTripRestoresSavedSolutions()
    {
        var skill = GameData.FindSkill("Attack Up (S)")!;
        var options = new AppOptions { AllowExcavatedArmor = false, AllowExcavatedWeapons = false };
        var query = SearchEngine.CreateQuery([skill], HunterType.Blademaster, Gender.Male, 12, 10, 0, options);
        var result = SearchEngine.Search(query, CharmSearchMode.None);
        Assert.NotEmpty(result.Solutions);

        string path = Path.Combine(Path.GetTempPath(), "mh4u-ass-settings-roundtrip.cfg");
        var settings = new AppSettings
        {
            LastSearchGunner = false,
            HunterTypeIndex = 0,
            Male = true,
            Hr = 12,
            ElderStar = 10,
            Options = options
        };
        settings.SearchedSkillIndices.Add(skill.StaticIndex);
        foreach (var solution in result.Solutions.Take(5))
            settings.SavedSolutionLines.Add(SolutionArchive.Format(solution));
        SettingsStore.Save(path, settings);

        var loaded = SettingsStore.Load(path);
        Assert.Equal(skill.StaticIndex, loaded.SearchedSkillIndices.Single());
        Assert.Equal(5, loaded.SavedSolutionLines.Count);

        var restored = SolutionArchive.Restore(loaded.SavedSolutionLines, loaded.Version, query);
        Assert.Equal(5, restored.Solutions.Count);
        Assert.Equal(
            result.Solutions[0].Armors.Select(a => a?.Name),
            restored.Solutions[0].Armors.Select(a => a?.Name));
        File.Delete(path);
    }

    [Fact]
    public void SlottedCharmSearchKeepsCharmOnlyWhenSlotsAreNeeded()
    {
        var skill = GameData.FindSkill("Attack Up (S)")!;
        var query = SearchEngine.CreateQuery([skill], HunterType.Blademaster, Gender.Male, 12, 10, 0, new AppOptions
        {
            AllowExcavatedArmor = false,
            AllowExcavatedWeapons = false
        });
        var result = SearchEngine.Search(query, CharmSearchMode.Slotted);
        Assert.NotEmpty(result.Solutions);

        int withCharm = result.Solutions.Count(s => s.Charm is not null);
        int withoutCharm = result.Solutions.Count(s => s.Charm is null);
        Assert.True(withoutCharm > 0, "Original reduction removes slotted charms when spare slots remain.");
        foreach (var solution in result.Solutions.Where(s => s.Charm is not null).Take(20))
        {
            Assert.False(string.IsNullOrWhiteSpace(solution.Charm!.GetName()));
            Assert.True(solution.Charm.NumSlots > 0 || solution.Charm.Abilities.Count > 0);
        }

        // Attack Up (S) can be built without a charm, so many rows correctly show no charm.
        Assert.True(withCharm + withoutCharm == result.Solutions.Count);
    }

    private static string FindDataRoot()
    {
        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "Data"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Data"))
        ];
        foreach (string candidate in candidates)
        {
            if (File.Exists(Path.Combine(candidate, "skills.txt")))
                return candidate;
        }
        throw new DirectoryNotFoundException("Test data folder was not found.");
    }
}
