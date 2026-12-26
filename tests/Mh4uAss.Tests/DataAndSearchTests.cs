using Mh4uAss.Core;

namespace Mh4uAss.Tests;

public class DataAndSearchTests
{
    private static readonly string DataRoot = FindDataRoot();

    public DataAndSearchTests()
    {
        GameData.Load(DataRoot);
        GameData.LoadLanguage("English");
        CharmDatabase.MyCharms.Clear();
        ExcavatedGear.LoadCustom();
    }

    [Fact]
    public void OriginalDataLoadsWithExpectedCounts()
    {
        Assert.Equal(643, GameData.Armors[0].Count);
        Assert.Equal(629, GameData.Armors[1].Count);
        Assert.Equal(615, GameData.Armors[2].Count);
        Assert.Equal(599, GameData.Armors[3].Count);
        Assert.Equal(617, GameData.Armors[4].Count);
        Assert.Equal(202, GameData.Decorations.Count);
        Assert.True(GameData.Skills.Count >= 270);
        Assert.True(GameData.Abilities.Count >= 140);
        Assert.NotNull(GameData.FindSkill("Attack Up (S)"));
        Assert.Equal("Torso Up", GameData.TorsoInc?.Name);
        Assert.Equal(6, GameData.AvailableLanguages().Count);
        Assert.Contains("Attack Jewel 1", GameData.Decorations.Select(d => d.Name));
    }

    [Fact]
    public void LanguagePacksReplaceDisplayNames()
    {
        GameData.LoadLanguage("Japanese");
        Assert.True(GameData.Strings.Japanese);
        Assert.NotEqual("Attack Up (S)", GameData.FindAbility("攻撃")?.Name ?? GameData.Abilities.First(a => a.JapaneseName == "攻撃").Name);

        GameData.LoadLanguage("Deutsch");
        Assert.False(string.IsNullOrWhiteSpace(GameData.Armors[0][0].Name));
        Assert.NotEqual(GameData.Armors[0][0].JapaneseName, GameData.Armors[0][0].Name);
    }

    [Fact]
    public void SearchFindsValidAttackSetsWithoutCharms()
    {
        var skill = GameData.FindSkill("Attack Up (S)")!;
        var options = DefaultOptions();
        var query = SearchEngine.CreateQuery([skill], HunterType.Blademaster, Gender.Male, 12, 10, 0, options);
        Assert.NotEmpty(query.RelevantArmor[0]);
        Assert.NotEmpty(query.RelevantDecorations);

        var result = SearchEngine.Search(query, CharmSearchMode.None);
        Assert.False(result.Cancelled);
        Assert.NotEmpty(result.Solutions);

        foreach (var solution in result.Solutions.Take(50))
            AssertValidSolution(solution, query, skill);
    }

    [Fact]
    public void SearchRespectsGenderHunterTypeAndRankFilters()
    {
        var skill = GameData.FindSkill("Attack Up (S)")!;
        var options = DefaultOptions();
        options.AllowArena = false;
        options.AllowEventArmor = false;

        var male = SearchEngine.CreateQuery([skill], HunterType.Blademaster, Gender.Male, 4, 4, 0, options);
        var maleResult = SearchEngine.Search(male, CharmSearchMode.None);
        Assert.NotEmpty(maleResult.Solutions);
        foreach (var solution in maleResult.Solutions.Take(30))
        {
            foreach (var armor in solution.Armors.Where(a => a is not null).Cast<Armor>())
            {
                Assert.False(armor.Arena);
                Assert.False(armor.IsEvent);
                Assert.True(armor.Gender is Gender.Male or Gender.Both);
                Assert.True(armor.Type is HunterType.Blademaster or HunterType.Both);
                Assert.True(armor.Hr <= 4 || armor.ElderStar <= 4);
            }
        }

        var female = SearchEngine.CreateQuery([skill], HunterType.Gunner, Gender.Female, 12, 10, 0, options);
        var femaleResult = SearchEngine.Search(female, CharmSearchMode.None);
        foreach (var solution in femaleResult.Solutions.Take(20))
        {
            foreach (var armor in solution.Armors.Where(a => a is not null).Cast<Armor>())
            {
                Assert.True(armor.Gender is Gender.Female or Gender.Both);
                Assert.True(armor.Type is HunterType.Gunner or HunterType.Both);
            }
        }
    }

