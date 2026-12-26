using System.Text;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Mh4uAss.Core;

namespace Mh4uAss.App;

public partial class SkillHelpWindow : Window
{
    private readonly bool _alphabetic;
    private readonly List<Skill> _skills = [];
    private readonly List<Ability> _abilities = [];
    private readonly List<Armor> _listedArmors = [];
    private readonly List<int> _listedArmorSlots = [];
    private int _armorListBegin = -1;

    public SkillHelpWindow() : this(true)
    {
    }

    public SkillHelpWindow(bool alphabetic)
    {
        _alphabetic = alphabetic;
        InitializeComponent();
        Title = GameData.Strings.Basic(StringId.SkillHelp);
        RadioSkills.Content = GameData.Strings.Basic(StringId.SkillsHelp);
        RadioTrees.Content = GameData.Strings.Basic(StringId.SkillTrees);
        foreach (var skill in GameData.Skills)
        {
            if (skill.PointsRequired > 0)
                _skills.Add(skill);
        }
        _abilities.AddRange(GameData.Abilities);
        if (_alphabetic)
        {
            _skills.Sort((a, b) => a.Order.CompareTo(b.Order));
            _abilities.Sort((a, b) => a.Order.CompareTo(b.Order));
        }
        FillList();
    }

    private void FillList()
    {
        HelpList.Items.Clear();
        if (RadioSkills.IsChecked == true)
        {
            foreach (var skill in _skills)
                HelpList.Items.Add(skill.Name);
        }
        else
        {
            foreach (var ability in _abilities)
                HelpList.Items.Add(ability.Name);
        }
        if (HelpList.Items.Count > 0)
            HelpList.SelectedIndex = 0;
    }

    private void OnModeChanged(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (HelpList is not null)
            FillList();
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        int index = HelpList.SelectedIndex;
        if (index < 0)
            return;
        Ability? ability = RadioSkills.IsChecked == true
            ? (index < _skills.Count ? _skills[index].Ability : null)
            : (index < _abilities.Count ? _abilities[index] : null);
        if (ability is null)
            return;
        DescriptionBox.Text = BuildDescription(ability);
        ArmorPreviewImage.Source = null;
    }

    private string BuildDescription(Ability ability)
    {
        _listedArmors.Clear();
        _listedArmorSlots.Clear();
        var sb = new StringBuilder();
        if (ability == GameData.TorsoInc)
        {
            sb.AppendLine(GameData.TorsoIncDescription);
        }
        else
        {
            sb.AppendLine(ability.Name);
            sb.AppendLine();
            foreach (var pair in ability.Skills.OrderBy(p => p.Key))
            {
                if (pair.Key > 0)
                    sb.Append('+');
                sb.Append(pair.Key).Append(": ").Append(pair.Value.Name).Append(".  ").AppendLine(pair.Value.Description);
            }
        }

        sb.AppendLine();
        sb.AppendLine(GameData.Strings.Get(StringId.ArmorsWithSkill));
        _armorListBegin = sb.ToString().Count(c => c == '\n');
        for (int i = 0; i < 5; i++)
        {
            foreach (var armor in GameData.Armors[i])
            {
                if (armor.Abilities.Any(p => p.Ability == ability))
                {
                    sb.AppendLine(armor.Name);
                    _listedArmors.Add(armor);
                    _listedArmorSlots.Add(i);
                }
            }
        }
        return sb.ToString();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(DescriptionBox).Properties.IsRightButtonPressed)
            return;
        Armor? armor = ArmorAtCaret();
        if (armor is null)
            return;
        ArmorPreviewImage.Source = ArmorPreview.ComposeSingle(armor, armor.Gender == Gender.Female);
        var menu = new ContextMenu();
        var copy = new MenuItem { Header = armor.Name };
        copy.Click += async (_, _) => await ClipboardUtil.CopyAsync(this, armor.Name);
        menu.Items.Add(copy);
        foreach (var part in armor.Components)
        {
            var material = new MenuItem { Header = $"{part.Amount}x {part.Material.Name}" };
            material.Click += async (_, _) => await ClipboardUtil.CopyAsync(this, part.Material.Name);
            menu.Items.Add(material);
        }
        menu.Open(DescriptionBox);
        e.Handled = true;
    }

    private Armor? ArmorAtCaret()
    {
        string text = DescriptionBox.Text ?? "";
        int caret = Math.Clamp(DescriptionBox.CaretIndex, 0, text.Length);
        int line = text[..caret].Count(c => c == '\n');
        int index = line - _armorListBegin;
        if (index < 0 || index >= _listedArmors.Count)
            return null;
        return _listedArmors[index];
    }
}
