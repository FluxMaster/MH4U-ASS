namespace Mh4uAss.Core;

/// <summary>
/// Loads and holds the original Athena ASS data files. Names in the base files
/// are Japanese; language packs replace the displayed names.
/// </summary>
public static class GameData
{
    public static string DataRoot { get; private set; } = "";
    public static StringTable Strings { get; } = new();
    public static List<Material> Materials { get; } = [];
    public static Dictionary<string, Material> MaterialMap { get; } = new(StringComparer.Ordinal);
    public static List<SkillTag> Tags { get; } = [];
    public static List<Ability> Abilities { get; } = [];
    public static List<Ability> OrderedAbilities { get; } = [];
    public static Dictionary<string, Ability> AbilityMap { get; } = new(StringComparer.Ordinal);
    public static Dictionary<string, Ability> CharmAbilityMap { get; } = new(StringComparer.Ordinal);
    public static List<Ability?> SaveDataAbilities { get; } = [];
    public static List<Skill> Skills { get; } = [];
    public static List<Skill> OrderedSkills { get; } = [];
    public static Dictionary<string, Skill> SkillMap { get; } = new(StringComparer.Ordinal);
    public static Dictionary<Skill, Skill[]> CompoundSkills { get; } = [];
    public static List<Armor>[] Armors { get; private set; } = [[], [], [], [], []];
    public static List<Decoration> Decorations { get; } = [];
    public static Dictionary<Ability, List<Decoration>> DecorationsByAbility { get; } = [];
    public static Dictionary<string, Decoration> DecorationMap { get; } = new(StringComparer.Ordinal);
    public static Dictionary<string, int> FamilyMap { get; } = new(StringComparer.Ordinal);
    public static List<List<Armor>> Families { get; } = [];
    public static int FamilyCount { get; private set; }

    public static Ability? TorsoInc { get; private set; }
    public static Ability? AutoGuard { get; private set; }
    public static Ability? FireRes { get; private set; }
    public static Ability? WaterRes { get; private set; }
    public static Ability? ThunderRes { get; private set; }
    public static Ability? IceRes { get; private set; }
    public static Ability? DragonRes { get; private set; }
    public static Ability? Defence { get; private set; }
    public static Ability? Rider { get; private set; }
    public static Ability? InfectionRes { get; private set; }
    public static Ability? Sense { get; private set; }
    public static string TorsoIncDescription { get; private set; } = "";

    public static bool IsLoaded { get; private set; }

    public static void Load(string? dataRoot = null)
    {
        DataRoot = dataRoot ?? TextUtil.FindDataRoot();
        Reset();

        LoadMaterials(Path.Combine(DataRoot, "components.txt"));
        LoadTags(Path.Combine(DataRoot, "tags.txt"));
        LoadSkills(Path.Combine(DataRoot, "skills.txt"));
        LoadCompound(Path.Combine(DataRoot, "compound_skills.txt"));
        LoadSaveDataSkills(Path.Combine(DataRoot, "savedata_format.txt"));
        LoadArmor(Path.Combine(DataRoot, "head.txt"), ArmorSlot.Head);
        LoadArmor(Path.Combine(DataRoot, "body.txt"), ArmorSlot.Body);
        LoadArmor(Path.Combine(DataRoot, "arms.txt"), ArmorSlot.Arms);
        LoadArmor(Path.Combine(DataRoot, "waist.txt"), ArmorSlot.Waist);
        LoadArmor(Path.Combine(DataRoot, "legs.txt"), ArmorSlot.Legs);
        LoadDecorations(Path.Combine(DataRoot, "decorations.txt"));
        CharmDatabase.GenerateCharmTable(DataRoot);
        IsLoaded = true;
    }

    public static IReadOnlyList<string> AvailableLanguages()
    {
        string dir = Path.Combine(DataRoot, "Languages");
        if (!Directory.Exists(dir))
            return [];
        return Directory.GetDirectories(dir).Select(Path.GetFileName).Where(n => n is not null).Cast<string>().OrderBy(n => n).ToList();
    }

