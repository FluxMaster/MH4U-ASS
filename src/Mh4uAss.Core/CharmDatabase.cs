namespace Mh4uAss.Core;

public sealed class CharmLocationDatum
{
    public int[,] Table { get; set; } = new int[17, 6];
    public string? Example { get; set; }
    public string?[] Examples { get; set; } = new string?[17];
}

public static class CharmDatabase
{
    public const int NumCharmTypes = 6;
    public static List<Charm> MyCharms { get; } = [];
    public static Dictionary<string, CharmLocationDatum> LocationCache { get; } = new(StringComparer.Ordinal);

    private static readonly int[] TableSeeds = [1, 15, 5, 13, 4, 3, 9, 12, 26, 18, 163, 401, 6, 2, 489, 802, 1203];
    private static readonly byte[] Skill2Chance = [100, 35, 25, 20, 15, 25];
    private static byte[][] Skill1Table = [];
    private static sbyte[]?[] Skill2Table = [];
    private static byte[][] SlotTable = [];
    private static List<ushort>[] TableSeedList = [];

    public static string CharmsPath => Path.Combine(GameData.DataRoot, "mycharms.txt");

    public static void GenerateCharmTable(string dataRoot)
    {
        LocationCache.Clear();
        LoadCharmTableData(dataRoot);
        CreateTableSeedList();
        SetupSingleSkillMaxes();
    }

    public static bool CreateNewCustom()
    {
        if (File.Exists(CharmsPath))
            return false;
        MyCharms.Clear();
        var charm = new Charm(0) { Custom = true };
        if (GameData.AutoGuard is not null)
            charm.Abilities.Add(new AbilityPair { Ability = GameData.AutoGuard, Amount = 10 });
        MyCharms.Add(charm);
        return true;
    }

    public static List<Charm> LoadCharms(string filename)
    {
        var results = new List<Charm>();
        if (!File.Exists(filename))
            return results;

        foreach (string raw in File.ReadLines(filename))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#')
                continue;
            var split = TextUtil.SplitCsv(line);
            if (split.Count != 5)
                return [];

            try
            {
                var charm = new Charm { NumSlots = int.Parse(split[0]), Custom = true };
                if (split[1] != "")
                {
                    if (GameData.Strings.English)
                        split[1] = FixTypos(split[1]);
                    var ability = GameData.FindAbility(split[1]);
                    if (ability is null)
                        return [];
                    charm.Abilities.Add(new AbilityPair { Ability = ability, Amount = int.Parse(split[2]) });
                }
                if (split[3] != "")
                {
                    if (GameData.Strings.English)
                        split[3] = FixTypos(split[3]);
                    var ability = GameData.FindAbility(split[3]);
                    if (ability is null)
                        return [];
                    charm.Abilities.Add(new AbilityPair { Ability = ability, Amount = int.Parse(split[4]) });
                }
                results.Add(charm);
            }
            catch
            {
                return [];
            }
        }

