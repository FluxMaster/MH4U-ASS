namespace Mh4uAss.Core;

/// <summary>
/// Ports Athena's Solution::MatchesQuery decoration, bad-skill, and charm reduction logic.
/// </summary>
public static class SolutionMatcher
{
    private sealed class CalculationData
    {
        public required Query Query { get; init; }
        public required Solution Solution { get; init; }
        public Dictionary<Ability, int> Need { get; } = [];
        public HashSet<Skill> Relevant { get; } = [];
        public List<Decoration>[] RelDecorationMap { get; } = [[], [], [], []];
        public List<Ability> AtRisk { get; } = [];
    }

    public static bool Matches(Solution solution, Query query)
    {
        var data = new CalculationData { Query = query, Solution = solution };
        foreach (var deco in query.RelevantDecorations)
            data.RelDecorationMap[deco.SlotsRequired].Add(deco);

        GetInitialData(data);
        if (ImpossibleNoDecorations(data, query))
            return false;

        CalculateDecorations(data, allowBad: true, allowDetrimental: true);

        foreach (var skill in query.Skills)
        {
            if (skill.IsTaunt)
                continue;
            if (Get(solution.Abilities, skill.Ability) < data.Need[skill.Ability])
                return false;
        }

        if (query.WantTaunt && !CalculateTaunt(data))
            return false;

        CalculateExtraSkills(solution, data, query);
        solution.ReorderedToFix = false;
        if (!query.AllowBad && !CheckBadSkills(solution, data, query))
            return false;

        if (solution.Charm is not null)
        {
            if (solution.Charm.Custom)
            {
                if (!solution.ReorderedToFix)
                    RearrangeDecorations(solution, data);
            }
            else
            {
                ReduceSlots(solution);
                ReduceSkills(solution, data);
                RearrangeDecorations(solution, data);
                ReduceCharm(solution, data);
                CalculateExtraSkills(solution, data, query);
            }
        }

        if (query.AddExtra)
            AddExtraSkills(solution, data);

        CalculateExtraSkillScore(solution, query.Hr, query.ElderStar);
        CalculateSkillModifiers(solution);

        if (solution.TorsoSlotsSpare >= 0 && solution.TorsoSlotsSpare < solution.SlotsSpare.Length)
            solution.SlotsSpare[solution.TorsoSlotsSpare]++;

        foreach (var deco in solution.Decorations)
            solution.Difficulty += deco.Difficulty;

        return true;
    }

    public static void CalculateFamilyScore(Solution solution)
    {
        solution.FamilyScore = new int[3];
        var count = new int[Math.Max(GameData.FamilyCount, 1)];
        foreach (var armor in solution.Armors)
        {
            if (armor is not null && armor.Family < count.Length)
                count[armor.Family]++;
        }

        var count2 = new int[6];
        for (int i = 0; i < count2.Length; i++)
            count2[i] = GameData.FamilyCount;
        for (int i = 0; i < count.Length; i++)
        {
            if (count[i] > 0 && count[i] < count2.Length)
                count2[count[i]] = i;
        }

        Array.Sort(count);
        if (count.Length == 0)
            return;

        switch (count[^1])
        {
            case 2:
                solution.FamilyScore[1] = GetFamilyScore(solution.Armors, count2[2]);
                var other = new[] { -1, -1, -1 };
                int index = 0;
                foreach (var armor in solution.Armors)
                {
                    if (armor is not null && armor.Family != count2[2] && index < 3)
                        other[index++] = armor.Family;
                }
                if (other[0] == other[1] || other[0] == other[2] || other[1] == other[2])
                {
                    solution.FamilyScore[0] = 2;
                    int family = other[0] == other[1] ? other[0] : other[0] == other[2] ? other[0] : other[1];
                    solution.FamilyScore[2] = GetFamilyScore(solution.Armors, family);
                }
                else
                {
                    solution.FamilyScore[0] = 1;
                }
                break;
            case 3:
                solution.FamilyScore[1] = GetFamilyScore(solution.Armors, count2[3]);
                if (count2[2] != GameData.FamilyCount)
                {
                    solution.FamilyScore[0] = 4;
                    solution.FamilyScore[2] = GetFamilyScore(solution.Armors, count2[2]);
                }
                else
                {
                    solution.FamilyScore[0] = 3;
                }
                break;
            case 4:
                solution.FamilyScore[0] = 5;
                solution.FamilyScore[1] = GetFamilyScore(solution.Armors, count2[4]);
                break;
            case 5:
                solution.FamilyScore[0] = 6;
                solution.FamilyScore[1] = GetFamilyScore(solution.Armors, count2[5]);
                break;
        }
    }