    public static void LoadLanguage(string language)
    {
        Strings.Load(DataRoot, language);
        string dir = Path.Combine(DataRoot, "Languages", language);

        var tagNames = TextUtil.ReadLanguageLines(Path.Combine(dir, "tags.txt"));
        for (int i = 0; i < Tags.Count && i < tagNames.Count; i++)
            Tags[i].Name = tagNames[i];

        var componentNames = TextUtil.ReadLanguageLines(Path.Combine(dir, "components.txt"));
        MaterialMap.Clear();
        for (int i = 0; i < Materials.Count && i < componentNames.Count; i++)
        {
            Materials[i].Name = componentNames[i];
            MaterialMap[Materials[i].Name] = Materials[i];
        }

        LoadArmorLanguage(Path.Combine(dir, "head.txt"), ArmorSlot.Head);
        LoadArmorLanguage(Path.Combine(dir, "body.txt"), ArmorSlot.Body);
        LoadArmorLanguage(Path.Combine(dir, "arms.txt"), ArmorSlot.Arms);
        LoadArmorLanguage(Path.Combine(dir, "waist.txt"), ArmorSlot.Waist);
        LoadArmorLanguage(Path.Combine(dir, "legs.txt"), ArmorSlot.Legs);

        var decoNames = TextUtil.ReadLanguageLines(Path.Combine(dir, "decorations.txt"));
        DecorationMap.Clear();
        for (int i = 0; i < Decorations.Count && i < decoNames.Count; i++)
        {
            Decorations[i].Name = decoNames[i];
            DecorationMap[Decorations[i].Name] = Decorations[i];
        }

        var skillLines = TextUtil.ReadLanguageLines(Path.Combine(dir, "skills.txt"));
        AbilityMap.Clear();
        SkillMap.Clear();
        int cursor = 0;
        for (int i = 0; i < Abilities.Count && cursor < skillLines.Count; i++, cursor++)
        {
            Abilities[i].Name = skillLines[cursor];
            AbilityMap[Abilities[i].Name] = Abilities[i];
        }
        for (int i = 0; i < Skills.Count && cursor < skillLines.Count; i++, cursor++)
        {
            Skills[i].Name = skillLines[cursor];
            SkillMap[Skills[i].Name] = Skills[i];
        }

        LoadDescriptions(Path.Combine(dir, "skill_descriptions.txt"));
        UpdateOrdering();

        foreach (var list in ExcavatedGear.Armor)
        {
            for (int i = 0; i < list.Count; i++)
                SetRelicName(list[i], list[i].Abilities[0], i);
        }
    }

    public static Ability? FindAbility(string? name) =>
        name is not null && AbilityMap.TryGetValue(name, out var ability) ? ability : null;

    public static Ability? FindCharmAbility(string? name) =>
        name is not null && CharmAbilityMap.TryGetValue(name, out var ability) ? ability : null;

    public static Skill? FindSkill(string? name) =>
        name is not null && SkillMap.TryGetValue(name, out var skill) ? skill : null;

    public static Decoration? FindDecoration(string? name) =>
        name is not null && DecorationMap.TryGetValue(name, out var deco) ? deco : null;

    public static Decoration? FindDecorationFromString(string line)
    {
        int plus = line.IndexOf('+');
        if (plus < 0 || plus + 1 >= line.Length || !char.IsDigit(line[plus + 1]))
            return null;
        int points = line[plus + 1] - '0';
        Ability? best = null;
        foreach (var ability in Abilities)
        {
            if (line.Contains(ability.Name, StringComparison.Ordinal) &&
                (best is null || best.Name.Length < ability.Name.Length))
                best = ability;
        }
        if (best is null)
            return null;
        foreach (var deco in Decorations)
        {
            if (deco.Abilities.Count > 0 && deco.Abilities[0].Ability == best && deco.Abilities[0].Amount == points)
                return deco;
        }
        return null;
    }

