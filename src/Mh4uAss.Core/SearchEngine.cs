namespace Mh4uAss.Core;

public sealed class SearchProgress
{
    public int Completed { get; init; }
    public int Total { get; init; }
    public int SolutionsFound { get; init; }
}

public sealed class SearchResult
{
    public List<Solution> Solutions { get; } = [];
    public List<Solution> NoCharmSolutions { get; } = [];
    public Query? Query { get; set; }
    public bool Cancelled { get; set; }
}

public static class SearchEngine
{
    public const int MaxSolutions = 100000;

    public static Query CreateQuery(
        IEnumerable<Skill> skills,
        HunterType hunterType,
        Gender gender,
        int hr,
        int elderStar,
        int weaponSlots,
        AppOptions options)
    {
        var query = new Query
        {
            HunterType = hunterType,
            Gender = gender,
            Hr = hr,
            ElderStar = elderStar,
            WeaponSlotsAllowed = weaponSlots,
            IncludeArena = options.AllowArena,
            AllowBad = options.AllowBadSkills,
            AllowEvent = options.AllowEventArmor,
            AllowJapaneseDlc = options.AllowJapaneseDlc,
            AllowLowerTier = options.AllowLowerTierArmor,
            AllowExcavatedArmor = options.AllowExcavatedArmor,
            AllowExcavatedWeapons = options.AllowExcavatedWeapons,
            AddExtra = options.SpendSpareSlots,
            AllowGunnerHelms = options.AllowGunnerHelms
        };

        foreach (var skill in skills)
        {
            query.Skills.Add(skill);
            if (skill.IsTaunt)
                query.WantTaunt = true;
        }

        RelevantData.Fill(query);
        return query;
    }

    public static SearchResult Search(
        Query query,
        CharmSearchMode charmMode,
        CancellationToken cancellationToken = default,
        IProgress<SearchProgress>? progress = null)
    {
        var result = new SearchResult { Query = query };
        if (query.Skills.Count == 0)
            return result;

        var templates = BuildCharmTemplates(query, charmMode);
        var existing = new HashSet<string>(StringComparer.Ordinal);
        int total = Math.Max(1, templates.Count);
        int completed = 0;

        foreach (var template in templates)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                result.Cancelled = true;
                break;
            }

            foreach (var solution in SearchOneCharm(query, template, cancellationToken))
            {
                if (result.Solutions.Count >= MaxSolutions)
                {
                    result.Cancelled = true;
                    return result;
                }

                // Original HashArmor keys solutions by armor pieces only, then by charm name.
                string key = ArmorHash(solution) + "|" + (solution.Charm?.GetName() ?? "");
                if (!existing.Add(key))
                    continue;

                result.Solutions.Add(solution);
                if (solution.Charm is null)
                    result.NoCharmSolutions.Add(solution);
            }

            completed++;
            progress?.Report(new SearchProgress
            {
                Completed = completed,
                Total = total,
                SolutionsFound = result.Solutions.Count
            });
        }

        return result;
    }

    public static List<Charm?> BuildCharmTemplates(Query query, CharmSearchMode charmMode)
    {
        var templates = new List<Charm?>();
        if (charmMode == CharmSearchMode.MyCharms || charmMode == CharmSearchMode.OneSkill || charmMode == CharmSearchMode.TwoSkill)
        {
            if (charmMode != CharmSearchMode.None)
            {
                foreach (var ability in query.RelevantAbilities)
                {
                    if (ability == GameData.AutoGuard)
                    {
                        foreach (var charm in CharmDatabase.MyCharms)
                        {
                            if (charm.Abilities.Count == 1 && charm.Abilities[0].Ability == ability)
                            {
                                templates.Add(charm);
                                return templates;
                            }
                        }
                    }
                }
            }
        }

        switch (charmMode)
        {
            case CharmSearchMode.None:
                templates.Add(null);
                break;
            case CharmSearchMode.MyCharms:
                var optimal = new List<Charm>();
                foreach (var charm in CharmDatabase.MyCharms)
                    Charm.AddToOptimalList(optimal, charm);
                if (optimal.Count == 0)
                    templates.Add(null);
                else
                    templates.AddRange(optimal);
                break;
            case CharmSearchMode.Slotted:
                templates.Add(null);
                if (query.ElderStar > 2)
                    templates.Add(new Charm(1));
                if (query.Hr > 3)
                    templates.Add(new Charm(2));
                if (query.Hr > 4)
                    templates.Add(new Charm(3));
                break;
            case CharmSearchMode.OneSkill:
                templates.AddRange(CharmDatabase.GetCharms(query, false));
                break;
            case CharmSearchMode.TwoSkill:
                templates.AddRange(CharmDatabase.GetCharms(query, true));
                break;
        }

        return templates;
    }

    private static IEnumerable<Solution> SearchOneCharm(Query query, Charm? template, CancellationToken cancellationToken)
    {
        var heads = WithEmpty(query.RelevantArmor[0]);
        var bodies = WithEmpty(query.RelevantArmor[1]);
        var arms = WithEmpty(query.RelevantArmor[2]);
        var waists = WithEmpty(query.RelevantArmor[3]);
        var legs = WithEmpty(query.RelevantArmor[4]);
        var weapons = query.RelevantWeapons.Count == 0 ? new List<Weapon?> { null } : query.RelevantWeapons.Cast<Weapon?>().ToList();

        foreach (var head in heads)
        foreach (var body in bodies)
        foreach (var arm in arms)
        foreach (var waist in waists)
        foreach (var leg in legs)
        foreach (var weapon in weapons)
        {
            if (cancellationToken.IsCancellationRequested)
                yield break;

            var solution = new Solution
            {
                Weapon = weapon,
                Charm = template is null ? null : new Charm(template)
            };
            solution.Armors.Add(head);
            solution.Armors.Add(body);
            solution.Armors.Add(arm);
            solution.Armors.Add(waist);
            solution.Armors.Add(leg);

            bool matched;
            try
            {
                matched = solution.MatchesQuery(query);
            }
            catch
            {
                matched = false;
            }

            if (matched)
                yield return solution;
        }
    }

    private static List<Armor?> WithEmpty(List<Armor> armors) =>
        armors.Count == 0 ? [null] : armors.Cast<Armor?>().ToList();

    private static string ArmorHash(Solution solution)
    {
        var parts = solution.Armors.Select(a => a is null ? "-" : (a.Relic ? "r" + a.Index : a.Index.ToString()));
        return string.Join(",", parts);
    }
}

public sealed class AppOptions
{
    public bool AllowBadSkills { get; set; }
    public bool AllowArena { get; set; }
    public bool AllowEventArmor { get; set; } = true;
    public bool AllowJapaneseDlc { get; set; }
    public bool AllowLowerTierArmor { get; set; } = true;
    public bool AllowExcavatedArmor { get; set; } = true;
    public bool AllowExcavatedWeapons { get; set; } = true;
    public bool AllowGunnerHelms { get; set; } = true;
    public bool SpendSpareSlots { get; set; }
    public bool PrintDecorationNames { get; set; } = true;
    public bool SortSkillsAlphabetically { get; set; } = true;
    public bool ShowRequiredSkillPoints { get; set; }
    public int MaxResults { get; set; } = 1000;
}