    public static void CalculateExtraSkillScore(Solution solution, int hr, int elderStar)
    {
        int[] weights = [1, 5, 20, 50, 100, 1000, 10000, 100000];
        solution.ExtraSkillScore = 0;
        foreach (var pair in solution.Abilities)
        {
            if (pair.Value < 10 && pair.Value > 3)
            {
                var skill = pair.Key.GetWorstGoodSkill();
                if (skill is null || skill.AutoDisabled)
                    continue;

                int effective = pair.Value
                    + BonusExtraSkillPoints(pair.Key, solution.TorsoSlotsSpare, solution.TorsoMultiplier, hr, elderStar)
                    + BonusExtraSkillPoints(pair.Key, solution.SlotsSpare[3] * 3, 1, hr, elderStar)
                    + BonusExtraSkillPoints(pair.Key, solution.SlotsSpare[2] * 2, 1, hr, elderStar)
                    + BonusExtraSkillPoints(pair.Key, solution.SlotsSpare[1], 1, hr, elderStar);

                int weightIndex = Math.Min(effective - 3, 10);
                if (weightIndex >= 0 && weightIndex < weights.Length)
                    solution.ExtraSkillScore += weights[weightIndex];
                else if (weightIndex >= weights.Length)
                    solution.ExtraSkillScore += weights[^1];
            }
        }

        solution.ExtraSkillScore += solution.PotentialExtraSkills.Count * weights[7];
    }

    public static void CalculateSkillModifiers(Solution solution)
    {
        foreach (var pair in solution.Abilities)
        {
            if (pair.Key == GameData.Defence)
            {
                if (pair.Value >= 25)
                    solution.Defence = (int)(solution.Defence * 1.08) + 30;
                else if (pair.Value >= 20)
                    solution.Defence = (int)(solution.Defence * 1.06) + 25;
                else if (pair.Value >= 15)
                    solution.Defence = (int)(solution.Defence * 1.03) + 20;
                else if (pair.Value >= 10)
                    solution.Defence += 15;
                else if (pair.Value <= -20)
                    solution.Defence = (int)(solution.Defence * 0.9) - 10;
                else if (pair.Value <= -15)
                    solution.Defence = (int)(solution.Defence * 0.95) - 10;
                else if (pair.Value <= -10)
                    solution.Defence -= 10;
                if (solution.Defence < 1)
                    solution.Defence = 1;
            }

            ApplyRes(solution, pair, GameData.FireRes, refUnsafe: 0);
        }

        ApplyAllRes(solution);
    }

    private static void ApplyAllRes(Solution solution)
    {
        solution.FireRes = AdjustRes(solution, GameData.FireRes, solution.FireRes);
        solution.WaterRes = AdjustRes(solution, GameData.WaterRes, solution.WaterRes);
        solution.ThunderRes = AdjustRes(solution, GameData.ThunderRes, solution.ThunderRes);
        solution.IceRes = AdjustRes(solution, GameData.IceRes, solution.IceRes);
        solution.DragonRes = AdjustRes(solution, GameData.DragonRes, solution.DragonRes);
    }

    private static int AdjustRes(Solution solution, Ability? ability, int current)
    {
        if (ability is null || !solution.Abilities.TryGetValue(ability, out int value))
            return current;
        if (value >= 15) return current + 20;
        if (value >= 10) return current + 15;
        if (value <= -10) return current - 20;
        return current;
    }

    private static void ApplyRes(Solution solution, KeyValuePair<Ability, int> pair, Ability? ability, int refUnsafe)
    {
        // Resistance modifiers are applied in ApplyAllRes after defence.
    }

    private static int GetFamilyScore(List<Armor?> armors, int family)
    {
        var rareCount = new int[11];
        foreach (var armor in armors)
        {
            if (armor is not null && armor.Family == family && armor.Rarity < rareCount.Length)
                rareCount[armor.Rarity]++;
        }
        return rareCount.Max();
    }

    private static int BonusExtraSkillPoints(Ability ability, int spareSlots, int multiplier, int hr, int elderStar)
    {
        int total = 0;
        while (spareSlots > 0)
        {
            var deco = GameData.GetBestDecoration(ability, spareSlots, hr, elderStar);
            if (deco is null)
                break;
            total += deco.Abilities[0].Amount * multiplier;
            spareSlots -= deco.SlotsRequired;
        }
        return total;
    }

    private static void GetInitialData(CalculationData data)
    {
        var solution = data.Solution;
        foreach (var skill in data.Query.Skills)
        {
            if (!skill.IsTaunt)
            {
                data.Need[skill.Ability] = skill.PointsRequired;
                data.Relevant.Add(skill);
            }
            solution.Abilities[skill.Ability] = 0;
        }

        if (solution.Charm is not null)
        {
            foreach (var pair in solution.Charm.Abilities)
            {
                if (!data.Need.ContainsKey(pair.Ability))
                    data.Need[pair.Ability] = 0;
            }
        }

        solution.TotalSlotsSpare = data.Query.WeaponSlotsAllowed;
        solution.TorsoMultiplier = 1;
        solution.SlotsSpare = new int[4];
        if (data.Query.WeaponSlotsAllowed > 0)
            solution.SlotsSpare[data.Query.WeaponSlotsAllowed]++;

        solution.TorsoSlotsSpare = solution.Armors.Count > 1 && solution.Armors[1] is not null ? solution.Armors[1]!.NumSlots : 0;
        solution.Defence = solution.MaxDefence = solution.FireRes = solution.IceRes = solution.WaterRes = solution.ThunderRes = solution.DragonRes = solution.Rarity = solution.Difficulty = 0;

        AddInitialArmor(solution.Armors.ElementAtOrDefault(0), solution, 1);
        AddInitialArmor(solution.Armors.ElementAtOrDefault(2), solution, 1);
        AddInitialArmor(solution.Armors.ElementAtOrDefault(3), solution, 1);
        AddInitialArmor(solution.Armors.ElementAtOrDefault(4), solution, 1);
        AddInitialArmor(solution.Armors.ElementAtOrDefault(1), solution, solution.TorsoMultiplier);
        CalculateFamilyScore(solution);

        if (solution.Charm is not null)
        {
            if (solution.Charm.NumSlots > 0)
                solution.SlotsSpare[solution.Charm.NumSlots]++;
            solution.TotalSlotsSpare += solution.Charm.NumSlots;
            AddAbilities(solution.Abilities, solution.Charm.Abilities, 1);
        }

        if (solution.Weapon is not null && solution.Weapon.Ability is not null)
        {
            AddTo(solution.Abilities, solution.Weapon.Ability, solution.Weapon.AbilityAmount);
            solution.Defence += solution.Weapon.Defence;
            solution.MaxDefence += solution.Weapon.Defence;
        }

        foreach (var deco in data.Query.RelevantDecorations)
        {
            if (deco.Abilities.Count > 1 && deco.Abilities[1].Amount < 0 && deco.Abilities[1].Ability.Relevant)
                data.AtRisk.Add(deco.Abilities[1].Ability);
        }
    }