    public static Material? FindMaterial(string name)
    {
        name = name.Trim();
        return MaterialMap.TryGetValue(name, out var material) ? material : null;
    }

    public static SkillTag? FindTag(string name) => Tags.FirstOrDefault(t => t.Name == name || t.JapaneseName == name);

    public static bool CompoundSkillOverrides(Skill compound, Skill other)
    {
        if (!CompoundSkills.TryGetValue(compound, out var subskills))
            return false;
        foreach (var skill in subskills)
        {
            if (skill.Ability == other.Ability && skill.PointsRequired >= other.PointsRequired)
                return true;
        }
        return false;
    }

    public static void FindRelatedSkills(IReadOnlyList<Skill?> selectedSkills)
    {
        foreach (var ability in Abilities)
            ability.Related = false;

        var selected = new List<Ability>();
        var counts = new int[Abilities.Count];
        foreach (var skill in selectedSkills)
        {
            if (skill is null)
                continue;
            counts[skill.Ability.StaticIndex] = 100;
            selected.Add(skill.Ability);
        }

        foreach (var list in Armors)
        {
            foreach (var armor in list)
            {
                if (!armor.ContainsAnyAbility(selected))
                    continue;
                foreach (var pair in armor.Abilities)
                {
                    if (pair.Amount > 0)
                        counts[pair.Ability.StaticIndex]++;
                }
            }
        }

        for (int i = 0; i < counts.Length; i++)
        {
            if (counts[i] > 4)
                Abilities[i].Related = true;
        }
    }

    public static Decoration? GetBestDecoration(Ability ability, int maxSlots, int hr, int elderStar)
    {
        if (!DecorationsByAbility.TryGetValue(ability, out var list))
            return null;

        Decoration? best = null;
        var relevant = new List<Ability> { ability };
        foreach (var deco in list)
        {
            if ((deco.Hr > hr && deco.ElderStar > elderStar) || deco.SlotsRequired > maxSlots)
                continue;
            foreach (var pair in deco.Abilities)
            {
                if (pair.Amount > 0 && pair.Ability == ability)
                {
                    if (best is null || deco.IsBetterThan(best, relevant))
                        best = deco;
                }
            }
        }
        return best;
    }

    public static Decoration? GetBestDecoration(Ability ability, int maxSlots, List<Decoration>[] relevantMap)
    {
        for (int i = maxSlots; i >= 0; i--)
        {
            if (i >= relevantMap.Length)
                continue;
            foreach (var deco in relevantMap[i])
            {
                if (deco.Abilities[0].Ability == ability)
                    return deco;
            }
        }
        return null;
    }

    public static void RecheckEfficientDecorations(Query query)
    {
        foreach (var ability in Abilities)
            ability.Efficient = false;

        foreach (var deco in Decorations)
        {
            if ((deco.Hr > query.Hr && deco.ElderStar > query.ElderStar) || (deco.IsEvent && !query.AllowEvent))
                continue;
            if (deco.SlotsRequired == 1 && deco.Abilities.Count == 1 && deco.Abilities[0].Amount == 2)
                deco.Abilities[0].Ability.Efficient = true;
        }
    }

    private static void Reset()
    {
        Materials.Clear();
        MaterialMap.Clear();
        Tags.Clear();
        Abilities.Clear();
        OrderedAbilities.Clear();
        AbilityMap.Clear();
        CharmAbilityMap.Clear();
        SaveDataAbilities.Clear();
        Skills.Clear();
        OrderedSkills.Clear();
        SkillMap.Clear();
        CompoundSkills.Clear();
        Armors = [[], [], [], [], []];
        Decorations.Clear();
        DecorationsByAbility.Clear();
        DecorationMap.Clear();
        FamilyMap.Clear();
        Families.Clear();
        FamilyCount = 0;
        TorsoInc = AutoGuard = FireRes = WaterRes = ThunderRes = IceRes = DragonRes = Defence = Rider = InfectionRes = Sense = null;
        TorsoIncDescription = "";
        IsLoaded = false;
    }