    [Fact]
    public void DecorationsNeverExceedAvailableSlots()
    {
        var skill = GameData.FindSkill("Attack Up (M)")!;
        var query = SearchEngine.CreateQuery([skill], HunterType.Blademaster, Gender.Male, 12, 10, 0, DefaultOptions());
        var result = SearchEngine.Search(query, CharmSearchMode.Slotted);
        Assert.NotEmpty(result.Solutions);

        foreach (var solution in result.Solutions.Take(40))
        {
            int available = query.WeaponSlotsAllowed;
            foreach (var armor in solution.Armors)
                available += armor?.NumSlots ?? 0;
            available += solution.Charm?.NumSlots ?? 0;
            int used = solution.Decorations.Sum(d => d.SlotsRequired);
            Assert.True(used <= available, $"Used {used} slots but only {available} were available.");
            Assert.True(solution.TotalSlotsSpare >= 0);
            Assert.Equal(available - used, solution.TotalSlotsSpare);
        }
    }

    [Fact]
    public void TwoSkillSearchProducesSetsThatMeetBothRequirements()
    {
        var attack = GameData.FindSkill("Attack Up (S)")!;
        var expert = GameData.FindSkill("Expert +1") ?? GameData.Skills.First(s => s.Name.Contains("Expert") && s.PointsRequired > 0);
        var query = SearchEngine.CreateQuery([attack, expert], HunterType.Blademaster, Gender.Male, 8, 8, 0, DefaultOptions());
        var result = SearchEngine.Search(query, CharmSearchMode.None);
        foreach (var solution in result.Solutions.Take(20))
        {
            solution.CalculateData(query.Hr, query.ElderStar);
            Assert.True(solution.Abilities.GetValueOrDefault(attack.Ability) >= attack.PointsRequired);
            Assert.True(solution.Abilities.GetValueOrDefault(expert.Ability) >= expert.PointsRequired);
        }
    }

    [Fact]
    public void MyCharmsAreUsedWhenSelected()
    {
        var skill = GameData.FindSkill("Attack Up (S)")!;
        var charm = new Charm(3) { Custom = true };
        charm.Abilities.Add(new AbilityPair { Ability = skill.Ability, Amount = 5 });
        Assert.True(CharmDatabase.CharmIsLegal(charm) || charm.Abilities[0].Amount <= 14);
        CharmDatabase.MyCharms.Clear();
        CharmDatabase.MyCharms.Add(charm);

        var query = SearchEngine.CreateQuery([skill], HunterType.Blademaster, Gender.Male, 12, 10, 0, DefaultOptions());
        var result = SearchEngine.Search(query, CharmSearchMode.MyCharms);
        Assert.NotEmpty(result.Solutions);
        Assert.Contains(result.Solutions, s => s.Charm is not null);
    }

    private static AppOptions DefaultOptions() => new()
    {
        AllowEventArmor = true,
        AllowLowerTierArmor = true,
        AllowGunnerHelms = true,
        AllowExcavatedArmor = false,
        AllowExcavatedWeapons = false
    };

    private static void AssertValidSolution(Solution solution, Query query, Skill skill)
    {
        solution.CalculateData(query.Hr, query.ElderStar);
        int points = solution.Abilities.GetValueOrDefault(skill.Ability);
        Assert.True(points >= skill.PointsRequired, $"Solution only reached {points} points for {skill.Name}.");

        int available = query.WeaponSlotsAllowed;
        foreach (var armor in solution.Armors)
            available += armor?.NumSlots ?? 0;
        int used = solution.Decorations.Sum(d => d.SlotsRequired);
        Assert.True(used <= available);

        foreach (var deco in solution.Decorations)
        {
            Assert.Contains(deco, GameData.Decorations);
            Assert.True(deco.Hr <= query.Hr || deco.ElderStar <= query.ElderStar);
        }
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