    private static void AddInitialArmor(Armor? armor, Solution solution, int multiplier)
    {
        if (armor is null)
            return;

        bool isBody = solution.Armors.Count > 1 && armor == solution.Armors[1];
        if (!isBody && armor.NumSlots > 0)
            solution.SlotsSpare[armor.NumSlots]++;

        solution.Defence += armor.Defence;
        solution.MaxDefence += armor.MaxDefence;
        solution.IceRes += armor.IceRes;
        solution.FireRes += armor.FireRes;
        solution.WaterRes += armor.WaterRes;
        solution.DragonRes += armor.DragonRes;
        solution.ThunderRes += armor.ThunderRes;
        if (armor.Rarity != 99)
            solution.Rarity += armor.Rarity;
        solution.Difficulty += armor.Difficulty;
        AddAbilities(solution.Abilities, armor.Abilities, multiplier);
        if (armor.TorsoInc)
            solution.TorsoMultiplier++;
        solution.TotalSlotsSpare += armor.NumSlots;
    }

    private static void AddAbilities(Dictionary<Ability, int> total, List<AbilityPair> abilities, int multiplier)
    {
        foreach (var pair in abilities)
        {
            if (pair.Ability == GameData.TorsoInc)
                continue;
            AddTo(total, pair.Ability, pair.Amount * multiplier);
        }
    }

    private static bool AddDecoration(Solution solution, Decoration deco, int multiplier, List<Decoration> decoList)
    {
        solution.Decorations.Add(deco);
        decoList.Add(deco);
        AddAbilities(solution.Abilities, deco.Abilities, multiplier);
        solution.TotalSlotsSpare -= deco.SlotsRequired;
        return Get(solution.Abilities, deco.Abilities[0].Ability) > -10;
    }

    private static bool Detrimental(Decoration deco, CalculationData data, int multiplier)
    {
        if (deco.Abilities.Count < 2 || !deco.Abilities[1].Ability.Relevant)
            return false;
        int have = Get(data.Solution.Abilities, deco.Abilities[1].Ability);
        int need = data.Need.GetValueOrDefault(deco.Abilities[1].Ability);
        return have + deco.Abilities[1].Amount * multiplier < need;
    }

    private static Decoration? GetBestAvailableDecoration(CalculationData data, Ability ability, int slotsSpare) =>
        ability.Relevant
            ? GameData.GetBestDecoration(ability, slotsSpare, data.RelDecorationMap)
            : GameData.GetBestDecoration(ability, slotsSpare, data.Query.Hr, data.Query.ElderStar);

