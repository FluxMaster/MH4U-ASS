namespace Mh4uAss.Core;

public static class ExcavatedGear
{
    public static List<Weapon> Weapons { get; } = [];
    public static List<Armor>[] Armor { get; private set; } = [[], [], [], [], []];

    public static string GearPath => Path.Combine(GameData.DataRoot, "mygear.txt");

    public static bool LoadCustom()
    {
        Weapons.Clear();
        Armor = [[], [], [], [], []];
        if (!File.Exists(GearPath))
            return true;

        foreach (string raw in File.ReadLines(GearPath))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#')
                continue;

            try
            {
                var split = TextUtil.SplitCsv(line);
                if (GameData.Strings.English && split.Count > 3)
                    split[3] = CharmDatabase.FixTypos(split[3]);

                int type = int.Parse(split[0]);
                if (type == 5)
                {
                    var weapon = new Weapon
                    {
                        Type = (HunterType)int.Parse(split[1]),
                        AbilityAmount = int.Parse(split[2]),
                        Ability = GameData.FindAbility(split[3]),
                        Defence = split.Count > 4 ? int.Parse(split[4]) : 0,
                        Index = Weapons.Count
                    };
                    if (weapon.Ability is null)
                        return false;
                    Weapons.Add(weapon);
                }
                else
                {
                    var ability = GameData.FindAbility(split[3]);
                    if (ability is null)
                        return false;
                    var armor = new Mh4uAss.Core.Armor
                    {
                        Relic = true,
                        Type = (HunterType)int.Parse(split[1]),
                        Defence = int.Parse(split[4]),
                        MaxDefence = int.Parse(split[4]),
                        FireRes = int.Parse(split[5]),
                        WaterRes = int.Parse(split[6]),
                        IceRes = int.Parse(split[7]),
                        ThunderRes = int.Parse(split[8]),
                        DragonRes = int.Parse(split[9]),
                        Gender = Gender.Both,
                        Index = Armor[type].Count
                    };
                    var pair = new AbilityPair { Ability = ability, Amount = int.Parse(split[2]) };
                    armor.Abilities.Add(pair);
                    GameData.SetRelicName(armor, pair, type);
                    Armor[type].Add(armor);
                }
            }
            catch
            {
                return false;
            }
        }

        return true;
    }

    public static void SaveCustom()
    {
        using var writer = new StreamWriter(GearPath);
        foreach (var weapon in Weapons)
        {
            writer.Write("5,");
            writer.Write((int)weapon.Type + ",");
            writer.Write(weapon.AbilityAmount + ",");
            writer.Write(weapon.Ability?.Name + ",");
            writer.Write(weapon.Defence);
            writer.WriteLine();
        }

        for (int i = 0; i < Armor.Length; i++)
        {
            foreach (var armor in Armor[i])
            {
                writer.Write(i + ",");
                writer.Write((int)armor.Type + ",");
                writer.Write(armor.Abilities[0].Amount + ",");
                writer.Write(armor.Abilities[0].Ability.Name + ",");
                writer.Write(armor.Defence + ",");
                writer.Write(armor.FireRes + ",");
                writer.Write(armor.WaterRes + ",");
                writer.Write(armor.IceRes + ",");
                writer.Write(armor.ThunderRes + ",");
                writer.Write(armor.DragonRes);
                writer.WriteLine();
            }
        }
    }
}
