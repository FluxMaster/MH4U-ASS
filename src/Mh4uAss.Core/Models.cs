namespace Mh4uAss.Core;

public enum HunterType
{
    Blademaster = 1,
    Gunner = 2,
    Both = 3
}

public enum Gender
{
    Male = 4,
    Female = 5,
    Both = 6
}

public enum ArmorSlot
{
    Head = 0,
    Body = 1,
    Arms = 2,
    Waist = 3,
    Legs = 4
}

public enum CharmSearchMode
{
    None = 0,
    MyCharms = 1,
    Slotted = 2,
    OneSkill = 3,
    TwoSkill = 4
}

public sealed class Material
{
    public string Name { get; set; } = "";
    public string JapaneseName { get; set; } = "";
    public bool EventOnly { get; set; }
    public bool JapaneseOnly { get; set; }
    public bool Arena { get; set; }
    public int Difficulty { get; set; }
}

public sealed class MaterialComponent
{
    public required Material Material { get; init; }
    public int Amount { get; init; }
}

public sealed class SkillTag
{
    public string Name { get; set; } = "";
    public string JapaneseName { get; set; } = "";
    public bool DisableGunner { get; init; }
    public bool DisableBlademaster { get; init; }
}

public sealed class Ability
{
    public string Name { get; set; } = "";
    public string JapaneseName { get; set; } = "";
    public List<SkillTag> Tags { get; } = [];
    public bool Relevant { get; set; }
    public bool Related { get; set; }
    public bool Efficient { get; set; }
    public bool HasBad { get; set; }
    public bool HasDecorations { get; set; }
    public bool HasOneSlotDecorations { get; set; }
    public int StaticIndex { get; set; }
    public int Order { get; set; }
    public int ExcavatedWeaponMax { get; set; }
    public int ExcavatedArmorMax { get; set; }
    public int NumGoodSkills { get; set; }
    public byte[]? MaxSingleSkill { get; set; }
    public Dictionary<int, Skill> Skills { get; } = [];

    public Skill? GetSkill(int amount)
    {
        if (amount == 0)
            return null;

        int best = 0;
        if (amount > 0)
        {
            foreach (int key in Skills.Keys)
            {
                if (key <= amount && key > best)
                    best = key;
            }
        }
        else
        {
            foreach (int key in Skills.Keys)
            {
                if (key >= amount && key < best)
                    best = key;
            }
        }

        return best == 0 ? null : Skills[best];
    }

    public Skill? GetWorstGoodSkill()
    {
        Skill? best = null;
        foreach (var pair in Skills)
        {
            if (pair.Key <= 0)
                continue;
            if (best is null || pair.Key < best.PointsRequired)
                best = pair.Value;
        }
        return best;
    }
}

public sealed class Skill
{
    public string Name { get; set; } = "";
    public string JapaneseName { get; set; } = "";
    public int PointsRequired { get; set; }
    public int Order { get; set; }
    public int StaticIndex { get; set; }
    public bool Best { get; set; }
    public bool IsTaunt { get; set; }
    public bool AutoDisabled { get; set; }
    public required Ability Ability { get; set; }
    public string Description { get; set; } = "";
}

public sealed class AbilityPair
{
    public required Ability Ability { get; init; }
    public int Amount { get; set; }

    public AbilityPair Clone() => new() { Ability = Ability, Amount = Amount };
}