    private static void CalculateDecorations(CalculationData data, bool allowBad, bool allowDetrimental)
    {
        int[] bodySlots = new int[4];
        int[] tempSlots = new int[4];
        for (int i = 1; i < 4; i++)
            tempSlots[i] = data.Solution.SlotsSpare[i];

        if (data.Solution.TorsoSlotsSpare > 0)
            bodySlots[data.Solution.TorsoSlotsSpare]++;

        AddDecorations23(data, 3, ref bodySlots[3], data.Solution.TorsoMultiplier, data.Solution.BodyDecorations, allowBad, allowDetrimental);
        bodySlots[1] += bodySlots[3];
        bodySlots[2] += bodySlots[3];
        bodySlots[3] = 0;

        if (data.Solution.TorsoMultiplier >= 3)
        {
            AddDecorations23(data, 2, ref bodySlots[2], data.Solution.TorsoMultiplier, data.Solution.BodyDecorations, allowBad, allowDetrimental);
            bodySlots[1] += 2 * bodySlots[2];
            bodySlots[2] = 0;
            AddDecorations1(data, ref bodySlots[1], data.Solution.TorsoMultiplier, data.Solution.BodyDecorations, allowBad, allowOverkill: false, allowDetrimental);
        }

        AddDecorations23(data, 3, ref tempSlots[3], 1, data.Solution.NonBodyDecorations, allowBad, allowDetrimental);
        data.Solution.SlotsSpare[3] -= data.Solution.SlotsSpare[3] - tempSlots[3];
        tempSlots[1] += tempSlots[3];
        tempSlots[2] += tempSlots[3];
        tempSlots[3] = 0;

        if (data.Solution.TorsoMultiplier < 4)
        {
            AddDecorations23(data, 2, ref bodySlots[2], data.Solution.TorsoMultiplier, data.Solution.BodyDecorations, allowBad, allowDetrimental);
            bodySlots[1] += 2 * bodySlots[2];
            bodySlots[2] = 0;
            if (data.Solution.TorsoMultiplier == 3)
                AddDecorations1(data, ref bodySlots[1], data.Solution.TorsoMultiplier, data.Solution.BodyDecorations, allowBad, allowOverkill: false, allowDetrimental);
        }

        {
            int temp = tempSlots[2];
            AddDecorations23(data, 2, ref tempSlots[2], 1, data.Solution.NonBodyDecorations, allowBad, allowDetrimental);
            int used = temp - tempSlots[2];
            if (used > data.Solution.SlotsSpare[2])
            {
                int toConvert = used - data.Solution.SlotsSpare[2];
                data.Solution.SlotsSpare[3] -= toConvert;
                data.Solution.SlotsSpare[2] = 0;
                data.Solution.SlotsSpare[1] += toConvert;
            }
            else
            {
                data.Solution.SlotsSpare[2] -= used;
            }
        }
        tempSlots[1] += 2 * tempSlots[2];
        tempSlots[2] = 0;

        if (data.Solution.TorsoMultiplier < 3)
            AddDecorations1(data, ref bodySlots[1], data.Solution.TorsoMultiplier, data.Solution.BodyDecorations, allowBad, allowOverkill: false, allowDetrimental);

        {
            int temp = tempSlots[1];
            AddDecorations1(data, ref tempSlots[1], 1, data.Solution.NonBodyDecorations, allowBad, allowOverkill: true, allowDetrimental);
            int used = temp - tempSlots[1];
            if (used > data.Solution.SlotsSpare[1])
            {
                int extra = used - data.Solution.SlotsSpare[1];
                if (extra > data.Solution.SlotsSpare[2] * 2)
                {
                    int extra3 = extra - data.Solution.SlotsSpare[2] * 2;
                    int convert3 = extra3 / 3 + (extra3 % 3 != 0 ? 1 : 0);
                    data.Solution.SlotsSpare[3] -= convert3;
                    if (convert3 * 3 > extra)
                    {
                        int superExtra = convert3 * 3 - extra;
                        data.Solution.SlotsSpare[2] += superExtra / 2;
                        data.Solution.SlotsSpare[1] += superExtra % 2;
                        used -= extra;
                        extra = 0;
                    }
                    else
                    {
                        extra -= convert3 * 3;
                        used -= convert3 * 3;
                    }
                }
                int twoSlots = extra / 2 + extra % 2;
                data.Solution.SlotsSpare[2] -= twoSlots;
                data.Solution.SlotsSpare[1] -= used - twoSlots * 2;
            }
            else
            {
                data.Solution.SlotsSpare[1] -= used;
            }

            if (bodySlots[1] != 0)
                AddDecorations1(data, ref bodySlots[1], data.Solution.TorsoMultiplier, data.Solution.BodyDecorations, allowBad, allowOverkill: true, allowDetrimental);
        }

        data.Solution.TorsoSlotsSpare = bodySlots[1];
    }

    private static void AddDecorations1(CalculationData data, ref int numSlots, int multiplier, List<Decoration> decoList, bool allowBad, bool allowOverkill, bool allowDetrimental)
    {
        var source = data.RelDecorationMap[1];
        if (numSlots == 0 || source.Count == 0)
            return;

        var rel = new List<Decoration>(source);
        rel.Sort((d1, d2) =>
        {
            int need1 = data.Need.GetValueOrDefault(d1.Abilities[0].Ability) - Get(data.Solution.Abilities, d1.Abilities[0].Ability);
            int need2 = data.Need.GetValueOrDefault(d2.Abilities[0].Ability) - Get(data.Solution.Abilities, d2.Abilities[0].Ability);
            if (d1.Abilities.Count > 1 && d1.Abilities[1].Ability.Relevant)
                need1 += 100;
            if (d2.Abilities.Count > 1 && d2.Abilities[1].Ability.Relevant)
                need2 += 100;
            return need2 - need1;
        });

        bool loop = true;
        int i = 0;
        while (loop)
        {
            var decoration = rel[i];
            if (allowDetrimental || !Detrimental(decoration, data, multiplier))
            {
                var pair = decoration.Abilities[0];
                if (allowBad || decoration.Abilities.Count < 2 || !data.Solution.Abilities.ContainsKey(decoration.Abilities[1].Ability) ||
                    data.Solution.Abilities[decoration.Abilities[1].Ability] + decoration.Abilities[1].Amount * multiplier > -10)
                {
                    int current = Get(data.Solution.Abilities, pair.Ability);
                    int given = pair.Amount * multiplier;
                    int needed = data.Need.GetValueOrDefault(pair.Ability);
                    if (given > 0 && current < needed && (allowOverkill || current + given <= needed + pair.Amount - 1))
                    {
                        loop = true;
                        AddDecoration(data.Solution, decoration, multiplier, decoList);
                        if (--numSlots == 0)
                            return;
                        i--;
                    }
                }
            }

            if (++i == rel.Count)
            {
                loop = false;
                i = 0;
            }
        }
    }

