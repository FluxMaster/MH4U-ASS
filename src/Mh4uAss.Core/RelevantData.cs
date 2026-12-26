namespace Mh4uAss.Core;

public static class RelevantData
{
    public static void Fill(Query query)
    {
        query.RelevantAbilities.Clear();
        query.RelevantDecorations.Clear();
        query.InferiorDecorations.Clear();
        query.TauntDecorations.Clear();
        query.RelevantWeapons.Clear();
        for (int i = 0; i < 5; i++)
        {
            query.RelevantArmor[i].Clear();
            query.InferiorArmor[i].Clear();
        }

        foreach (var ability in GameData.Abilities)
            ability.Relevant = false;
        foreach (var skill in query.Skills)
            skill.AutoDisabled = false;

        foreach (var skill in query.Skills)
        {
            if (!skill.IsTaunt)
            {
                query.RelevantAbilities.Add(skill.Ability);
                skill.Ability.Relevant = true;
            }

            if (GameData.CompoundSkills.TryGetValue(skill, out var subskills))
            {
                foreach (var sub in subskills)
                    sub.AutoDisabled = true;
            }
        }

        GameData.RecheckEfficientDecorations(query);
        CollectDecorations(query);

        var dangerSkills = new List<Ability>();
        for (int i = 0; i < 5; i++)
        {
            int maxSlots = 0;
            CollectArmor(query, query.RelevantArmor[i], GameData.Armors[i], query.InferiorArmor[i], dangerSkills, ref maxSlots);
            if (query.AllowExcavatedArmor)
                CollectArmor(query, query.RelevantArmor[i], ExcavatedGear.Armor[i], query.InferiorArmor[i], dangerSkills, ref maxSlots);
        }

        if (query.WeaponSlotsAllowed == 0 && query.AllowExcavatedWeapons)
        {
            foreach (var weapon in ExcavatedGear.Weapons)
            {
                if (weapon.Ability is not null && query.RelevantAbilities.Contains(weapon.Ability))
                    AddWeapon(query.RelevantWeapons, weapon, query.RelevantAbilities);
            }
        }
    }

    private static void CollectDecorations(Query query)
    {
        foreach (var skill in query.Skills)
        {
            if (!GameData.DecorationsByAbility.TryGetValue(skill.Ability, out var list) || skill.IsTaunt)
                continue;
            foreach (var decoration in list)
            {
                if (decoration.MatchesQuery(query))
                    AddDecoration(query.RelevantDecorations, decoration, query.RelevantAbilities, query.InferiorDecorations, false, query.WantTaunt);
            }
        }

        if (!query.WantTaunt)
            return;

        foreach (var decoration in GameData.Decorations)
        {
            if (decoration.SlotsRequired == 1 &&
                decoration.Abilities.Count == 2 &&
                decoration.Abilities[1].Ability == GameData.Sense &&
                decoration.Abilities[1].Amount < 0)
            {
                if ((decoration.Hr > query.Hr && decoration.ElderStar > query.ElderStar) ||
                    (decoration.IsEvent && !query.AllowEvent))
                    continue;
                query.TauntDecorations.Add(decoration);
            }
        }
    }

    private static void CollectArmor(Query query, List<Armor> relevant, List<Armor> source, List<Armor> inferior, List<Ability> dangerSkills, ref int maxSlots)
    {
        bool needSlotOnly = true;
        foreach (var armor in source)
        {
            if (!armor.MatchesQuery(query, dangerSkills, maxSlots))
                continue;

            if (armor.NumSlots > maxSlots)
            {
                maxSlots = armor.NumSlots;
                needSlotOnly = armor.NoSkills;
            }
            else if (armor.NumSlots == maxSlots && !armor.NoSkills)
            {
                needSlotOnly = false;
            }

            AddArmor(relevant, armor, query.RelevantAbilities, inferior, false, query.WantTaunt);
        }

        for (int i = 0; i < inferior.Count; i++)
        {
            var armor = inferior[i];
            if (armor.NoSkills && (armor.NumSlots < maxSlots || (armor.NumSlots == maxSlots && !needSlotOnly)))
                inferior.RemoveAt(i--);
        }
    }

    public static void AddArmor(List<Armor> list, Armor armor, List<Ability> relevantAbilities, List<Armor>? inferior, bool advanced, bool wantTaunt)
    {
        if (advanced && armor.ForceDisable)
            return;

        bool mayRemoveSelf = !advanced || !armor.ForceEnable;
        for (int i = 0; i < list.Count; i++)
        {
            if (armor.IsBetterThan(list[i], relevantAbilities, wantTaunt))
            {
                bool mayRemove = !advanced || !list[i].ForceEnable;
                if (mayRemove && (armor.Danger is null || armor.Danger == list[i].Danger) && !list[i].IsBetterThan(armor, relevantAbilities, wantTaunt))
                    list.RemoveAt(i--);
            }
            else if (mayRemoveSelf && (list[i].Danger is null || list[i].Danger == armor.Danger) && list[i].IsBetterThan(armor, relevantAbilities, wantTaunt))
            {
                inferior?.Add(armor);
                return;
            }
        }

        list.Add(armor);
        inferior?.Add(armor);
    }

    public static void AddDecoration(List<Decoration> list, Decoration item, List<Ability> relevantAbilities, List<Decoration> inferior, bool advanced, bool wantTaunt)
    {
        if (advanced && item.ForceDisable)
            return;

        bool mayRemoveSelf = !advanced || !item.ForceEnable;
        for (int i = 0; i < list.Count; i++)
        {
            if (item.IsBetterThan(list[i], relevantAbilities))
            {
                bool mayRemove = !advanced || !list[i].ForceEnable;
                if (mayRemove && !list[i].IsBetterThan(item, relevantAbilities))
                    list.RemoveAt(i--);
            }
            else if (mayRemoveSelf && list[i].IsBetterThan(item, relevantAbilities))
            {
                return;
            }
        }

        list.Add(item);
        inferior.Add(item);
    }

    private static void AddWeapon(List<Weapon> list, Weapon item, List<Ability> relevantAbilities)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (item.IsBetterThan(list[i], relevantAbilities))
            {
                if (!list[i].IsBetterThan(item, relevantAbilities))
                    list.RemoveAt(i--);
            }
            else if (list[i].IsBetterThan(item, relevantAbilities))
            {
                return;
            }
        }
        list.Add(item);
    }
}
