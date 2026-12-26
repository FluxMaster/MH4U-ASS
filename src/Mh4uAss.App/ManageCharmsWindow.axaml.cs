using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Mh4uAss.Core;

namespace Mh4uAss.App;

public partial class ManageCharmsWindow : Window
{
    private readonly List<Ability> _skill1 = [];
    private readonly List<Ability> _skill2 = [];
    private bool _updating;

    public ManageCharmsWindow()
    {
        InitializeComponent();
        Title = GameData.Strings.Basic(StringId.MyCharms);
        BtnAdd.Content = GameData.Strings.Basic(StringId.AddNewCharm);
        BtnSave.Content = GameData.Strings.Basic(StringId.SaveCharms);
        BtnReset.Content = GameData.Strings.Basic(StringId.ResetCharm);
        BtnDelete.Content = GameData.Strings.Basic(StringId.DeleteCharm);
        BtnDeleteAll.Content = GameData.Strings.Basic(StringId.DeleteAllCharms);
        BtnMoveUp.Content = GameData.Strings.Basic(StringId.MoveUp);
        BtnMoveDown.Content = GameData.Strings.Basic(StringId.MoveDown);
        BtnTrim.Content = GameData.Strings.Basic(StringId.TrimCharms);
        BtnImport.Content = GameData.Strings.Basic(StringId.Import);
        BtnSort1.Content = GameData.Strings.Basic(StringId.SortBySkill1);
        BtnSort2.Content = GameData.Strings.Basic(StringId.SortBySkill2);
        BtnClose.Content = GameData.Strings.Basic(StringId.Close);
        LblSlots.Text = GameData.Strings.Basic(StringId.Slots);
        FillFilters();
        RefreshList(-1);
    }

    private void FillFilters()
    {
        Filter1.Items.Clear();
        Filter2.Items.Clear();
        foreach (var tag in GameData.Tags)
        {
            Filter1.Items.Add(tag.Name);
            Filter2.Items.Add(tag.Name);
        }
        Filter1.SelectedIndex = 0;
        Filter2.SelectedIndex = 0;
        FillSkills();
    }

    private void FillSkills()
    {
        FillSkillBox(Skill1, _skill1, Filter1.SelectedIndex);
        FillSkillBox(Skill2, _skill2, Filter2.SelectedIndex);
    }

    private static void FillSkillBox(ComboBox box, List<Ability> map, int filter)
    {
        box.Items.Clear();
        map.Clear();
        box.Items.Add(GameData.Strings.Get(StringId.NoneBrackets));
        map.Add(null!);
        foreach (var ability in GameData.OrderedAbilities)
        {
            if (ability == GameData.TorsoInc)
                continue;
            if (filter == 1 && ability.Tags.Count != 0)
                continue;
            if (filter > 2 && filter < GameData.Tags.Count && !ability.Tags.Contains(GameData.Tags[filter]))
                continue;
            map.Add(ability);
            box.Items.Add(ability.Name);
        }
        box.SelectedIndex = 0;
    }

    private void RefreshList(int select)
    {
        CharmList.Items.Clear();
        foreach (var charm in CharmDatabase.MyCharms)
            CharmList.Items.Add(charm.GetName());
        if (select >= 0 && select < CharmList.Items.Count)
            CharmList.SelectedIndex = select;
    }

