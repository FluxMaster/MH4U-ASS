using Avalonia.Controls;
using Avalonia.Interactivity;
using Mh4uAss.Core;

namespace Mh4uAss.App;

public partial class ManageEquipmentWindow : Window
{
    private readonly List<Ability> _weaponAbilities = [];
    private readonly List<Ability> _armorAbilities = [];

    public ManageEquipmentWindow()
    {
        InitializeComponent();
        Title = GameData.Strings.Basic(StringId.ManageEquipment);
        LblItemType.Text = GameData.Strings.Basic(StringId.ItemType);
        LblHunterType.Text = GameData.Strings.Basic(StringId.HunterType);
        LblSkill.Text = GameData.Strings.Basic(StringId.Skill);
        LblDefence.Text = GameData.Strings.Basic(StringId.Defence);
        BtnAdd.Content = GameData.Strings.Basic(StringId.AddNewGear);
        BtnDelete.Content = GameData.Strings.Basic(StringId.DeleteGear);
        BtnTrim.Content = GameData.Strings.Basic(StringId.TrimGear);
        BtnSave.Content = GameData.Strings.Basic(StringId.SaveGear);
        BtnClose.Content = GameData.Strings.Basic(StringId.Close);

        ItemTypeBox.Items.Add(GameData.Strings.Get(StringId.Weapon));
        ItemTypeBox.Items.Add(GameData.Strings.Get(StringId.Helm));
        ItemTypeBox.Items.Add(GameData.Strings.Get(StringId.Torso));
        ItemTypeBox.Items.Add(GameData.Strings.Get(StringId.Arms));
        ItemTypeBox.Items.Add(GameData.Strings.Get(StringId.Waist));
        ItemTypeBox.Items.Add(GameData.Strings.Get(StringId.Legs));
        HunterTypeBox.Items.Add(GameData.Strings.Get(StringId.Blademaster));
        HunterTypeBox.Items.Add(GameData.Strings.Get(StringId.Gunner));
        HunterTypeBox.Items.Add(GameData.Strings.Get(StringId.BothHunterTypes));
        ItemTypeBox.SelectedIndex = 0;
        HunterTypeBox.SelectedIndex = 0;

        foreach (var ability in GameData.Abilities)
        {
            if (ability.ExcavatedWeaponMax > 0)
                _weaponAbilities.Add(ability);
            if (ability.ExcavatedArmorMax > 0)
                _armorAbilities.Add(ability);
        }

        FillAbilities();
        RefreshList();
    }

    private void FillAbilities()
    {
        AbilityBox.Items.Clear();
        var source = ItemTypeBox.SelectedIndex == 0 ? _weaponAbilities : _armorAbilities;
        foreach (var ability in source)
            AbilityBox.Items.Add(ability.Name);
        if (AbilityBox.Items.Count > 0)
            AbilityBox.SelectedIndex = 0;
        UpdateAmountLimit();
    }

    private void UpdateAmountLimit()
    {
        var source = ItemTypeBox.SelectedIndex == 0 ? _weaponAbilities : _armorAbilities;
        if (AbilityBox.SelectedIndex < 0 || AbilityBox.SelectedIndex >= source.Count)
            return;
        var ability = source[AbilityBox.SelectedIndex];
        AmountBox.Maximum = ItemTypeBox.SelectedIndex == 0 ? ability.ExcavatedWeaponMax : ability.ExcavatedArmorMax;
        if ((AmountBox.Value ?? 1) > AmountBox.Maximum)
            AmountBox.Value = AmountBox.Maximum;
    }

    private void RefreshList()
    {
        GearList.Items.Clear();
        foreach (var weapon in ExcavatedGear.Weapons)
            GearList.Items.Add(weapon.GetName());
        foreach (var list in ExcavatedGear.Armor)
        {
            foreach (var armor in list)
                GearList.Items.Add(armor.Name);
        }
    }

    private void OnItemTypeChanged(object? sender, SelectionChangedEventArgs e) => FillAbilities();
    private void OnAbilityChanged(object? sender, SelectionChangedEventArgs e) => UpdateAmountLimit();

