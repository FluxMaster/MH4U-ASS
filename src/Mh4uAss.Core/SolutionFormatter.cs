using System.Text;

namespace Mh4uAss.Core;

public static class SolutionFormatter
{
    public static string FormatSolution(Solution solution, Query query, AppOptions options)
    {
        var sb = new StringBuilder();
        if (solution.Weapon is not null)
            sb.AppendLine(solution.Weapon.GetName());

        foreach (var armor in solution.Armors)
        {
            if (armor is null)
                continue;
            sb.Append(armor.Name);
            if (armor.NoSkills)
            {
                if (armor.NumSlots == 1)
                    sb.Append(GameData.Strings.Get(StringId.OrAnythingWithSingular));
                else
                    sb.Append(TextUtil.Format(GameData.Strings.Get(StringId.OrAnythingWithPlural), armor.NumSlots));
            }
            else if (armor.TorsoInc)
            {
                sb.Append(GameData.Strings.Get(StringId.OrAnythingWithTorsoInc));
            }
            sb.AppendLine();
        }

        if (solution.Charm is not null)
        {
            sb.AppendLine("-----------------");
            sb.AppendLine(solution.Charm.GetName());
        }

        if (solution.Decorations.Count > 0)
        {
            sb.AppendLine("-----------------");
            foreach (var group in solution.Decorations.GroupBy(d => d))
            {
                sb.Append(group.Count()).Append("x ");
                if (options.PrintDecorationNames)
                    sb.AppendLine(group.Key.Name);
                else
                    sb.AppendLine(TextUtil.Format(GameData.Strings.Get(StringId.JewelFormat), "+" + group.Key.Abilities[0].Amount, group.Key.Abilities[0].Ability.Name));
            }
        }

        if (solution.TotalSlotsSpare > 0)
        {
            if (solution.TotalSlotsSpare == 1)
                sb.AppendLine(GameData.Strings.Get(StringId.SlotSpare));
            else
                sb.AppendLine(TextUtil.Format(GameData.Strings.Get(StringId.SlotsSpare), solution.TotalSlotsSpare));
        }

        sb.AppendLine(TextUtil.Format(
            GameData.Strings.Get(StringId.DefEleAbbrev),
            solution.Defence, solution.MaxDefence, solution.FireRes, solution.WaterRes, solution.IceRes, solution.ThunderRes, solution.DragonRes));

        foreach (var skill in solution.ExtraSkills)
        {
            if (!skill.AutoDisabled && !query.Skills.Contains(skill))
                sb.AppendLine(skill.Name);
        }
        foreach (var skill in solution.PotentialExtraSkills)
        {
            if (!skill.AutoDisabled && !query.Skills.Contains(skill))
                sb.AppendLine(TextUtil.Format(GameData.Strings.Get(StringId.SkillPossible), skill.Name));
        }

        return sb.ToString().TrimEnd();
    }

    public static string ArmorName(Armor? armor) => armor?.Name ?? "";

    public static string DecorationSummary(Solution solution, bool printNames)
    {
        if (solution.Decorations.Count == 0)
            return "";
        return string.Join(", ", solution.Decorations.GroupBy(d => d).Select(g =>
        {
            string name = printNames
                ? g.Key.Name
                : TextUtil.Format(GameData.Strings.Get(StringId.JewelFormat), "+" + g.Key.Abilities[0].Amount, g.Key.Abilities[0].Ability.Name);
            return g.Count() + "x " + name;
        }));
    }
}