    private static void AddDecorations23(CalculationData data, int size, ref int numSlots, int multiplier, List<Decoration> decoList, bool allowBad, bool allowDetrimental)
    {
        var rel = data.RelDecorationMap[size];
        if (numSlots == 0 || rel.Count == 0)
            return;

        bool loop = true;
        int i = 0;
        var possible = new List<(Decoration Decoration, int Points)>();
        while (loop)
        {
            var deco = rel[i];
            if (allowDetrimental || !Detrimental(deco, data, multiplier))
            {
                var pair = deco.Abilities[0];
                if (allowBad || deco.Abilities.Count < 2 || !data.Solution.Abilities.ContainsKey(deco.Abilities[1].Ability) ||
                    data.Solution.Abilities[deco.Abilities[1].Ability] + deco.Abilities[1].Amount * multiplier > -10)
                {
                    int current = Get(data.Solution.Abilities, pair.Ability);
                    int given = pair.Amount * multiplier;
                    int needed = data.Need.GetValueOrDefault(pair.Ability);
                    int slack = (pair.Ability.HasOneSlotDecorations ? 0 : 1) + (data.AtRisk.Contains(deco.Abilities[0].Ability) ? 1 : 0);
                    if (given > 0 && current < needed && current + given <= needed + slack)
                    {
                        loop = true;
                        int points = IsCharmAbility(data.Solution.Charm, pair.Ability) ? given : Math.Min(given, needed - current);
                        possible.Add((deco, points));
                    }
                }
            }

            if (++i == rel.Count)
            {
                loop = false;
                i = 0;
            }
        }

        if (possible.Count == 0)
            return;

        var best = possible[0];
        var bestScore = Score(best.Decoration, data, best.Points);
        for (int p = 1; p < possible.Count; p++)
        {
            var score = Score(possible[p].Decoration, data, possible[p].Points);
            if (score.Good >= bestScore.Good || (score.Good == bestScore.Good && score.Bad > bestScore.Bad))
            {
                bestScore = score;
                best = possible[p];
            }
        }

        AddDecoration(data.Solution, best.Decoration, multiplier, decoList);
        if (--numSlots > 0)
            AddDecorations23(data, size, ref numSlots, multiplier, decoList, allowBad, allowDetrimental);
    }

    private static (int Good, int Bad) Score(Decoration decoration, CalculationData data, int actualGood)
    {
        int[] pointScore3 = [0, 1, 2, 3, 5, 4];
        int good = decoration.SlotsRequired == 3 && actualGood >= 0 && actualGood < pointScore3.Length
            ? pointScore3[actualGood]
            : actualGood;
        if (!decoration.Abilities[0].Ability.HasOneSlotDecorations)
            good += 100;
        if (decoration.Abilities.Count > 1 && decoration.Abilities[1].Ability.Relevant)
            good += 10;
        int bad = decoration.Abilities.Count == 1 ? 0 : Get(data.Solution.Abilities, decoration.Abilities[^1].Ability);
        return (good, bad);
    }

    private static bool IsCharmAbility(Charm? charm, Ability ability) =>
        charm is not null && charm.Abilities.Count > 0 && charm.Abilities[0].Ability == ability;

    private static bool ImpossibleNoDecorations(CalculationData data, Query query)
    {
        foreach (var skill in query.Skills)
        {
            if (skill.IsTaunt)
                continue;
            int have = Get(data.Solution.Abilities, skill.Ability);
            int need = data.Need[skill.Ability];
            if (have < need)
            {
                if (!skill.Ability.HasDecorations)
                    return true;
                bool found = query.RelevantDecorations.Any(d => d.Abilities.Count > 0 && d.Abilities[0].Ability == skill.Ability);
                if (!found)
                    return true;
            }
        }
        return false;
    }

    private static bool CalculateTaunt(CalculationData data)
    {
        var sense = GameData.Sense!;
        int have = Get(data.Solution.Abilities, sense);
        if (have <= -10)
            return true;
        if (data.Query.TauntDecorations.Count == 0)
            return false;

        int effective = data.Solution.TorsoSlotsSpare * data.Solution.TorsoMultiplier + (data.Solution.TotalSlotsSpare - data.Solution.TorsoSlotsSpare);
        int need = have + 10;
        if (need > effective)
            return false;

        Decoration? best = null;
        int bestDist = 999;
        foreach (var deco in data.Query.TauntDecorations)
        {
            int current = Get(data.Solution.Abilities, deco.Abilities[0].Ability);
            int dist = current >= 10 ? 15 - current : 10 - current;
            if (dist <= 0)
            {
                best ??= deco;
            }
            else if (dist < bestDist)
            {
                bestDist = dist;
                best = deco;
            }
        }

        if (best is null)
            return false;

        while (data.Solution.TorsoSlotsSpare > 0 && need > 0)
        {
            AddDecoration(data.Solution, best, data.Solution.TorsoMultiplier, data.Solution.BodyDecorations);
            need -= data.Solution.TorsoMultiplier;
            data.Solution.TorsoSlotsSpare--;
        }

        while (data.Solution.TotalSlotsSpare > 0 && need > 0)
        {
            AddDecoration(data.Solution, best, 1, data.Solution.NonBodyDecorations);
            need--;
            if (data.Solution.SlotsSpare[1] == 0)
            {
                if (data.Solution.SlotsSpare[2] == 0)
                {
                    data.Solution.SlotsSpare[3]--;
                    data.Solution.SlotsSpare[2]++;
                }
                else
                {
                    data.Solution.SlotsSpare[2]--;
                    data.Solution.SlotsSpare[1]++;
                }
            }
            else
            {
                data.Solution.SlotsSpare[1]--;
            }
        }

        return true;
    }