    private HunterType SelectedHunterType() => HunterTypeBox.SelectedIndex switch
    {
        1 => HunterType.Gunner,
        2 => HunterType.Both,
        _ => HunterType.Blademaster
    };

    private void OnAdd(object? sender, RoutedEventArgs e)
    {
        var source = ItemTypeBox.SelectedIndex == 0 ? _weaponAbilities : _armorAbilities;
        if (AbilityBox.SelectedIndex < 0 || AbilityBox.SelectedIndex >= source.Count)
            return;
        var ability = source[AbilityBox.SelectedIndex];
        int amount = (int)(AmountBox.Value ?? 1);
        if (ItemTypeBox.SelectedIndex == 0)
        {
            ExcavatedGear.Weapons.Add(new Weapon
            {
                Type = SelectedHunterType(),
                Ability = ability,
                AbilityAmount = amount,
                Defence = (int)(DefenceBox.Value ?? 0),
                Index = ExcavatedGear.Weapons.Count
            });
        }
        else
        {
            int slot = ItemTypeBox.SelectedIndex - 1;
            var armor = new Armor
            {
                Relic = true,
                Type = SelectedHunterType(),
                Defence = (int)(DefenceBox.Value ?? 0),
                MaxDefence = (int)(DefenceBox.Value ?? 0),
                FireRes = (int)(FireBox.Value ?? 0),
                WaterRes = (int)(WaterBox.Value ?? 0),
                IceRes = (int)(IceBox.Value ?? 0),
                ThunderRes = (int)(ThunderBox.Value ?? 0),
                DragonRes = (int)(DragonBox.Value ?? 0),
                Gender = Gender.Both,
                Index = ExcavatedGear.Armor[slot].Count
            };
            var pair = new AbilityPair { Ability = ability, Amount = amount };
            armor.Abilities.Add(pair);
            GameData.SetRelicName(armor, pair, slot);
            ExcavatedGear.Armor[slot].Add(armor);
        }

        ExcavatedGear.SaveCustom();
        RefreshList();
    }

    private void OnDelete(object? sender, RoutedEventArgs e)
    {
        int index = GearList.SelectedIndex;
        if (index < 0)
            return;
        if (index < ExcavatedGear.Weapons.Count)
        {
            ExcavatedGear.Weapons.RemoveAt(index);
        }
        else
        {
            index -= ExcavatedGear.Weapons.Count;
            foreach (var list in ExcavatedGear.Armor)
            {
                if (index < list.Count)
                {
                    list.RemoveAt(index);
                    break;
                }
                index -= list.Count;
            }
        }
        ExcavatedGear.SaveCustom();
        RefreshList();
    }

    private void OnTrim(object? sender, RoutedEventArgs e)
    {
        for (int i = 0; i < ExcavatedGear.Weapons.Count; i++)
        {
            for (int j = i + 1; j < ExcavatedGear.Weapons.Count; j++)
            {
                var a = ExcavatedGear.Weapons[i];
                var b = ExcavatedGear.Weapons[j];
                if (a.Ability == b.Ability && a.Type == b.Type)
                {
                    if (b.AbilityAmount >= a.AbilityAmount && b.Defence >= a.Defence)
                        ExcavatedGear.Weapons.RemoveAt(i--);
                    else if (a.AbilityAmount >= b.AbilityAmount && a.Defence >= b.Defence)
                        ExcavatedGear.Weapons.RemoveAt(j--);
                }
            }
        }

        foreach (var list in ExcavatedGear.Armor)
        {
            for (int i = 0; i < list.Count; i++)
            {
                for (int j = i + 1; j < list.Count; j++)
                {
                    if (list[i].Abilities[0].Ability == list[j].Abilities[0].Ability &&
                        list[j].Abilities[0].Amount >= list[i].Abilities[0].Amount &&
                        list[j].Defence >= list[i].Defence)
                    {
                        list.RemoveAt(i--);
                        break;
                    }
                }
            }
        }

        ExcavatedGear.SaveCustom();
        RefreshList();
    }

    private void OnSave(object? sender, RoutedEventArgs e) => ExcavatedGear.SaveCustom();

    private void OnClose(object? sender, RoutedEventArgs e)
    {
        ExcavatedGear.SaveCustom();
        Close();
    }
}