        return results;
    }

    public static bool LoadCustom()
    {
        if (!File.Exists(CharmsPath))
        {
            MyCharms.Clear();
            var charm = new Charm(0) { Custom = true };
            if (GameData.AutoGuard is not null)
                charm.Abilities.Add(new AbilityPair { Ability = GameData.AutoGuard, Amount = 10 });
            MyCharms.Add(charm);
            return true;
        }

        var charms = LoadCharms(CharmsPath);
        if (charms.Count == 0)
            return false;

        MyCharms.Clear();
        foreach (var charm in charms)
        {
            if (CharmIsLegal(charm))
            {
                charm.Custom = true;
                MyCharms.Add(charm);
            }
        }
        return true;
    }

    public static void SaveCustom()
    {
        using var writer = new StreamWriter(CharmsPath);
        writer.WriteLine("#Format: Slots,Skill1,Points1,Skill2,Points2");
        foreach (var charm in MyCharms)
        {
            writer.Write(charm.NumSlots);
            for (int i = 0; i < 2; i++)
            {
                if (i < charm.Abilities.Count)
                    writer.Write("," + charm.Abilities[i].Ability.Name + "," + charm.Abilities[i].Amount);
                else
                    writer.Write(",,");
            }
            writer.WriteLine();
        }
    }

    public static List<Charm> GetCharms(Query query, bool useTwoSkillCharms)
    {
        var result = new List<Charm>();
        int maxType = CalcMaxCharmType(query);
        GetSingleSkillCharms(result, query.Skills, maxType);
        if (useTwoSkillCharms && maxType > 0)
            GetDoubleSkillCharms(result, query.Skills, maxType);
        AddSlotOnlyCharms(result, maxType);
        return result;
    }

    public static bool CharmIsLegal(Charm charm)
    {
        if (charm.NumSlots >= 4)
            return false;
        if (charm.Abilities.Count == 0 || IsAutoGuardCharm(charm) || IsRiderInfectionCharm(charm))
            return true;
        if (charm.Abilities.Count == 1)
        {
            var pair = charm.Abilities[0];
            int[] start = [0, 0, 1, 2];
            if (charm.NumSlots < 0 || charm.NumSlots > 3 || pair.Ability.MaxSingleSkill is null)
                return false;
            for (int c = start[charm.NumSlots]; c < NumCharmTypes; c++)
            {
                if (pair.Amount <= pair.Ability.MaxSingleSkill[c])
                    return true;
            }
            return false;
        }
        if (charm.Abilities.Count == 2)
        {
            if (!CanFindTwoSkillCharm(charm))
            {
                (charm.Abilities[0], charm.Abilities[1]) = (charm.Abilities[1], charm.Abilities[0]);
                if (CanFindTwoSkillCharm(charm))
                {
                    (charm.Abilities[0], charm.Abilities[1]) = (charm.Abilities[1], charm.Abilities[0]);
                    return true;
                }
                (charm.Abilities[0], charm.Abilities[1]) = (charm.Abilities[1], charm.Abilities[0]);
                return false;
            }
            return true;
        }
        return false;
    }

    public static CharmLocationDatum FindCharmLocations(Charm charm)
    {
        var result = new CharmLocationDatum();
        const int limit = 64000;
        int found = 0;
        for (int charmType = 0; charmType < NumCharmTypes; charmType++)
        {
            if (charm.NumSlots > charmType + 1)
                continue;
            if (charm.Abilities.Count == 0)
            {
                for (int t = 0; t < TableSeeds.Length; t++)
                    result.Table[t, charmType] = limit;
                continue;
            }

            int skill1Index = FindSkillIndex(Skill1Table[charmType], charm.Abilities[0].Ability.StaticIndex, charm.Abilities[0].Amount, signed: false);
            int num1 = Skill1Table[charmType].Length / 3;
            if (charm.Abilities.Count == 1)
            {
                FindOneSkillLocations(result, charm, charmType, skill1Index, limit, ref found);
            }
            else if (Skill2Table[charmType] is not null)
            {
                if (skill1Index >= Skill1Table[charmType].Length)
                    continue;
                int skill2Index = FindSkillIndexSigned(Skill2Table[charmType]!, charm.Abilities[1].Ability.StaticIndex, charm.Abilities[1].Amount);
                if (skill2Index >= Skill2Table[charmType]!.Length)
                    continue;
                int num2 = Skill2Table[charmType]!.Length / 3;
                for (int n = skill1Index / 3; n < 65363; n += num1)
                {
                    int table = FindTable(n);
                    if (table == -1)
                        continue;
                    for (int m = skill2Index / 3; m < 65363; m += num2)
                    {
                        int initm = ReverseRnd(ReverseRnd(m == 0 ? num2 : m));
                        string? generated = CanGenerateCharm2(charmType, n, initm, charm);
                        if (generated is null)
                            continue;
                        if (result.Table[table, charmType]++ == 0)
                            result.Examples[table] = generated;
                        else
                            result.Examples[table] = null;
                        if (found++ == 0)
                            result.Example = generated;
                        else
                            result.Example = null;
                    }
                }
            }
        }
        return result;
    }

    public static CharmLocationDatum FindCharmLocations(string charmName)
    {
        if (LocationCache.TryGetValue(charmName, out var cached))
            return cached;
        var charm = ParseCharmName(charmName);
        var result = FindCharmLocations(charm);
        LocationCache[charmName] = result;
        return result;
    }

    public static string FormatCharmLocations(CharmLocationDatum results)
    {
        var sb = new System.Text.StringBuilder();
        if (!string.IsNullOrEmpty(results.Example))
            sb.AppendLine(results.Example);
        bool any = false;
        for (int table = 0; table < results.Table.GetLength(0); table++)
        {
            bool row = false;
            for (int charmType = 0; charmType < NumCharmTypes; charmType++)
            {
                if (results.Table[table, charmType] != 0)
                    row = true;
            }
            if (!row)
                continue;
            any = true;
            sb.Append(GameData.Strings.Get(StringId.Table)).Append(' ').Append(table + 1).Append(": ");
            string[] charmTypes = ["Mystery", "Shining", "Timeworn", "Distortion", "Weathered", "Carved"];
            for (int charmType = 0; charmType < NumCharmTypes; charmType++)
            {
                if (charmType > 0)
                    sb.Append(", ");
                sb.Append(charmTypes[charmType]).Append(' ').Append(FormatLocationCount(results.Table[table, charmType]));
            }
            sb.AppendLine();
        }
        if (!any)
            sb.AppendLine(GameData.Strings.Get(StringId.UnknownCharm));
        return sb.ToString().TrimEnd();
    }

    public static Charm ParseCharmName(string charm)
    {
        int slots = 0;
        if (charm.Length >= 3)
        {
            string tail = charm[^3..];
            slots = tail.Count(c => c == 'O');
        }

        var result = new Charm(slots);
        if (charm.Length == 0 || charm[0] == 'O' || charm.StartsWith("---", StringComparison.Ordinal))
            return result;

        int comma = charm.IndexOf(',');
        if (comma < 0)
        {
            int space = charm.IndexOf(' ');
            if (space <= 1)
                return result;
            int points = int.Parse(charm[1..space]);
            string abilityName = charm[(space + 1)..^4].Trim();
            var ability = GameData.FindAbility(abilityName) ?? GameData.FindCharmAbility(abilityName);
            if (ability is not null)
                result.Abilities.Add(new AbilityPair { Ability = ability, Amount = points });
        }
        else
        {
            int space1 = charm.IndexOf(' ');
            int space2 = charm.IndexOf(' ', comma + 2);
            if (space1 <= 1 || space2 < 0)
                return result;
            int points1 = int.Parse(charm[1..space1]);
            string ability1Name = charm[(space1 + 1)..comma];
            int points2 = int.Parse(charm[(comma + 2)..space2]);
            string ability2Name = charm[(space2 + 1)..^4].Trim();
            var ability1 = GameData.FindAbility(ability1Name) ?? GameData.FindCharmAbility(ability1Name);
            var ability2 = GameData.FindAbility(ability2Name) ?? GameData.FindCharmAbility(ability2Name);
            if (ability1 is not null)
                result.Abilities.Add(new AbilityPair { Ability = ability1, Amount = points1 });
            if (ability2 is not null)
                result.Abilities.Add(new AbilityPair { Ability = ability2, Amount = points2 });
        }
        return result;
    }

    private static string FormatLocationCount(int value) => value >= 64000 ? value + "+" : value.ToString();

    /// <summary>
    /// Full one-skill table search from the original MH4 implementation.
    /// MH4U left this loop commented out and marked most tables as 64000+.
    /// </summary>
    private static void FindOneSkillLocations(CharmLocationDatum result, Charm charm, int charmType, int skill1Index, int limit, ref int found)
    {
        int skill2Index = -1;
        if (Skill2Table[charmType] is not null)
            skill2Index = FindSkillIndexSigned(Skill2Table[charmType]!, charm.Abilities[0].Ability.StaticIndex, charm.Abilities[0].Amount);

        bool canSkill1 = skill1Index < Skill1Table[charmType].Length;
        bool canSkill2 = Skill2Table[charmType] is not null && skill2Index >= 0 && skill2Index < Skill2Table[charmType]!.Length;
        if (!canSkill1 && !canSkill2)
            return;

        int num1 = Skill1Table[charmType].Length / 3;
        int num2 = Skill2Table[charmType] is null ? 0 : Skill2Table[charmType]!.Length / 3;
        int skill1Seed = canSkill1 ? skill1Index / 3 : -1;
        int skill2Seed = canSkill2 ? skill2Index / 3 : -1;

        for (int table = 0; table < TableSeeds.Length; table++)
        {
            int n = TableSeeds[table];
            do
            {
                if (result.Table[table, charmType] >= limit)
                    break;

                bool skill1Match = canSkill1 && n % num1 == skill1Seed;
                if (skill1Match)
                {
                    for (int m = 1; m < 65363; m++)
                    {
                        if (result.Table[table, charmType] >= limit)
                            break;
                        CountOneSkillMatch(result, charm, charmType, n, m, table, ref found);
                    }
                }
                else if (canSkill2 && num2 > 0)
                {
                    int nAfterSkill2Roll = Rnd(Rnd(n));
                    int skill2Start = skill2Seed == 0 ? num2 : skill2Seed;
                    for (int skill2Roll = skill2Start; skill2Roll < 65363; skill2Roll += num2)
                    {
                        if (result.Table[table, charmType] >= limit)
                            break;
                        int mAfterSkill2Pick = ReverseRnd(skill2Roll);
                        if (((nAfterSkill2Roll ^ mAfterSkill2Pick) % 100) < Skill2Chance[charmType])
                            continue;
                        int m = ReverseRnd(mAfterSkill2Pick);
                        if (m == 0)
                            continue;
                        CountOneSkillMatch(result, charm, charmType, n, m, table, ref found);
                    }
                }

                n = Rnd(n);
            } while (n != TableSeeds[table]);
        }
    }

    private static void CountOneSkillMatch(CharmLocationDatum result, Charm charm, int charmType, int n, int m, int table, ref int found)
    {
        string? generated = CanGenerateCharm1(charmType, n, m, charm);
        if (generated is null)
            return;
        if (result.Table[table, charmType]++ == 0)
            result.Examples[table] = generated;
        else
            result.Examples[table] = null;
        if (found++ == 0)
            result.Example = generated;
        else
            result.Example = null;
    }

    private static string? CanGenerateCharm1(int charmType, int n, int m, Charm charm)
    {
        var skill1 = Skill1Table[charmType];
        var skill2 = Skill2Table[charmType];
        int num1 = skill1.Length / 3;
        int num2 = skill2 is null ? 0 : skill2.Length / 3;

        int skill1Index = n % num1;
        int skill1Name = skill1[skill1Index * 3];
        int skill1Min = skill1[skill1Index * 3 + 1];
        int skill1Max = skill1[skill1Index * 3 + 2];
        n = Rnd(n);
        int point1 = skill1Min + (n ^ m) % (skill1Max - skill1Min + 1);

        int point2 = 0, skill2Name = 0, skill2Max = 1;
        n = Rnd(n);
        m = Rnd(m);
        if (skill2 is not null && num2 > 0 && (n ^ m) % 100 >= Skill2Chance[charmType])
        {
            m = Rnd(m);
            int skill2Index = m % num2;
            skill2Name = (byte)skill2[skill2Index * 3];
            int skill2Min = skill2[skill2Index * 3 + 1];
            skill2Max = skill2[skill2Index * 3 + 2];
            if (skill2Min > 0)
            {
                n = Rnd(n);
                m = Rnd(m);
                point2 = ((n ^ m) % (skill2Max - skill2Min + 1)) + skill2Min;
            }
            else
            {
                n = Rnd(n);
                if (n % 2 == 1)
                {
                    n = Rnd(n);
                    m = Rnd(m);
                    point2 = (n ^ m) % skill2Max + 1;
                }
                else
                {
                    n = Rnd(n);
                    m = Rnd(m);
                    point2 = skill2Min + (n ^ m) % (-skill2Min);
                }
            }

            if (skill1Name == skill2Name)
            {
                skill2Name = 0;
                point2 = 0;
            }
        }

        var requested = charm.Abilities[0];
        bool skill1Ok = skill1Name == requested.Ability.StaticIndex && point1 >= requested.Amount;
        bool skill2Ok = point2 != 0 && skill2Name == requested.Ability.StaticIndex && point2 >= requested.Amount;
        if (!skill1Ok && !skill2Ok)
            return null;

        int slotTable = (int)Math.Floor(point1 * 10.0 / skill1Max + (point2 > 0 ? point2 * 10.0 / skill2Max : 0));
        n = Rnd(n);
        int slotRoll;
        if ((n & 128) != 0)
        {
            n = Rnd(n);
            slotRoll = n % 100;
        }
        else
        {
            m = Rnd(m);
            slotRoll = m % 100;
        }

        int numSlots = GetNumSlots(charmType, slotTable, slotRoll);
        if (numSlots < charm.NumSlots)
            return null;

        var generated = new Charm(numSlots);
        generated.Abilities.Add(new AbilityPair { Ability = AbilityByStaticIndex(skill1Name), Amount = point1 });
        if (point2 != 0)
            generated.Abilities.Add(new AbilityPair { Ability = AbilityByStaticIndex(skill2Name), Amount = point2 });
        return generated.GetName();
    }

    private static Ability AbilityByStaticIndex(int staticIndex)
    {
        if (staticIndex >= 0 && staticIndex < GameData.Abilities.Count && GameData.Abilities[staticIndex].StaticIndex == staticIndex)
            return GameData.Abilities[staticIndex];
        return GameData.Abilities.First(a => a.StaticIndex == staticIndex);
    }

    public static string FixTypos(string input) => input switch
    {
        "Faint" => "Stun",
        "Snow/Mud Res" => "Mud/Snow",
        "Defense Lock" => "Def Lock",
        "Fast Charge" => "FastCharge",
        "Stamina Drain" => "Stam Drain",
        "Constitution" => "Constitutn",
        "Stamina Recovery" => "Stam Recov",
        "Evade Distance" => "Evade Dist",
        "Elemental Attack" => "Elemental",
        "Fire Attack" => "Fire Atk",
        "Water Attack" => "Water Atk",
        "Thunder Attack" => "ThunderAtk",
        "Ice Attack" => "Ice Atk",
        "Dragon Attack" => "Dragon Atk",
        "Thunder Res" => "ThunderRes",
        "Sharpening Speed" => "Sharpener",
        "Punishing Draw" => "PunishDraw",
        "Critical Draw" => "Crit Draw",
        "Reload Speed" => "Reload Spd",
        "Slime S+" => "Blast S+",
        "Paralysis C+" => "Para C+",
        "Slime C+" => "Blast C+",
        "Recovery Level" => "Rec Level",
        "Wide Range" => "Wide-Range",
        "Lasting Power" => "LastingPwr",
        "Speed Gather" => "Spd Gather",
        "Tranquilizer" => "Tranquilzr",
        "Transporter" => "Transportr",
        "Speed Setup" => "SpeedSetup",
        "Free Element" => "FreeElemnt",
        "Team Player" => "TeamPlayer",
        "Team Leader" => "TeamLeader",
        "Steadyhand" => "SteadyHand",
        "Single-Minded" => "Ferocity",
        "Firm Defence" => "Resilience",
        "Greedy" => "Avarice",
        "Infection Res" => "Frenzy Res",
        "Precise Attack" => "Brutality",
        "Rider" => "Mounting",
        "Martial Arts" => "Readiness",
        "Acrobat" => "Nimbleness",
        "Shielder" => "Stalwart",
        "Finesse" => "Prudence",
        "Charm Collector" => "Hoarding",
        "Amplifier" => "Amplify",
        "Bleed Res" => "Bleeding",
        "Diet" => "LightEater",
        "Mushrooms" => "Mycology",
        "Appetite" => "PowerEater",
        "Range Extend" => "Dead Eye",
        "Tricksy" => "Covert",
        "Blade" => "Edge Lore",
        "Status Crit" => "CritStatus",
        "Elemental Crit" => "CritElemnt",
        "Sticky Fighter" => "D. Fencing",
        "Hidden Power" => "Arcana",
        "Trap Master" => "Mechanic",
        "Hard Hitting" => "Brawn",
        _ => input
    };

    private static int CalcMaxCharmType(Query query)
    {
        int[] hrToCharmType = [0, 0, 0, 0, 1, 2, 2, 2, 4, 4, 4, 4, 5, 5, 5];
        int effectiveHr = query.Hr;
        if (effectiveHr < 4 && query.ElderStar > 6)
            effectiveHr = 4;
        if (effectiveHr < 5 && query.ElderStar > 7)
            effectiveHr = 5;
        if (effectiveHr < 0)
            effectiveHr = 0;
        if (effectiveHr >= hrToCharmType.Length)
            effectiveHr = hrToCharmType.Length - 1;
        return hrToCharmType[effectiveHr];
    }

    private static void GetSingleSkillCharms(List<Charm> list, List<Skill> skills, int maxCharmType)
    {
        int maxSlots = Math.Min(3, maxCharmType + 1);
        foreach (var skill in skills)
        {
            if (skill.Ability.MaxSingleSkill is null)
                continue;
            for (int slots = 1; slots <= maxSlots; slots++)
            {
                var charm = new Charm { NumSlots = slots };
                charm.Abilities.Add(new AbilityPair { Ability = skill.Ability, Amount = skill.Ability.MaxSingleSkill[maxCharmType] });
                list.Add(charm);
            }
        }
    }

    private static void GetDoubleSkillCharms(List<Charm> list, List<Skill> skills, int maxCharmType)
    {
        int maxSlots = Math.Min(3, maxCharmType + 1);
        var twoSkills = new List<Charm>[maxSlots + 1];
        for (int k = 0; k <= maxSlots; k++)
            twoSkills[k] = [];

        for (int i = 1; i < skills.Count; i++)
        {
            var ab1 = skills[i].Ability;
            for (int j = 0; j < i; j++)
            {
                var ab2 = skills[j].Ability;
                AddTwoSkillCharms(twoSkills, ab1, ab2, maxCharmType, maxSlots);
                AddTwoSkillCharms(twoSkills, ab2, ab1, maxCharmType, maxSlots);
            }
        }

        foreach (var charm in list)
        {
            if (!ContainsBetterCharm(twoSkills[charm.NumSlots], charm))
                twoSkills[charm.NumSlots].Add(charm);
        }

        list.Clear();
        for (int k = 0; k <= maxSlots; k++)
            list.AddRange(twoSkills[k]);
    }

    private static void AddTwoSkillCharms(List<Charm>[] twoSkills, Ability ab1, Ability ab2, int maxCharmType, int maxSlots)
    {
        var charms = new List<uint>[maxSlots + 1];
        for (int k = 0; k <= maxSlots; k++)
            charms[k] = [];
        FindTwoSkillCharms(charms, ab1.StaticIndex, ab2.StaticIndex, maxCharmType);
        for (int k = 0; k <= maxSlots; k++)
        {
            for (int l = charms[k].Count - 1; l >= 0; l--)
            {
                int p1 = (int)(charms[k][l] >> 16);
                int p2 = (int)(charms[k][l] & 0xFFFF);
                if (!ContainsBetterCharm(twoSkills[k], p1, p2, ab1, ab2))
                {
                    var charm = new Charm(k);
                    charm.Abilities.Add(new AbilityPair { Ability = ab1, Amount = p1 });
                    charm.Abilities.Add(new AbilityPair { Ability = ab2, Amount = p2 });
                    twoSkills[k].Add(charm);
                }
            }
        }
    }

    private static void AddSlotOnlyCharms(List<Charm> result, int maxCharmType)
    {
        bool[] have = new bool[4];
        foreach (var charm in result)
        {
            if (charm.NumSlots >= 0 && charm.NumSlots < 4)
                have[charm.NumSlots] = true;
        }
        for (int slots = Math.Min(3, maxCharmType + 1); slots > 0; slots--)
        {
            if (!have[slots])
            {
                result.Add(new Charm(slots));
                break;
            }
        }
    }

    private static bool ContainsBetterCharm(List<Charm> charms, int p1, int p2, Ability ab1, Ability ab2) =>
        charms.Any(c => c.Abilities.Count >= 2 && c.Abilities[0].Ability == ab1 && c.Abilities[1].Ability == ab2 && c.Abilities[0].Amount >= p1 && c.Abilities[1].Amount >= p2);

    private static bool ContainsBetterCharm(List<Charm> charms, Charm charm) =>
        charms.Any(c =>
            (c.Abilities[0].Ability == charm.Abilities[0].Ability && c.Abilities[0].Amount >= charm.Abilities[0].Amount) ||
            (c.Abilities.Count == 2 && c.Abilities[1].Ability == charm.Abilities[0].Ability && c.Abilities[1].Amount >= charm.Abilities[0].Amount));

    private static void LoadCharmTableData(string dataRoot)
    {
        string[] names = ["mystery", "shining", "ancient", "distorted", "enduring", "graven"];
        Skill1Table = new byte[NumCharmTypes][];
        Skill2Table = new sbyte[NumCharmTypes][];
        SlotTable = new byte[NumCharmTypes][];
        string dir = Path.Combine(dataRoot, "Charm Generation");
        for (int i = 0; i < NumCharmTypes; i++)
        {
            SlotTable[i] = LoadSlotTable(Path.Combine(dir, names[i] + "_slots.csv"));
            Skill1Table[i] = LoadSkillTableUnsigned(Path.Combine(dir, names[i] + "_skill1.csv"));
            string skill2 = Path.Combine(dir, names[i] + "_skill2.csv");
            Skill2Table[i] = i > 0 && File.Exists(skill2) ? LoadSkillTableSigned(skill2) : null;
        }
    }

    private static byte[] LoadSlotTable(string filename)
    {
        var lines = File.ReadAllLines(filename);
        var result = new byte[Math.Max(0, lines.Length * 3 - 3)];
        int index = 0;
        for (int i = 1; i < lines.Length; i++)
        {
            var tokens = lines[i].Split(',');
            for (int j = 1; j < tokens.Length; j++)
                result[index++] = (byte)int.Parse(tokens[j]);
        }
        return result;
    }

    private static byte[] LoadSkillTableUnsigned(string filename)
    {
        var lines = File.ReadAllLines(filename);
        var result = new byte[Math.Max(0, lines.Length * 3 - 3)];
        int index = 0;
        for (int i = 1; i < lines.Length; i++)
        {
            var tokens = lines[i].Split(',');
            var ability = GameData.FindCharmAbility(tokens[0]) ?? throw new InvalidDataException($"Unknown charm skill {tokens[0]}");
            result[index++] = (byte)ability.StaticIndex;
            result[index++] = (byte)int.Parse(tokens[1]);
            result[index++] = (byte)int.Parse(tokens[2]);
        }
        return result;
    }

    private static sbyte[] LoadSkillTableSigned(string filename)
    {
        var lines = File.ReadAllLines(filename);
        var result = new sbyte[Math.Max(0, lines.Length * 3 - 3)];
        int index = 0;
        for (int i = 1; i < lines.Length; i++)
        {
            var tokens = lines[i].Split(',');
            var ability = GameData.FindCharmAbility(tokens[0]) ?? throw new InvalidDataException($"Unknown charm skill {tokens[0]}");
            result[index++] = (sbyte)ability.StaticIndex;
            result[index++] = (sbyte)int.Parse(tokens[1]);
            result[index++] = (sbyte)int.Parse(tokens[2]);
        }
        return result;
    }

    private static void SetupSingleSkillMaxes()
    {
        foreach (var ability in GameData.Abilities)
        {
            ability.MaxSingleSkill = new byte[NumCharmTypes];
            for (int charmType = 0; charmType < NumCharmTypes; charmType++)
                ability.MaxSingleSkill[charmType] = GetMaxSingleSkill(ability.StaticIndex, charmType);
        }
    }

    private static byte GetMaxSingleSkill(int index, int charmType)
    {
        byte result = 0;
        for (int i = 0; i < Skill1Table[charmType].Length; i += 3)
        {
            if (Skill1Table[charmType][i] == index)
                result = Math.Max(result, Skill1Table[charmType][i + 2]);
        }
        if (Skill2Table[charmType] is not null)
        {
            var table = Skill2Table[charmType]!;
            for (int i = 0; i < table.Length; i += 3)
            {
                if ((byte)table[i] == index)
                    result = Math.Max(result, (byte)table[i + 2]);
            }
        }
        return result;
    }

    private static void CreateTableSeedList()
    {
        TableSeedList = new List<ushort>[TableSeeds.Length];
        for (int i = 0; i < TableSeeds.Length; i++)
        {
            TableSeedList[i] = [];
            int n = TableSeeds[i];
            do
            {
                TableSeedList[i].Add((ushort)(n & 0xFFFF));
                n = Rnd(n);
            } while (n != TableSeeds[i]);
            TableSeedList[i].Sort();
        }
    }

    private static int FindTable(int n)
    {
        for (int i = 0; i < TableSeedList.Length; i++)
        {
            if (TableSeedList[i].BinarySearch((ushort)n) >= 0)
                return i;
        }
        return -1;
    }

    private static int Rnd(int n)
    {
        if (n == 0)
            return 176;
        return (n * 176) % 65363;
    }

    private static int ReverseRnd(int n) => (n * 7799) % 65363;

    private static int GetNumSlots(int charmType, int slotTable, int roll)
    {
        int tableIndex = Math.Min(slotTable, SlotTable[charmType].Length / 3) - 1;
        if (tableIndex < 0)
            tableIndex = 0;
        int for1 = SlotTable[charmType][tableIndex * 3 + 0];
        int for2 = SlotTable[charmType][tableIndex * 3 + 1];
        int for3 = SlotTable[charmType][tableIndex * 3 + 2];
        if (roll >= for2)
            return roll >= for3 ? 3 : 2;
        return roll >= for1 ? 1 : 0;
    }

    private static void FindTwoSkillCharms(List<uint>[] charms, int index1, int index2, int maxCharmType)
    {
        for (int charmType = 1; charmType <= maxCharmType; charmType++)
        {
            int skill1 = -1;
            for (int i = 0; i < Skill1Table[charmType].Length; i += 3)
            {
                if (Skill1Table[charmType][i] == index1)
                {
                    skill1 = i;
                    break;
                }
            }
            if (skill1 < 0 || Skill2Table[charmType] is null)
                continue;

            int skill2 = -1;
            var table2 = Skill2Table[charmType]!;
            for (int i = 0; i < table2.Length; i += 3)
            {
                if ((byte)table2[i] == index2)
                {
                    skill2 = i;
                    break;
                }
            }
            if (skill2 < 0)
                continue;

            int num1 = Skill1Table[charmType].Length / 3;
            int num2 = table2.Length / 3;
            SearchTwoSkillCharms(charms, skill1 / 3, skill2 / 3, num1, num2, charmType);
        }
    }

    private static void SearchTwoSkillCharms(List<uint>[] charms, int n0, int m0, int num1, int num2, int charmType)
    {
        for (int n = n0; n < 65363; n += num1)
        {
            for (int m = m0; m < 65363; m += num2)
            {
                int initm = ReverseRnd(ReverseRnd(m == 0 ? num2 : m));
                if (TryTwoSkillCharm(charmType, n, initm, charms))
                    return;
            }
        }
    }

    private static bool TryTwoSkillCharm(int charmType, int n, int m, List<uint>[] charms)
    {
        var skill1 = Skill1Table[charmType];
        var skill2 = Skill2Table[charmType];
        int num1 = skill1.Length / 3;
        int num2 = skill2 is null ? 0 : skill2.Length / 3;

        int skill1Index = n % num1;
        int skill1Name = skill1[skill1Index * 3];
        int skill1Min = skill1[skill1Index * 3 + 1];
        int skill1Max = skill1[skill1Index * 3 + 2];
        n = Rnd(n);
        int point1 = skill1Min + (n ^ m) % (skill1Max - skill1Min + 1);

        int point2 = 0, skill2Min = 0, skill2Max = 0, skill2Name = 0;
        n = Rnd(n);
        m = Rnd(m);
        if ((n ^ m) % 100 >= Skill2Chance[charmType])
        {
            if (skill2 is null || num2 == 0)
                return false;
            m = Rnd(m);
            int skill2Index = m % num2;
            skill2Name = (byte)skill2[skill2Index * 3];
            skill2Min = skill2[skill2Index * 3 + 1];
            skill2Max = skill2[skill2Index * 3 + 2];
            if (skill2Min > 0)
            {
                n = Rnd(n);
                m = Rnd(m);
                point2 = ((n ^ m) % (skill2Max - skill2Min + 1)) + skill2Min;
            }
            else
            {
                n = Rnd(n);
                if (n % 2 == 1)
                {
                    n = Rnd(n);
                    m = Rnd(m);
                    point2 = (n ^ m) % skill2Max + 1;
                }
                else
                {
                    n = Rnd(n);
                    m = Rnd(m);
                    point2 = skill2Min + (n ^ m) % (-skill2Min);
                }
            }
            if (point2 < 0)
                return false;
            if (skill1Name == skill2Name)
            {
                skill2Min = skill2Max = point2 = 0;
                skill2Name = GameData.Abilities.Count;
            }
        }

        int slotTable = (int)Math.Floor(point1 * 10.0 / skill1Max + (point2 > 0 ? point2 * 10.0 / skill2Max : 0));
        n = Rnd(n);
        int slotRoll;
        if ((n & 128) != 0)
        {
            n = Rnd(n);
            slotRoll = n % 100;
        }
        else
        {
            m = Rnd(m);
            slotRoll = m % 100;
        }

        int numSlots = GetNumSlots(charmType, slotTable, slotRoll);
        if (numSlots < 0 || numSlots >= charms.Length)
            return false;

        var list = charms[numSlots];
        foreach (uint hash in list)
        {
            int p1 = (int)(hash >> 16);
            int p2 = (int)(hash & 0xFFFF);
            if (p1 >= point1 && p2 >= point2)
                return false;
        }
        list.Add(((uint)point1 << 16) | (uint)point2);
        return numSlots == Math.Min(3, charmType + 1) && slotTable == 20;
    }

    private static bool CanFindTwoSkillCharm(Charm charm)
    {
        if (charm.Abilities.Count < 2)
            return false;
        int start = charm.NumSlots == 3 ? 2 : 1;
        var skill1Index = new int[NumCharmTypes];
        var skill2Index = new int[NumCharmTypes];
        for (int charmType = start; charmType < NumCharmTypes; charmType++)
        {
            skill1Index[charmType] = -1;
            skill2Index[charmType] = -1;
            bool t1Tight = false;
            for (int i = 0; i < Skill1Table[charmType].Length; i += 3)
            {
                if (Skill1Table[charmType][i] == charm.Abilities[0].Ability.StaticIndex)
                {
                    if (charm.Abilities[0].Amount <= Skill1Table[charmType][i + 2])
                        skill1Index[charmType] = i;
                    t1Tight = charm.Abilities[0].Amount == Skill1Table[charmType][i + 2];
                    break;
                }
            }
            if (skill1Index[charmType] == -1 || Skill2Table[charmType] is null)
                continue;

            bool t2Tight = false;
            var table2 = Skill2Table[charmType]!;
            for (int i = 0; i < table2.Length; i += 3)
            {
                if ((byte)table2[i] == charm.Abilities[1].Ability.StaticIndex)
                {
                    if (charm.Abilities[1].Amount <= table2[i + 2])
                        skill2Index[charmType] = i;
                    t2Tight = charm.Abilities[1].Amount == table2[i + 2];
                    break;
                }
            }
            if (skill2Index[charmType] == -1)
                continue;
            if (charm.NumSlots == 0)
                return true;
            if (!t1Tight && !t2Tight)
                return true;
        }

        for (int charmType = start; charmType < NumCharmTypes; charmType++)
        {
            if (skill1Index[charmType] < 0 || skill2Index[charmType] < 0 || Skill2Table[charmType] is null)
                continue;
            int num1 = Skill1Table[charmType].Length / 3;
            int num2 = Skill2Table[charmType]!.Length / 3;
            for (int n = skill1Index[charmType] / 3; n < 65363; n += num1)
            {
                for (int m = skill2Index[charmType] / 3; m < 65363; m += num2)
                {
                    int initm = ReverseRnd(ReverseRnd(m == 0 ? num2 : m));
                    if (CanGenerateTwoSkillCharm(charmType, n, initm, charm))
                        return true;
                }
            }
        }
        return false;
    }

    private static bool CanGenerateTwoSkillCharm(int charmType, int n, int m, Charm charm)
    {
        var skill1 = Skill1Table[charmType];
        var skill2 = Skill2Table[charmType]!;
        int num1 = skill1.Length / 3;
        int num2 = skill2.Length / 3;
        int skill1Index = n % num1;
        int skill1Name = skill1[skill1Index * 3];
        int skill1Min = skill1[skill1Index * 3 + 1];
        int skill1Max = skill1[skill1Index * 3 + 2];
        n = Rnd(n);
        int point1 = skill1Min + (n ^ m) % (skill1Max - skill1Min + 1);
        if (point1 < charm.Abilities[0].Amount)
            return false;

        n = Rnd(n);
        m = Rnd(m);
        int point2 = 0;
        int skill2Max = 0;
        if ((n ^ m) % 100 >= Skill2Chance[charmType])
        {
            m = Rnd(m);
            int skill2Index = m % num2;
            int skill2Name = (byte)skill2[skill2Index * 3];
            int skill2Min = skill2[skill2Index * 3 + 1];
            skill2Max = skill2[skill2Index * 3 + 2];
            if (skill2Min > 0)
            {
                n = Rnd(n);
                m = Rnd(m);
                point2 = ((n ^ m) % (skill2Max - skill2Min + 1)) + skill2Min;
            }
            else
            {
                n = Rnd(n);
                if (n % 2 == 1)
                {
                    n = Rnd(n);
                    m = Rnd(m);
                    point2 = (n ^ m) % skill2Max + 1;
                }
                else
                {
                    n = Rnd(n);
                    m = Rnd(m);
                    point2 = skill2Min + (n ^ m) % (-skill2Min);
                }
            }
            if (skill1Name == skill2Name || point2 < charm.Abilities[1].Amount)
                return false;
        }
        else
        {
            return false;
        }

        int slotTable = (int)Math.Floor(point1 * 10.0 / skill1Max + (point2 > 0 ? point2 * 10.0 / skill2Max : 0));
        n = Rnd(n);
        int slotRoll;
        if ((n & 128) != 0)
        {
            n = Rnd(n);
            slotRoll = n % 100;
        }
        else
        {
            m = Rnd(m);
            slotRoll = m % 100;
        }
        int numSlots = GetNumSlots(charmType, slotTable, slotRoll);
        return numSlots >= charm.NumSlots;
    }

    private static string? CanGenerateCharm2(int charmType, int n, int m, Charm charm)
    {
        var skill1 = Skill1Table[charmType];
        var skill2 = Skill2Table[charmType];
        if (skill2 is null)
            return null;
        int num1 = skill1.Length / 3;
        int num2 = skill2.Length / 3;
        int skill1Index = n % num1;
        int skill1Name = skill1[skill1Index * 3];
        int skill1Min = skill1[skill1Index * 3 + 1];
        int skill1Max = skill1[skill1Index * 3 + 2];
        n = Rnd(n);
        int point1 = skill1Min + (n ^ m) % (skill1Max - skill1Min + 1);
        if (point1 < charm.Abilities[0].Amount)
            return null;

        n = Rnd(n);
        m = Rnd(m);
        int point2 = 0, skill2Name = 0, skill2Max = 1;
        if ((n ^ m) % 100 >= Skill2Chance[charmType])
        {
            m = Rnd(m);
            int skill2Index = m % num2;
            skill2Name = (byte)skill2[skill2Index * 3];
            int skill2Min = skill2[skill2Index * 3 + 1];
            skill2Max = skill2[skill2Index * 3 + 2];
            if (skill2Min > 0)
            {
                n = Rnd(n);
                m = Rnd(m);
                point2 = ((n ^ m) % (skill2Max - skill2Min + 1)) + skill2Min;
            }
            else
            {
                n = Rnd(n);
                if (n % 2 == 1)
                {
                    n = Rnd(n);
                    m = Rnd(m);
                    point2 = (n ^ m) % skill2Max + 1;
                }
                else
                {
                    n = Rnd(n);
                    m = Rnd(m);
                    point2 = skill2Min + (n ^ m) % (-skill2Min);
                }
            }
            if (skill1Name == skill2Name || point2 < charm.Abilities[1].Amount)
                return null;
        }
        else
        {
            return null;
        }

        int slotTable = (int)Math.Floor(point1 * 10.0 / skill1Max + (point2 > 0 ? point2 * 10.0 / skill2Max : 0));
        n = Rnd(n);
        int slotRoll;
        if ((n & 128) != 0)
        {
            n = Rnd(n);
            slotRoll = n % 100;
        }
        else
        {
            m = Rnd(m);
            slotRoll = m % 100;
        }
        int numSlots = GetNumSlots(charmType, slotTable, slotRoll);
        if (numSlots < charm.NumSlots)
            return null;

        var generated = new Charm(numSlots);
        generated.Abilities.Add(new AbilityPair { Ability = GameData.Abilities[skill1Name], Amount = point1 });
        generated.Abilities.Add(new AbilityPair { Ability = GameData.Abilities[skill2Name], Amount = point2 });
        return generated.GetName();
    }

    private static int FindSkillIndex(byte[] table, int abilityIndex, int amount, bool signed)
    {
        for (int i = 0; i < table.Length; i += 3)
        {
            if (table[i] == abilityIndex && table[i + 2] >= amount)
                return i;
        }
        return table.Length;
    }

    private static int FindSkillIndexSigned(sbyte[] table, int abilityIndex, int amount)
    {
        for (int i = 0; i < table.Length; i += 3)
        {
            if ((byte)table[i] == abilityIndex && table[i + 2] >= amount)
                return i;
        }
        return table.Length;
    }

    private static bool IsAutoGuardCharm(Charm charm) =>
        charm.NumSlots == 0 && charm.Abilities.Count == 1 && charm.Abilities[0].Amount == 10 && charm.Abilities[0].Ability == GameData.AutoGuard;

    private static bool IsRiderInfectionCharm(Charm charm) =>
        charm.NumSlots == 0 && charm.Abilities.Count == 2 &&
        ((charm.Abilities[0].Amount == 10 && charm.Abilities[0].Ability == GameData.Rider && charm.Abilities[1].Amount == 2 && charm.Abilities[1].Ability == GameData.InfectionRes) ||
         (charm.Abilities[1].Amount == 10 && charm.Abilities[1].Ability == GameData.Rider && charm.Abilities[0].Amount == 2 && charm.Abilities[0].Ability == GameData.InfectionRes));
}