public sealed class Armor
{
    public string Name { get; set; } = "";
    public string JapaneseName { get; set; } = "";
    public int Hr { get; set; }
    public int ElderStar { get; set; }
    public int NumSlots { get; set; }
    public int Defence { get; set; }
    public int MaxDefence { get; set; }
    public int Rarity { get; set; }
    public int Difficulty { get; set; }
    public int Index { get; set; }
    public int Family { get; set; }
    public int IceRes { get; set; }
    public int WaterRes { get; set; }
    public int FireRes { get; set; }
    public int ThunderRes { get; set; }
    public int DragonRes { get; set; }
    public Gender Gender { get; set; }
    public HunterType Type { get; set; }
    public bool TorsoInc { get; set; }
    public bool NoSkills { get; set; }
    public bool IsEvent { get; set; }
    public bool JapaneseOnly { get; set; }
    public bool Arena { get; set; }
    public bool Chakra { get; set; }
    public bool JapaneseGendersOnly { get; set; }
    public bool NonJapanese { get; set; }
    public bool Relic { get; set; }
    public bool GunnerDefence { get; set; }
    public Ability? Danger { get; set; }
    public List<AbilityPair> Abilities { get; } = [];
    public List<MaterialComponent> Components { get; } = [];
    public bool ForceEnable { get; set; }
    public bool ForceDisable { get; set; }
    public int MaleImage { get; set; }
    public int FemaleImage { get; set; }

    public int GetSkillAt(Ability ability)
    {
        foreach (var pair in Abilities)
        {
            if (pair.Ability == ability)
                return pair.Amount;
        }
        return 0;
    }

    public bool ContainsAnyAbility(IEnumerable<Ability> abilities)
    {
        foreach (var pair in Abilities)
        {
            if (pair.Amount > 0 && abilities.Contains(pair.Ability))
                return true;
        }
        return false;
    }

    public bool IsBetterAtNonSkills(Armor other)
    {
        if (Defence != other.Defence) return Defence > other.Defence;
        if (MaxDefence != other.MaxDefence) return MaxDefence > other.MaxDefence;
        if (FireRes != other.FireRes) return FireRes > other.FireRes;
        if (DragonRes != other.DragonRes) return DragonRes > other.DragonRes;
        if (IceRes != other.IceRes) return IceRes > other.IceRes;
        if (ThunderRes != other.ThunderRes) return ThunderRes > other.ThunderRes;
        if (WaterRes != other.WaterRes) return WaterRes > other.WaterRes;
        return Difficulty < other.Difficulty;
    }

    public bool IsBetterThan(Armor other, List<Ability> relevantAbilities, bool wantTaunt)
    {
        if (NumSlots > other.NumSlots ||
            (NumSlots == other.NumSlots && !NoSkills && other.NoSkills))
            return true;

        if ((NoSkills && other.NoSkills) || (TorsoInc && other.TorsoInc))
            return IsBetterAtNonSkills(other);

        if (TorsoInc || other.TorsoInc)
            return true;

        bool somewhatWorse = NumSlots < other.NumSlots;
        int totalPoints = 0;
        int otherTotalPoints = 0;

        foreach (var ability in relevantAbilities)
        {
            int mine = GetSkillAt(ability);
            int theirs = other.GetSkillAt(ability);
            totalPoints += mine;
            otherTotalPoints += theirs;

            if (ability.Efficient)
            {
                mine += NumSlots * 2;
                theirs += other.NumSlots * 2;
            }

            if (mine > theirs)
                return true;
            if (mine < theirs)
                somewhatWorse = true;
        }

        if (wantTaunt)
        {
            int myTaunt = GetSkillAt(GameData.Sense!);
            int otherTaunt = other.GetSkillAt(GameData.Sense!);
            if (myTaunt < otherTaunt)
                return true;
            if (myTaunt > otherTaunt)
                somewhatWorse = true;
        }

        return totalPoints > otherTotalPoints || (!somewhatWorse && IsBetterAtNonSkills(other));
    }

