using System.Text;

namespace Mh4uAss.Core;

/// <summary>
/// Serializes search solutions in the original settings.cfg / .ass line format.
/// Relic armor is stored as 100000 + excavated index so it does not collide with
/// static armor indices when results are restored.
/// </summary>
public static class SolutionArchive
{
    public const int RelicIndexBase = 100000;
    public const int MaxSolutions = SearchEngine.MaxSolutions;

    public static string Format(Solution solution)
    {
        var sb = new StringBuilder();
        sb.Append(solution.Weapon is null ? -1 : solution.Weapon.Index).Append(' ');
        for (int i = 0; i < 5; i++)
        {
            var armor = i < solution.Armors.Count ? solution.Armors[i] : null;
            if (armor is null)
                sb.Append("-1 ");
            else if (armor.Relic)
                sb.Append(RelicIndexBase + armor.Index).Append(' ');
            else
                sb.Append(armor.Index).Append(' ');
        }

        sb.Append(solution.TotalSlotsSpare).Append(' ');
        for (int i = 1; i <= 3; i++)
            sb.Append(i < solution.SlotsSpare.Length ? solution.SlotsSpare[i] : 0).Append(' ');

        sb.Append(solution.BodyDecorations.Count).Append(' ');
        sb.Append(solution.NonBodyDecorations.Count).Append(' ');
        foreach (var decoration in solution.BodyDecorations)
            sb.Append(decoration.Index).Append(' ');
        foreach (var decoration in solution.NonBodyDecorations)
            sb.Append(decoration.Index).Append(' ');

        sb.Append(solution.ExtraSkills.Count).Append(' ');
        foreach (var skill in solution.ExtraSkills)
            sb.Append(skill.StaticIndex).Append(' ');
        sb.Append(solution.PotentialExtraSkills.Count).Append(' ');
        foreach (var skill in solution.PotentialExtraSkills)
            sb.Append(skill.StaticIndex).Append(' ');

        if (solution.Charm is not null)
        {
            sb.Append(solution.Charm.NumSlots).Append(' ');
            sb.Append(solution.Charm.Abilities.Count).Append(' ');
            foreach (var pair in solution.Charm.Abilities)
            {
                sb.Append(pair.Amount).Append(' ');
                sb.Append(pair.Ability.StaticIndex).Append(' ');
            }
        }

        return sb.ToString().TrimEnd();
    }

    public static Solution? Parse(string line, int version, int hr, int elderStar)
    {
        if (string.IsNullOrWhiteSpace(line))
            return null;

        var split = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (split.Length < 12)
            return null;

        var solution = new Solution();
        int weaponIndex = int.Parse(split[0]);
        if (weaponIndex >= 0 && weaponIndex < ExcavatedGear.Weapons.Count)
            solution.Weapon = ExcavatedGear.Weapons[weaponIndex];

        for (int i = 0; i < 5; i++)
        {
            int index = int.Parse(split[i + 1]);
            solution.Armors.Add(ResolveArmor(i, index));
        }

        solution.TotalSlotsSpare = int.Parse(split[6]);
        solution.SlotsSpare = new int[4];
        for (int i = 1; i <= 3; i++)
            solution.SlotsSpare[i] = int.Parse(split[6 + i]);

        int torsoDecorations = int.Parse(split[10]);
        int nonTorsoDecorations = int.Parse(split[11]);
        int cursor = 12;
        for (int i = 0; i < torsoDecorations; i++)
            solution.BodyDecorations.Add(GameData.Decorations[int.Parse(split[cursor++])]);
        for (int i = 0; i < nonTorsoDecorations; i++)
            solution.NonBodyDecorations.Add(GameData.Decorations[int.Parse(split[cursor++])]);
        solution.Decorations.AddRange(solution.BodyDecorations);
        solution.Decorations.AddRange(solution.NonBodyDecorations);

        int skillCount = int.Parse(split[cursor++]);
        for (int i = 0; i < skillCount; i++)
            solution.ExtraSkills.Add(GameData.Skills[int.Parse(split[cursor++])]);

        if (version >= 4 && cursor < split.Length)
        {
            int potentialCount = int.Parse(split[cursor++]);
            for (int i = 0; i < potentialCount; i++)
                solution.PotentialExtraSkills.Add(GameData.Skills[int.Parse(split[cursor++])]);
        }

        if (cursor < split.Length)
        {
            var charm = new Charm { NumSlots = int.Parse(split[cursor++]) };
            int abilityCount = int.Parse(split[cursor++]);
            for (int i = 0; i < abilityCount; i++)
            {
                int amount = int.Parse(split[cursor++]);
                int abilityIndex = int.Parse(split[cursor++]);
                charm.Abilities.Add(new AbilityPair
                {
                    Ability = GameData.Abilities[abilityIndex],
                    Amount = amount
                });
            }
            solution.Charm = charm;
        }

        solution.CalculateData(hr, elderStar);
        return solution;
    }

    public static SearchResult Restore(IEnumerable<string> lines, int version, Query query)
    {
        var result = new SearchResult { Query = query };
        foreach (string line in lines)
        {
            if (result.Solutions.Count >= MaxSolutions)
                break;
            try
            {
                var solution = Parse(line, version, query.Hr, query.ElderStar);
                if (solution is null)
                    continue;
                result.Solutions.Add(solution);
                if (solution.Charm is null)
                    result.NoCharmSolutions.Add(solution);
            }
            catch
            {
                // Skip a damaged solution line and keep the rest of the saved results.
            }
        }
        return result;
    }

    private static Armor? ResolveArmor(int slot, int index)
    {
        if (index < 0)
            return null;
        if (index >= RelicIndexBase)
        {
            int relicIndex = index - RelicIndexBase;
            return relicIndex < ExcavatedGear.Armor[slot].Count ? ExcavatedGear.Armor[slot][relicIndex] : null;
        }
        if (index < GameData.Armors[slot].Count)
            return GameData.Armors[slot][index];
        return index < ExcavatedGear.Armor[slot].Count ? ExcavatedGear.Armor[slot][index] : null;
    }
}