    private static void CalculateExtraSkills(Solution solution, CalculationData data, Query query)
    {
        solution.ExtraSkills.Clear();
        solution.BadSkills.Clear();
        foreach (var pair in solution.Abilities)
        {
            if (query.WantTaunt && pair.Key == GameData.Sense)
                continue;
            var skill = pair.Key.GetSkill(pair.Value);
            if (skill is not null && !skill.AutoDisabled && !data.Relevant.Contains(skill))
            {
                if (pair.Value < 0 && !query.AllowBad)
                    solution.BadSkills.Add(skill);
                else if (pair.Key != GameData.TorsoInc)
                    solution.ExtraSkills.Add(skill);
            }
        }
    }

    private static bool CheckBadSkills(Solution solution, CalculationData data, Query query) =>
        solution.BadSkills.Count == 0 || (solution.TotalSlotsSpare > 0 && FixBadSkills(solution, data, query)) || ReorderGems(solution, data, query);

    private static bool FixBadSkills(Solution solution, CalculationData data, Query query)
    {
        foreach (var skill in solution.BadSkills.ToList())
        {
            if (!FixBadSkill(solution, data, skill))
                return false;
        }
        CalculateExtraSkills(solution, data, query);
        return solution.BadSkills.Count == 0;
    }

    private static bool FixBadSkill(Solution solution, CalculationData data, Skill skill)
    {
        while (solution.TorsoSlotsSpare > 0)
        {
            var deco = GetBestAvailableDecoration(data, skill.Ability, solution.TorsoSlotsSpare);
            if (deco is null || Detrimental(deco, data, solution.TorsoMultiplier))
                return false;
            solution.TorsoSlotsSpare -= deco.SlotsRequired;
            if (AddDecoration(solution, deco, solution.TorsoMultiplier, solution.BodyDecorations))
                return true;
        }

        int maxSlots = 3;
        while (maxSlots > 0 && solution.SlotsSpare[maxSlots] == 0)
            maxSlots--;
        if (maxSlots == 0)
            return false;

        int have = Get(solution.Abilities, skill.Ability);
        int pointsRequired = -9 - have;
        Decoration? chosen = null;
        for (int slotSize = 1; slotSize <= maxSlots; slotSize++)
        {
            chosen = GetBestAvailableDecoration(data, skill.Ability, slotSize);
            if (chosen is not null && chosen.Abilities[0].Amount >= pointsRequired)
                break;
        }
        if (chosen is null)
            return false;

        while (maxSlots > 0)
        {
            if (Detrimental(chosen, data, 1))
                return false;

            if (solution.SlotsSpare[chosen.SlotsRequired] == 0)
            {
                if (chosen.SlotsRequired + 1 > 3 || solution.SlotsSpare[chosen.SlotsRequired + 1] == 0)
                {
                    solution.SlotsSpare[3]--;
                    solution.SlotsSpare[2]++;
                }
                else
                {
                    solution.SlotsSpare[chosen.SlotsRequired + 1]--;
                    solution.SlotsSpare[1]++;
                }
            }
            else
            {
                solution.SlotsSpare[chosen.SlotsRequired]--;
            }

            if (AddDecoration(solution, chosen, 1, solution.NonBodyDecorations))
                return true;

            if (solution.SlotsSpare[maxSlots] > 0)
                continue;

            while (maxSlots > 0 && solution.SlotsSpare[maxSlots] == 0)
            {
                maxSlots--;
                if (maxSlots > 0)
                    chosen = GetBestAvailableDecoration(data, skill.Ability, maxSlots) ?? chosen;
            }
        }

        return false;
    }

    private static bool ReorderGems(Solution solution, CalculationData data, Query query)
    {
        foreach (var skill in solution.BadSkills.ToList())
        {
            if (Get(solution.Abilities, skill.Ability) >= -9)
                continue;

            var oneSlot = CountOneSocketGems(solution, skill.Ability, out int count);
            if (count == 0 || oneSlot is null)
                return false;

            var bigger = GetBestAvailableDecoration(data, oneSlot.Abilities[0].Ability, 3);
            if (bigger is null)
                return false;
            int required = bigger.Abilities[0].Amount;
            if (count < required)
                return false;

            int other = GetReplaceable(solution, skill.Ability, bigger.SlotsRequired);
            if (other != -1 && count >= solution.Decorations[other].Abilities[0].Amount &&
                Get(solution.Abilities, solution.Decorations[other].Abilities[1].Ability) > -8)
            {
                var otherOne = GameData.DecorationsByAbility[solution.Decorations[other].Abilities[0].Ability][0];
                Replace(solution, other, bigger);
                int replaced = 0;
                int toReplace = Math.Max(solution.Decorations[other].Abilities[0].Amount, required);
                for (int i = 0; i < solution.Decorations.Count; i++)
                {
                    if (solution.Decorations[i] == oneSlot && replaced++ < toReplace)
                        Replace(solution, i, otherOne);
                }
                if (otherOne.Abilities.Count > 1)
                {
                    int otherHave = Get(solution.Abilities, otherOne.Abilities[1].Ability);
                    int otherNeed = data.Need.GetValueOrDefault(otherOne.Abilities[1].Ability);
                    if (otherHave < otherNeed)
                        return false;
                }
                if (Get(solution.Abilities, skill.Ability) < -9)
                    return false;
            }
            else
            {
                return false;
            }
        }

        CalculateExtraSkills(solution, data, query);
        solution.ReorderedToFix = true;
        return true;
    }