    private static void LoadMaterials(string path)
    {
        foreach (string raw in File.ReadLines(path, System.Text.Encoding.UTF8))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0)
                continue;
            var split = TextUtil.SplitCsv(line);
            var material = new Material { Name = split[0], JapaneseName = split[0] };
            for (int i = 1; i < split.Count; i++)
            {
                if (split[i] == "Event")
                    material.EventOnly = true;
                else if (split[i] == "jEvent")
                {
                    material.EventOnly = true;
                    material.JapaneseOnly = true;
                }
                else if (split[i] == "Arena")
                    material.Arena = true;
                else if (split[i] != "")
                    material.Difficulty = int.Parse(split[i]);
            }
            Materials.Add(material);
        }

        foreach (var material in Materials)
            MaterialMap[material.Name] = material;
    }

    private static void LoadTags(string path)
    {
        Tags.Add(new SkillTag { Name = "All", JapaneseName = "All" });
        Tags.Add(new SkillTag { Name = "Misc", JapaneseName = "Misc" });
        Tags.Add(new SkillTag { Name = "Related", JapaneseName = "Related" });
        foreach (string raw in File.ReadLines(path, System.Text.Encoding.UTF8))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0)
                continue;
            Tags.Add(new SkillTag
            {
                Name = line,
                JapaneseName = line,
                DisableGunner = line == "Blademaster",
                DisableBlademaster = line == "Bow/Gunner"
            });
        }
    }

    private static void LoadSkills(string path)
    {
        foreach (string line in TextUtil.ReadDataLines(path))
        {
            var split = TextUtil.SplitCsv(line);
            if (split.Count < 2)
                continue;

            if (split[1] == "")
            {
                TorsoInc = new Ability
                {
                    Name = split[0],
                    JapaneseName = split[0],
                    StaticIndex = Abilities.Count,
                    Order = Abilities.Count
                };
                Abilities.Add(TorsoInc);
                AbilityMap[TorsoInc.Name] = TorsoInc;
                continue;
            }

            var skill = new Skill
            {
                Name = split[0],
                JapaneseName = split[0],
                PointsRequired = int.Parse(split[2]),
                Ability = FindAbility(split[1])!
            };

            if (skill.Ability is null)
            {
                var ability = new Ability
                {
                    Name = split[1],
                    JapaneseName = split[1],
                    StaticIndex = Abilities.Count,
                    Order = Abilities.Count
                };

                if (ability.JapaneseName == "自動防御") AutoGuard = ability;
                if (ability.JapaneseName == "防御") Defence = ability;
                if (ability.JapaneseName == "火耐性") FireRes = ability;
                if (ability.JapaneseName == "水耐性") WaterRes = ability;
                if (ability.JapaneseName == "雷耐性") ThunderRes = ability;
                if (ability.JapaneseName == "氷耐性") IceRes = ability;
                if (ability.JapaneseName == "龍耐性") DragonRes = ability;
                if (ability.JapaneseName == "乗り") Rider = ability;
                if (ability.JapaneseName == "狂撃耐性") InfectionRes = ability;
                if (ability.JapaneseName == "気配") Sense = ability;

                Abilities.Add(ability);
                AbilityMap[ability.Name] = ability;
                CharmAbilityMap[ability.Name] = ability;
                skill.Ability = ability;

                for (int i = 4; i < split.Count; i++)
                {
                    if (split[i] == "")
                        continue;
                    var tag = FindTag(split[i]);
                    if (tag is null)
                    {
                        ability.ExcavatedWeaponMax = int.Parse(split[i]);
                        if (++i < split.Count)
                        {
                            ability.ExcavatedArmorMax = int.Parse(split[i]);
                            continue;
                        }
                        throw new InvalidDataException($"Skill tag '{split[i]}' does not exist.");
                    }
                    ability.Tags.Add(tag);
                }
            }

            if (skill.Ability == Sense && skill.PointsRequired == -10)
                skill.IsTaunt = true;

            skill.Ability.Skills[skill.PointsRequired] = skill;
            if (skill.PointsRequired < 0)
                skill.Ability.HasBad = true;
            else
                skill.Ability.NumGoodSkills++;
            skill.StaticIndex = Skills.Count;
            skill.Order = Skills.Count;
            Skills.Add(skill);
            SkillMap[skill.Name] = skill;
        }

        UpdateOrdering();
        foreach (var ability in Abilities)
        {
            var best = ability.GetSkill(1000);
            if (best is not null)
                best.Best = true;
        }
    }

    private static void LoadCompound(string path)
    {
        foreach (string line in TextUtil.ReadDataLines(path))
        {
            var split = TextUtil.SplitCsv(line);
            if (split.Count < 2)
                continue;
            var compound = FindSkill(split[0]) ?? throw new InvalidDataException($"Unknown compound skill {split[0]}");
            var subskills = new Skill[split.Count - 1];
            for (int i = 1; i < split.Count; i++)
                subskills[i - 1] = FindSkill(split[i]) ?? throw new InvalidDataException($"Unknown compound subskill {split[i]}");
            CompoundSkills[compound] = subskills;
        }
    }

    private static void LoadSaveDataSkills(string path)
    {
        SaveDataAbilities.Clear();
        SaveDataAbilities.Add(null);
        if (!File.Exists(path))
            return;
        foreach (string line in TextUtil.ReadDataLines(path))
            SaveDataAbilities.Add(FindCharmAbility(line));
    }

    private static void LoadArmor(string path, ArmorSlot slot)
    {
        var armors = Armors[(int)slot];
        int numMale = 0;
        int numFemale = 0;
        foreach (string line in TextUtil.ReadDataLines(path))
        {
            var split = TextUtil.SplitCsv(line);
            while (split.Count < 33)
                split.Add("");

            var armor = new Armor
            {
                Name = split[0],
                JapaneseName = split[0],
                Gender = split[1] == "1" ? Gender.Male : split[1] == "2" ? Gender.Female : Gender.Both,
                Type = split[2] == "1" ? HunterType.Blademaster : split[2] == "2" ? HunterType.Gunner : HunterType.Both,
                Rarity = int.Parse(split[3]),
                NumSlots = split[4] == "" ? 0 : int.Parse(split[4]),
                Hr = int.Parse(split[5]),
                ElderStar = int.Parse(split[6]),
                Defence = int.Parse(split[7]),
                MaxDefence = int.Parse(split[8]),
                FireRes = int.Parse(split[9]),
                WaterRes = int.Parse(split[10]),
                ThunderRes = int.Parse(split[11]),
                IceRes = int.Parse(split[12]),
                DragonRes = int.Parse(split[13])
            };

            for (int i = 1; i <= 4; i++)
            {
                string name = split[i * 2 + 22];
                if (name.StartsWith("※闘技大会") || name.StartsWith("※Ｇ級闘技大会"))
                    armor.Arena = true;
                if (name.StartsWith("※イベントクエスト"))
                    armor.IsEvent = true;
                if (name != "" && !name.StartsWith("※"))
                {
                    var material = FindMaterial(name);
                    if (material is not null)
                    {
                        int amount = int.Parse(split[i * 2 + 23]);
                        armor.Components.Add(new MaterialComponent { Material = material, Amount = amount });
                        armor.IsEvent |= material.EventOnly;
                        armor.JapaneseOnly |= material.JapaneseOnly;
                        armor.Arena |= material.Arena;
                        armor.Difficulty += material.Difficulty * amount;
                    }
                }
            }

            for (int i = 0; i < 5; i++)
            {
                int index = 14 + i * 2;
                if (split[index] == "")
                    continue;
                var ability = FindAbility(split[index]) ?? throw new InvalidDataException($"Unknown ability {split[index]} in {path}");
                int amount = split[index + 1] == "" ? 0 : int.Parse(split[index + 1]);
                armor.Abilities.Add(new AbilityPair { Ability = ability, Amount = amount });
                if (ability == TorsoInc)
                    armor.TorsoInc = true;
            }

            if (split.Count > 33 && split[33] == "jEvent")
                armor.JapaneseOnly = true;

            armor.JapaneseGendersOnly = armor.Components.Count > 0 && armor.Components[0].Material.JapaneseName == "モジュール機能";
            armor.NonJapanese = armor.Components.Count > 0 && armor.Components[0].Material.JapaneseName == "女神の抱擁";

            if (armor.Gender == Gender.Male && !armor.JapaneseGendersOnly)
            {
                armor.MaleImage = ++numMale;
                armor.FemaleImage = 0;
            }
            else if (armor.Gender == Gender.Female && !armor.JapaneseGendersOnly)
            {
                armor.FemaleImage = ++numFemale;
                armor.MaleImage = 0;
            }
            else
            {
                armor.MaleImage = ++numMale;
                armor.FemaleImage = ++numFemale;
            }

            armor.Chakra = armor.Abilities.Count == 0 && armor.NumSlots == 3;
            armor.GunnerDefence = armors.Count > 0 && armor.MaxDefence < armors[^1].MaxDefence && SameComponents(armor, armors[^1]);
            armor.Family = GetFamily(armor);
            armor.Index = armors.Count;
            armors.Add(armor);
        }
    }

    private static void LoadDecorations(string path)
    {
        foreach (string raw in File.ReadLines(path, System.Text.Encoding.UTF8))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0 || line[0] == '#')
                continue;
            var split = TextUtil.SplitCsv(line);
            while (split.Count < 25)
                split.Add("");

            var deco = new Decoration
            {
                Name = split[0],
                JapaneseName = split[0],
                Rarity = int.Parse(split[1]),
                SlotsRequired = int.Parse(split[2]),
                Hr = int.Parse(split[3]),
                ElderStar = int.Parse(split[4])
            };

            for (int i = 0; i < 2; i++)
            {
                if (split[5 + i * 2] == "")
                    continue;
                var ability = FindAbility(split[5 + i * 2]) ?? throw new InvalidDataException($"Unknown decoration ability {split[5 + i * 2]}");
                var pair = new AbilityPair { Ability = ability, Amount = int.Parse(split[6 + i * 2]) };
                deco.Abilities.Add(pair);
                if (pair.Amount > 0)
                {
                    ability.HasDecorations = true;
                    if (deco.SlotsRequired == 1)
                        ability.HasOneSlotDecorations = true;
                }
            }

            for (int i = 0; i < 4; i++)
            {
                string name = split[9 + i * 2];
                if (name != "")
                {
                    var material = FindMaterial(name);
                    if (material is not null)
                    {
                        deco.Components.Add(new MaterialComponent { Material = material, Amount = int.Parse(split[10 + i * 2]) });
                        deco.IsEvent |= material.EventOnly;
                        deco.Difficulty += material.Difficulty;
                    }
                }
                if (split[17 + i * 2] != "" && !split[7 + i * 2].StartsWith("※"))
                {
                    var material = FindMaterial(split[17 + i * 2]);
                    if (material is not null)
                        deco.Components2.Add(new MaterialComponent { Material = material, Amount = int.Parse(split[18 + i * 2]) });
                }
            }

            deco.Index = Decorations.Count;
            Decorations.Add(deco);
            if (!DecorationsByAbility.ContainsKey(deco.Abilities[0].Ability))
                DecorationsByAbility[deco.Abilities[0].Ability] = [];
            DecorationsByAbility[deco.Abilities[0].Ability].Add(deco);
            DecorationMap[deco.Name] = deco;
        }
    }

    private static void LoadArmorLanguage(string path, ArmorSlot slot)
    {
        var names = File.ReadAllLines(path, System.Text.Encoding.UTF8);
        var armors = Armors[(int)slot];
        int cursor = 0;
        for (int i = 0; i < armors.Count; i++)
        {
            while (cursor < names.Length && (names[cursor].Length == 0 || names[cursor][0] == '#'))
                cursor++;
            if (cursor >= names.Length)
                break;
            armors[i].Name = names[cursor++];
        }
    }

    private static void LoadDescriptions(string path)
    {
        var lines = File.ReadAllLines(path, System.Text.Encoding.UTF8);
        if (lines.Length == 0)
            return;
        TorsoIncDescription = lines[0];
        for (int i = 0; i < Skills.Count && i + 1 < lines.Length; i++)
            Skills[i].Description = lines[i + 1];
    }

    private static void UpdateOrdering()
    {
        OrderedAbilities.Clear();
        OrderedAbilities.AddRange(Abilities);
        OrderedAbilities.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCulture));
        for (int i = 0; i < OrderedAbilities.Count; i++)
            OrderedAbilities[i].Order = i;

        OrderedSkills.Clear();
        OrderedSkills.AddRange(Skills);
        OrderedSkills.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCulture));
        for (int i = 0; i < OrderedSkills.Count; i++)
            OrderedSkills[i].Order = i;
    }

    private static bool SameComponents(Armor a, Armor b)
    {
        if (a.Components.Count != b.Components.Count)
            return false;
        for (int i = 0; i < a.Components.Count; i++)
        {
            if (a.Components[i].Amount != b.Components[i].Amount || a.Components[i].Material != b.Components[i].Material)
                return false;
        }
        return true;
    }

    private static string Prefix3(string value) => value.Length < 3 ? value[..Math.Min(2, value.Length)] : value[..3];

    private static int GetFamily(Armor armor)
    {
        string tag = (armor.IsEvent && armor.Components.Count > 0)
            ? Prefix3(armor.Components[0].Material.JapaneseName)
            : Prefix3(armor.JapaneseName);
        if (tag == "武装へ")
            tag = "モンハ";

        if (armor.JapaneseName.StartsWith("EX") || armor.JapaneseName.StartsWith("GX"))
            tag = armor.JapaneseName.Length >= 4 ? armor.JapaneseName[..4] : armor.JapaneseName;
        else if (armor.JapaneseName.StartsWith("ゴア") && armor.Components.Count > 1)
            tag = Prefix3(armor.Components[1].Material.JapaneseName);
        else if ((armor.JapaneseName.StartsWith("ゴグ") ||
                  armor.JapaneseName.StartsWith("マゴグ") ||
                  armor.JapaneseName.StartsWith("忍の") ||
                  armor.JapaneseName.StartsWith("凛【") ||
                  armor.JapaneseName.StartsWith("艶【")) && armor.Components.Count > 0)
            tag = Prefix3(armor.Components[0].Material.JapaneseName);

        if (FamilyMap.TryGetValue(tag, out int existing))
        {
            Families[existing].Add(armor);
            return existing;
        }

        FamilyMap[tag] = FamilyCount;
        Families.Add([armor]);
        return FamilyCount++;
    }

    public static void SetRelicName(Armor armor, AbilityPair pair, int slot)
    {
        string[] names =
        [
            Strings.Get(StringId.Helm),
            Strings.Get(StringId.Torso),
            Strings.Get(StringId.Arms),
            Strings.Get(StringId.Waist),
            Strings.Get(StringId.Legs)
        ];
        armor.Name = $"{TextUtil.StripAmpersands(names[slot])}: +{pair.Amount} {pair.Ability.Name}";
    }
}