    public bool MatchesQuery(Query query, List<Ability> dangerSkills, int maxSlots)
    {
        if ((!query.IncludeArena && Arena) ||
            (!query.AllowEvent && IsEvent) ||
            (!query.AllowJapaneseDlc && JapaneseOnly) ||
            (query.AllowJapaneseDlc && NonJapanese) ||
            (!query.AllowGunnerHelms && GunnerDefence) ||
            (!query.AllowLowerTier && !Relic && GetTier() < GetTier(query.Hr, ElderStar)) ||
            (Type != HunterType.Both && query.HunterType != Type) ||
            (Gender != Gender.Both && Gender != query.Gender && !(JapaneseGendersOnly && !query.AllowJapaneseDlc)) ||
            (Hr > query.Hr && ElderStar > query.ElderStar))
            return false;

        if (TorsoInc || Chakra)
            return true;

        Danger = null;
        foreach (var pair in Abilities)
        {
            if (pair.Amount < 0 && dangerSkills.Contains(pair.Ability))
            {
                Danger = pair.Ability;
                break;
            }
        }

        NoSkills = true;
        bool badSkills = false;
        foreach (var pair in Abilities)
        {
            if (query.RelevantAbilities.Contains(pair.Ability))
            {
                if (pair.Amount > 0)
                {
                    NoSkills = false;
                    return true;
                }
                badSkills = true;
            }
            else if (query.WantTaunt && pair.Ability == GameData.Sense && pair.Amount < 0)
            {
                NoSkills = false;
                return true;
            }
        }

        if (NumSlots == maxSlots)
            return Danger is null && !badSkills;
        return NumSlots > maxSlots && Danger is null;
    }

    private int GetTier() => Rarity / 4;

    private static int GetTier(int hr, int elderStar) =>
        hr > 8 ? 2 : (hr > 3 || elderStar > 6) ? 1 : 0;
}

public sealed class Decoration
{
    public string Name { get; set; } = "";
    public string JapaneseName { get; set; } = "";
    public int Hr { get; set; }
    public int ElderStar { get; set; }
    public int SlotsRequired { get; set; }
    public int Rarity { get; set; }
    public int Difficulty { get; set; }
    public int Index { get; set; }
    public bool IsEvent { get; set; }
    public List<AbilityPair> Abilities { get; } = [];
    public List<MaterialComponent> Components { get; } = [];
    public List<MaterialComponent> Components2 { get; } = [];
    public bool ForceEnable { get; set; }
    public bool ForceDisable { get; set; }

    public int GetSkillAt(Ability ability)
    {
        foreach (var pair in Abilities)
        {
            if (pair.Ability == ability)
                return pair.Amount;
        }
        return 0;
    }

    public bool IsBetterThan(Decoration other, List<Ability> relevantAbilities)
    {
        if (SlotsRequired < other.SlotsRequired || Abilities[0].Ability != other.Abilities[0].Ability)
            return true;
        int a = Abilities[0].Amount * other.SlotsRequired;
        int b = other.Abilities[0].Amount * SlotsRequired;
        return a != b ? a > b : NotWorse(this, other);
    }

    private static bool NotWorse(Decoration a, Decoration b) =>
        b.Abilities.Count == 2 && (a.Abilities.Count == 1 || a.Abilities[1].Amount * b.SlotsRequired < b.Abilities[1].Amount * a.SlotsRequired);

    public bool MatchesQuery(Query query)
    {
        if ((Hr > query.Hr && ElderStar > query.ElderStar) || (IsEvent && !query.AllowEvent))
            return false;
        foreach (var skill in query.Skills)
        {
            if (skill.Ability == Abilities[0].Ability)
                return true;
        }
        return false;
    }
}

public sealed class Weapon
{
    public Ability? Ability { get; set; }
    public int AbilityAmount { get; set; }
    public int Index { get; set; }
    public int Defence { get; set; }
    public HunterType Type { get; set; }

    public string GetName() =>
        $"{GameData.Strings.Get(StringId.Weapon)}: +{AbilityAmount} {Ability?.Name}";

    public bool IsBetterThan(Weapon other, List<Ability> relevantAbilities) =>
        Ability is not null && relevantAbilities.Contains(Ability) && other.Ability == Ability && AbilityAmount > other.AbilityAmount;
}

public sealed class Charm
{
    public List<AbilityPair> Abilities { get; } = [];
    public int NumSlots { get; set; }
    public bool Custom { get; set; }
    public bool Optimal { get; set; }
    public bool Hacked { get; set; }

    public Charm() { }

    public Charm(int numSlots) => NumSlots = numSlots;

    public Charm(Charm other)
    {
        NumSlots = other.NumSlots;
        Custom = other.Custom;
        Optimal = false;
        Hacked = other.Hacked;
        foreach (var pair in other.Abilities)
            Abilities.Add(pair.Clone());
    }