    private static Decoration? CountOneSocketGems(Solution solution, Ability ability, out int num)
    {
        num = 0;
        var counts = new Dictionary<Decoration, int>();
        Decoration? best = null;
        foreach (var deco in solution.Decorations)
        {
            if (deco.SlotsRequired == 1 && deco.Abilities.Count == 2 && deco.Abilities[1].Ability == ability)
            {
                counts[deco] = counts.GetValueOrDefault(deco) + 1;
                if (counts[deco] > num)
                {
                    num = counts[deco];
                    best = deco;
                }
            }
        }
        return best;
    }

    private static int GetReplaceable(Solution solution, Ability ability, int slots)
    {
        for (int i = 0; i < solution.Decorations.Count; i++)
        {
            var deco = solution.Decorations[i];
            if (deco.SlotsRequired == slots && deco.Abilities.Count > 1 && deco.Abilities[1].Ability != ability)
                return i;
        }
        return -1;
    }

    private static void Replace(Solution solution, int index, Decoration decoration)
    {
        foreach (var pair in solution.Decorations[index].Abilities)
            AddTo(solution.Abilities, pair.Ability, -pair.Amount);
        solution.Decorations[index] = decoration;
        foreach (var pair in decoration.Abilities)
            AddTo(solution.Abilities, pair.Ability, pair.Amount);
    }

    private static void ReduceSlots(Solution solution)
    {
        if (solution.TotalSlotsSpare <= 0 || solution.Charm is null)
            return;
        int i = solution.Charm.NumSlots;
        while (i <= 3 && solution.SlotsSpare[i] == 0)
            i++;
        if (i <= 3)
        {
            int leftover = i - solution.Charm.NumSlots;
            if (leftover >= 0 && leftover < solution.SlotsSpare.Length)
                solution.SlotsSpare[leftover]++;
            solution.SlotsSpare[i]--;
            solution.TotalSlotsSpare -= solution.Charm.NumSlots;
            solution.Charm.NumSlots = 0;
        }
    }

    private static void ReduceSkills(Solution solution, CalculationData data)
    {
        if (solution.TotalSlotsSpare <= 0 || solution.Charm is null)
            return;
        foreach (var pair in solution.Charm.Abilities)
            data.Need[pair.Ability] = data.Need.GetValueOrDefault(pair.Ability) + pair.Amount;
        CalculateDecorations(data, allowBad: false, allowDetrimental: false);
        foreach (var pair in solution.Charm.Abilities)
            data.Need[pair.Ability] = data.Need.GetValueOrDefault(pair.Ability) - pair.Amount;
    }

    private static void RearrangeDecorations(Solution solution, CalculationData data)
    {
        if (solution.Charm is null)
            return;
        foreach (var pair in solution.Charm.Abilities)
        {
            int num1 = CountOneSlotDecorations(solution, pair.Ability);
            var best3 = GameData.GetBestDecoration(pair.Ability, 3, data.RelDecorationMap);
            var best2 = GameData.GetBestDecoration(pair.Ability, 2, data.RelDecorationMap);
            bool replaced;
            do
            {
                replaced = false;
                if (num1 >= 3)
                {
                    if (best3 is not null && best3.SlotsRequired == 3 && RoomFor3Slot(solution, data))
                    {
                        SwapOut(solution, best3);
                        num1 -= 3;
                        replaced = true;
                    }
                    else if (best2 is not null && best2.SlotsRequired == 2 && RoomFor2Slot(solution, data))
                    {
                        SwapOut(solution, best2);
                        num1 -= 2;
                        replaced = true;
                    }
                }
                else if (num1 == 2 && best2 is not null && best2.SlotsRequired == 2 && RoomFor2Slot(solution, data))
                {
                    SwapOut(solution, best2);
                    num1 -= 2;
                    replaced = true;
                }
            } while (replaced);
        }
    }

    private static int CountOneSlotDecorations(Solution solution, Ability ability)
    {
        int num = solution.NonBodyDecorations.Count(d => d.SlotsRequired == 1 && d.Abilities[0].Ability == ability);
        if (solution.TorsoMultiplier == 1)
            num += solution.BodyDecorations.Count(d => d.SlotsRequired == 1 && d.Abilities[0].Ability == ability);
        return num;
    }

    private static int PotentialSpareSlots(Solution solution, CalculationData data, int slotSize)
    {
        int count = solution.Armors.Count(a => a is not null && a.NumSlots == slotSize);
        count += data.Query.WeaponSlotsAllowed == slotSize ? 1 : 0;
        count += solution.Charm is not null && solution.Charm.NumSlots == slotSize ? 1 : 0;
        count -= solution.Decorations.Count(d => d.SlotsRequired == slotSize);
        return count;
    }