    private void OnFilterChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_updating)
            FillSkills();
    }

    private void OnCharmSelected(object? sender, SelectionChangedEventArgs e)
    {
        int index = CharmList.SelectedIndex;
        if (index < 0 || index >= CharmDatabase.MyCharms.Count)
            return;
        LoadCharm(CharmDatabase.MyCharms[index]);
    }

    private void LoadCharm(Charm charm)
    {
        _updating = true;
        SlotsBox.Value = charm.NumSlots;
        SelectAbility(Skill1, _skill1, charm.Abilities.ElementAtOrDefault(0));
        SelectAbility(Skill2, _skill2, charm.Abilities.ElementAtOrDefault(1));
        Amount1.Value = charm.Abilities.ElementAtOrDefault(0)?.Amount ?? 0;
        Amount2.Value = charm.Abilities.ElementAtOrDefault(1)?.Amount ?? 0;
        UpdateLegality(charm);
        _updating = false;
    }

    private static void SelectAbility(ComboBox box, List<Ability> map, AbilityPair? pair)
    {
        if (pair is null)
        {
            box.SelectedIndex = 0;
            return;
        }
        int index = map.IndexOf(pair.Ability);
        box.SelectedIndex = index >= 0 ? index : 0;
    }

    private Charm ReadEditor()
    {
        var charm = new Charm((int)(SlotsBox.Value ?? 0)) { Custom = true };
        if (Skill1.SelectedIndex > 0)
            charm.Abilities.Add(new AbilityPair { Ability = _skill1[Skill1.SelectedIndex], Amount = (int)(Amount1.Value ?? 0) });
        if (Skill2.SelectedIndex > 0)
            charm.Abilities.Add(new AbilityPair { Ability = _skill2[Skill2.SelectedIndex], Amount = (int)(Amount2.Value ?? 0) });
        return charm;
    }

    private void UpdateLegality(Charm charm)
    {
        LegalityText.Text = CharmDatabase.CharmIsLegal(charm) ? "" : GameData.Strings.Get(StringId.Cheater);
    }

    private void OnAdd(object? sender, RoutedEventArgs e)
    {
        var charm = ReadEditor();
        UpdateLegality(charm);
        CharmDatabase.MyCharms.Add(charm);
        RefreshList(CharmDatabase.MyCharms.Count - 1);
    }

    private void OnSave(object? sender, RoutedEventArgs e)
    {
        int index = CharmList.SelectedIndex;
        if (index < 0)
            return;
        var charm = ReadEditor();
        UpdateLegality(charm);
        CharmDatabase.MyCharms[index] = charm;
        CharmDatabase.SaveCustom();
        RefreshList(index);
    }

    private void OnReset(object? sender, RoutedEventArgs e)
    {
        SlotsBox.Value = 0;
        Skill1.SelectedIndex = 0;
        Skill2.SelectedIndex = 0;
        Amount1.Value = 0;
        Amount2.Value = 0;
        LegalityText.Text = "";
    }

    private void OnDelete(object? sender, RoutedEventArgs e)
    {
        int index = CharmList.SelectedIndex;
        if (index < 0)
            return;
        CharmDatabase.MyCharms.RemoveAt(index);
        CharmDatabase.SaveCustom();
        RefreshList(Math.Min(index, CharmDatabase.MyCharms.Count - 1));
    }

    private void OnDeleteAll(object? sender, RoutedEventArgs e)
    {
        CharmDatabase.MyCharms.Clear();
        CharmDatabase.SaveCustom();
        RefreshList(-1);
    }

    private void OnMoveUp(object? sender, RoutedEventArgs e) => Move(-1);
    private void OnMoveDown(object? sender, RoutedEventArgs e) => Move(1);

    private void Move(int delta)
    {
        int index = CharmList.SelectedIndex;
        int target = index + delta;
        if (index < 0 || target < 0 || target >= CharmDatabase.MyCharms.Count)
            return;
        (CharmDatabase.MyCharms[index], CharmDatabase.MyCharms[target]) = (CharmDatabase.MyCharms[target], CharmDatabase.MyCharms[index]);
        RefreshList(target);
    }

    private void OnTrim(object? sender, RoutedEventArgs e)
    {
        foreach (var ability in GameData.Abilities)
            ability.Relevant = true;
        var kept = new List<Charm>();
        foreach (var charm in CharmDatabase.MyCharms)
            Charm.AddToOptimalList(kept, charm);
        CharmDatabase.MyCharms.Clear();
        CharmDatabase.MyCharms.AddRange(kept);
        CharmDatabase.SaveCustom();
        RefreshList(CharmDatabase.MyCharms.Count > 0 ? 0 : -1);
    }

    private void OnSort1(object? sender, RoutedEventArgs e)
    {
        CharmDatabase.MyCharms.Sort((a, b) => string.Compare(SkillName(a, 0), SkillName(b, 0), StringComparison.CurrentCulture));
        RefreshList(0);
    }

    private void OnSort2(object? sender, RoutedEventArgs e)
    {
        CharmDatabase.MyCharms.Sort((a, b) => string.Compare(SkillName(a, 1), SkillName(b, 1), StringComparison.CurrentCulture));
        RefreshList(0);
    }

    private static string SkillName(Charm charm, int index) =>
        index < charm.Abilities.Count ? charm.Abilities[index].Ability.Name : "";

    private async void OnImport(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = GameData.Strings.Get(StringId.ImportCharmsFromSaveData),
            AllowMultiple = false
        });
        if (files.Count == 0)
            return;
        var charms = SaveImport.LoadCharmsFromFile(files[0].Path.LocalPath);
        var dialog = new ImportCharmsWindow(charms);
        var accepted = await dialog.ShowDialog<bool>(this);
        if (!accepted)
            return;
        if (dialog.DeleteExisting)
            CharmDatabase.MyCharms.Clear();
        CharmDatabase.MyCharms.AddRange(dialog.SelectedCharms);
        CharmDatabase.SaveCustom();
        RefreshList(CharmDatabase.MyCharms.Count > 0 ? 0 : -1);
    }

    private void OnClose(object? sender, RoutedEventArgs e)
    {
        CharmDatabase.SaveCustom();
        Close();
    }
}