    public int GetSkillPointsFor(Ability ability)
    {
        if (Abilities.Count > 0)
        {
            if (Abilities[0].Ability == ability)
                return Abilities[0].Amount;
            if (Abilities.Count > 1 && Abilities[1].Ability == ability)
                return Abilities[1].Amount;
        }
        return 0;
    }

    public bool StrictlyBetterThan(Charm other)
    {
        if (NumSlots < other.NumSlots)
            return false;

        bool better = false;
        var relevant = new List<Ability>();
        foreach (var pair in other.Abilities)
        {
            if (pair.Ability.Relevant && !relevant.Contains(pair.Ability))
                relevant.Add(pair.Ability);
        }
        foreach (var pair in Abilities)
        {
            if (pair.Ability.Relevant && !relevant.Contains(pair.Ability))
                relevant.Add(pair.Ability);
        }

        int extraSlots = NumSlots - other.NumSlots;
        foreach (var ability in relevant)
        {
            int otherAmount = other.GetSkillPointsFor(ability);
            int myAmount = GetSkillPointsFor(ability);
            if (myAmount > otherAmount)
            {
                better = true;
            }
            else if (myAmount < otherAmount)
            {
                if (ability.Efficient && extraSlots > 0)
                {
                    int extraWorth = (otherAmount - myAmount + 1) / 2;
                    if (extraWorth <= extraSlots)
                    {
                        extraSlots -= extraWorth;
                        if (myAmount + extraWorth * 2 > otherAmount)
                            better = true;
                        continue;
                    }
                }
                return false;
            }
        }

        return better || NumSlots > other.NumSlots;
    }

    public bool BasicallyTheSameAs(Charm other)
    {
        if (NumSlots != other.NumSlots)
            return false;
        var a1 = Abilities.Where(p => p.Ability.Relevant).ToList();
        var a2 = other.Abilities.Where(p => p.Ability.Relevant).ToList();
        if (a1.Count != a2.Count)
            return false;
        for (int i = 0; i < a1.Count; i++)
        {
            if (a1[i].Ability != a2[i].Ability || a1[i].Amount != a2[i].Amount)
                return false;
        }
        return true;
    }

    public bool SameAs(Charm other)
    {
        if (NumSlots != other.NumSlots || Abilities.Count != other.Abilities.Count)
            return false;
        for (int i = 0; i < Abilities.Count; i++)
        {
            if (Abilities[i].Ability != other.Abilities[i].Ability || Abilities[i].Amount != other.Abilities[i].Amount)
                return false;
        }
        return true;
    }

    public string GetName()
    {
        var sb = new System.Text.StringBuilder();
        if (Abilities.Count > 0)
        {
            sb.Append('+').Append(Abilities[0].Amount).Append(' ').Append(Abilities[0].Ability.Name);
            if (Abilities.Count > 1)
            {
                sb.Append(Abilities[1].Amount > 0 ? ", +" : ", ").Append(Abilities[1].Amount).Append(' ').Append(Abilities[1].Ability.Name).Append(' ');
            }
            else
            {
                sb.Append(' ');
            }
        }
        sb.Append(TextUtil.SlotString(NumSlots));
        return sb.ToString();
    }

    public static void AddToOptimalList(List<Charm> list, Charm newCharm)
    {
        for (int i = 0; i < list.Count; i++)
        {
            Charm current = list[i];
            if (newCharm.StrictlyBetterThan(current))
                list.RemoveAt(i--);
            else if (current.StrictlyBetterThan(newCharm) || current.BasicallyTheSameAs(newCharm))
                return;
        }
        list.Add(newCharm);
    }
}