    private static bool RoomFor3Slot(Solution solution, CalculationData data)
    {
        int free3 = PotentialSpareSlots(solution, data, 3);
        return free3 > 0 && free3 + PotentialSpareSlots(solution, data, 2) > 0;
    }

    private static bool RoomFor2Slot(Solution solution, CalculationData data) =>
        PotentialSpareSlots(solution, data, 3) + PotentialSpareSlots(solution, data, 2) > 0;

    private static void SwapOut(Solution solution, Decoration deco)
    {
        int count = 0;
        for (int i = 0; count < deco.SlotsRequired && i < solution.Decorations.Count; i++)
        {
            var current = solution.Decorations[i];
            if (current.SlotsRequired == 1 && current.Abilities[0].Ability == deco.Abilities[0].Ability)
            {
                foreach (var pair in current.Abilities)
                    AddTo(solution.Abilities, pair.Ability, -pair.Amount);
                solution.Decorations.RemoveAt(i--);
                count++;
            }
        }
        foreach (var pair in deco.Abilities)
            AddTo(solution.Abilities, pair.Ability, pair.Amount);
        solution.Decorations.Add(deco);
    }

    private static void ReduceCharm(Solution solution, CalculationData data)
    {
        if (solution.Charm is null)
            return;
        foreach (var pair in solution.Charm.Abilities)
        {
            int need = data.Need.GetValueOrDefault(pair.Ability);
            if (need > 0)
            {
                int have = Get(solution.Abilities, pair.Ability);
                int extra = have - need;
                int takeOff = extra >= pair.Amount ? pair.Amount : extra;
                pair.Amount -= takeOff;
                AddTo(solution.Abilities, pair.Ability, -takeOff);
            }
        }

        for (int i = 0; i < solution.Charm.Abilities.Count; i++)
        {
            if (solution.Charm.Abilities[i].Amount == 0)
                solution.Charm.Abilities.RemoveAt(i--);
        }

        if (solution.Charm.NumSlots == 0 && solution.Charm.Abilities.Count == 0)
            solution.Charm = null;
    }

    private static void AddExtraSkills(Solution solution, CalculationData data)
    {
        if (solution.TotalSlotsSpare == 0)
            return;

        foreach (var pair in solution.Abilities.ToList())
        {
            if (pair.Key == GameData.TorsoInc)
                continue;
            int value = pair.Value;
            int bad = 0;
            var current = pair.Key.GetSkill(value);
            if (current is not null && current.Best)
                continue;

            Decoration?[] decs =
            [
                null,
                GameData.GetBestDecoration(pair.Key, 1, data.Query.Hr, data.Query.ElderStar),
                GameData.GetBestDecoration(pair.Key, 2, data.Query.Hr, data.Query.ElderStar),
                GameData.GetBestDecoration(pair.Key, 3, data.Query.Hr, data.Query.ElderStar)
            ];

            for (int torsoSpare = solution.TorsoSlotsSpare; torsoSpare > 0;)
            {
                var deco = torsoSpare < decs.Length ? decs[torsoSpare] : null;
                if (deco is null || Detrimental(deco, data, solution.TorsoMultiplier))
                    break;
                if (deco.Abilities.Count > 1 && deco.Abilities[1].Ability.HasBad)
                {
                    if (bad + deco.Abilities[1].Amount * solution.TorsoMultiplier <= -10)
                        break;
                    bad += deco.Abilities[1].Amount * solution.TorsoMultiplier;
                }
                value += deco.Abilities[0].Amount * solution.TorsoMultiplier;
                torsoSpare -= deco.SlotsRequired;
            }

            int[] spare = [0, solution.SlotsSpare[1], solution.SlotsSpare[2], solution.SlotsSpare[3]];
            for (int size = 3; size >= 1; size--)
            {
                for (int i = 0; i < solution.SlotsSpare[size]; i++)
                {
                    spare[size]--;
                    int s = size;
                    while (s > 0)
                    {
                        var deco = s < decs.Length ? decs[s] : null;
                        if (deco is null || Detrimental(deco, data, 1))
                            break;
                        if (deco.Abilities.Count > 1 && deco.Abilities[1].Ability.HasBad)
                        {
                            if (bad + deco.Abilities[1].Amount <= -10)
                                break;
                            bad += deco.Abilities[1].Amount;
                        }
                        value += deco.Abilities[0].Amount;
                        s -= deco.SlotsRequired;
                    }
                    if (s >= 0 && s < spare.Length)
                        spare[s]++;
                }
                if (size == 3 && spare[3] != 0)
                {
                    spare[1] += spare[3];
                    spare[2] += spare[3];
                    spare[3] = 0;
                }
                if (size == 2 && spare[2] != 0)
                {
                    spare[1] += spare[2] * 2;
                    spare[2] = 0;
                }
            }

            var skill = pair.Key.GetSkill(value);
            if (skill is not null && skill != current)
                solution.PotentialExtraSkills.Add(skill);
        }
    }

    private static int Get(Dictionary<Ability, int> map, Ability ability) =>
        map.TryGetValue(ability, out int value) ? value : 0;

    private static void AddTo(Dictionary<Ability, int> map, Ability ability, int amount)
    {
        if (map.ContainsKey(ability))
            map[ability] += amount;
        else
            map[ability] = amount;
    }
}