public sealed class Query
{
    public List<Skill> Skills { get; } = [];
    public HunterType HunterType { get; set; } = HunterType.Blademaster;
    public Gender Gender { get; set; } = Gender.Male;
    public int Hr { get; set; } = 12;
    public int ElderStar { get; set; } = 10;
    public int WeaponSlotsAllowed { get; set; }
    public bool IncludeArena { get; set; }
    public bool AllowBad { get; set; }
    public bool AllowEvent { get; set; } = true;
    public bool AllowLowerTier { get; set; } = true;
    public bool AllowJapaneseDlc { get; set; }
    public bool AllowExcavatedArmor { get; set; } = true;
    public bool AllowExcavatedWeapons { get; set; } = true;
    public bool AddExtra { get; set; }
    public bool WantTaunt { get; set; }
    public bool AllowGunnerHelms { get; set; }
    public List<Armor>[] RelevantArmor { get; } = [[], [], [], [], []];
    public List<Armor>[] InferiorArmor { get; } = [[], [], [], [], []];
    public List<Weapon> RelevantWeapons { get; } = [];
    public List<Ability> RelevantAbilities { get; } = [];
    public List<Decoration> RelevantDecorations { get; } = [];
    public List<Decoration> InferiorDecorations { get; } = [];
    public List<Decoration> TauntDecorations { get; } = [];
}

public sealed class Solution
{
    public List<Armor?> Armors { get; } = [];
    public List<Decoration> Decorations { get; } = [];
    public List<Decoration> BodyDecorations { get; } = [];
    public List<Decoration> NonBodyDecorations { get; } = [];
    public List<Skill> ExtraSkills { get; } = [];
    public List<Skill> BadSkills { get; } = [];
    public List<Skill> PotentialExtraSkills { get; } = [];
    public Dictionary<Ability, int> Abilities { get; } = [];
    public Charm? Charm { get; set; }
    public Weapon? Weapon { get; set; }
    public int TorsoSlotsSpare { get; set; }
    public int TotalSlotsSpare { get; set; }
    public int FireRes { get; set; }
    public int IceRes { get; set; }
    public int WaterRes { get; set; }
    public int ThunderRes { get; set; }
    public int DragonRes { get; set; }
    public int ExtraSkillScore { get; set; }
    public int TorsoMultiplier { get; set; }
    public int Defence { get; set; }
    public int MaxDefence { get; set; }
    public int Rarity { get; set; }
    public int Difficulty { get; set; }
    public int[] SlotsSpare { get; set; } = new int[4];
    public int[] FamilyScore { get; set; } = new int[3];
    public bool ReorderedToFix { get; set; }

    public bool MatchesQuery(Query query) => SolutionMatcher.Matches(this, query);

    public void CalculateData(int hr, int elderStar)
    {
        Abilities.Clear();
        FireRes = IceRes = ThunderRes = WaterRes = DragonRes = Defence = Rarity = Difficulty = MaxDefence = 0;
        TorsoMultiplier = 1;
        foreach (var armor in Armors)
        {
            if (armor is null)
                continue;
            FireRes += armor.FireRes;
            IceRes += armor.IceRes;
            ThunderRes += armor.ThunderRes;
            WaterRes += armor.WaterRes;
            DragonRes += armor.DragonRes;
            Defence += armor.Defence;
            if (armor.Rarity != 99)
                Rarity += armor.Rarity;
            Difficulty += armor.Difficulty;
            MaxDefence += armor.MaxDefence;
            if (armor.TorsoInc)
                TorsoMultiplier++;
            else
                TextUtil.AddAbilitiesToMap(armor.Abilities, Abilities);
        }

        if (Armors.Count > 1 && Armors[1] is not null && TorsoMultiplier > 1)
            TextUtil.AddAbilitiesToMap(Armors[1]!.Abilities, Abilities, TorsoMultiplier - 1);

        if (Charm is not null)
            TextUtil.AddAbilitiesToMap(Charm.Abilities, Abilities);

        foreach (var deco in NonBodyDecorations)
            TextUtil.AddAbilitiesToMap(deco.Abilities, Abilities);
        foreach (var deco in BodyDecorations)
            TextUtil.AddAbilitiesToMap(deco.Abilities, Abilities, TorsoMultiplier);

        SolutionMatcher.CalculateFamilyScore(this);
        SolutionMatcher.CalculateExtraSkillScore(this, hr, elderStar);
        SolutionMatcher.CalculateSkillModifiers(this);
    }
}
