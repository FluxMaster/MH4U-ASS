using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Mh4uAss.Core;

namespace Mh4uAss.App;

public partial class AdvancedSearchWindow : Window
{
    private readonly Query _query;
    private readonly List<CheckBox>[] _armorBoxes = [[], [], [], [], []];
    private readonly List<CheckBox> _decorationBoxes = [];

    public AdvancedSearchWindow() : this(new Query())
    {
    }

    public AdvancedSearchWindow(Query query)
    {
        _query = query;
        InitializeComponent();
        Title = GameData.Strings.Basic(StringId.AdvancedSearch);
        BtnSearch.Content = GameData.Strings.Basic(StringId.Search);
        BtnCancel.Content = GameData.Strings.Basic(StringId.Cancel);
        BuildLists();
    }

    private void BuildLists()
    {
        string[] headers =
        [
            GameData.Strings.Basic(StringId.Helm),
            GameData.Strings.Basic(StringId.Torso),
            GameData.Strings.Basic(StringId.Arms),
            GameData.Strings.Basic(StringId.Waist),
            GameData.Strings.Basic(StringId.Legs),
            "Decorations"
        ];

        for (int slot = 0; slot < 5; slot++)
        {
            var panel = CreateColumn(headers[slot], slot);
            foreach (var armor in _query.InferiorArmor[slot])
            {
                var box = new CheckBox
                {
                    Content = armor.Name,
                    IsChecked = _query.RelevantArmor[slot].Contains(armor),
                    Tag = armor
                };
                _armorBoxes[slot].Add(box);
                box.ContextRequested += OnArmorContextRequested;
                panel.Children.Add(box);
            }
        }

        var decoPanel = CreateColumn(headers[5], 5);
        foreach (var deco in _query.InferiorDecorations)
        {
            var box = new CheckBox
            {
                Content = deco.Name,
                IsChecked = _query.RelevantDecorations.Contains(deco),
                Tag = deco
            };
            _decorationBoxes.Add(box);
            decoPanel.Children.Add(box);
        }
    }

    private StackPanel CreateColumn(string header, int column)
    {
        var root = new DockPanel { Margin = new Avalonia.Thickness(4) };
        var buttons = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 4 };
        var none = new Button { Content = GameData.Strings.Basic(StringId.AdvancedNone), Tag = column };
        var def = new Button { Content = GameData.Strings.Basic(StringId.Default), Tag = column };
        none.Click += OnNone;
        def.Click += OnDefault;
        buttons.Children.Add(none);
        buttons.Children.Add(def);
        DockPanel.SetDock(buttons, Dock.Bottom);
        root.Children.Add(buttons);
        root.Children.Add(new ScrollViewer
        {
            Content = new StackPanel { Spacing = 2 }
        });
        var panel = (StackPanel)((ScrollViewer)root.Children[1]).Content!;
        panel.Children.Add(new TextBlock { Text = header, FontWeight = Avalonia.Media.FontWeight.Bold, Margin = new Avalonia.Thickness(0, 0, 0, 4) });
        Grid.SetColumn(root, column);
        ListsGrid.Children.Add(root);
        return panel;
    }

    private void OnNone(object? sender, RoutedEventArgs e)
    {
        int column = (int)((Button)sender!).Tag!;
        foreach (var box in BoxesFor(column))
            box.IsChecked = false;
    }

    private void OnDefault(object? sender, RoutedEventArgs e)
    {
        int column = (int)((Button)sender!).Tag!;
        if (column < 5)
        {
            for (int i = 0; i < _armorBoxes[column].Count; i++)
            {
                var armor = (Armor)_armorBoxes[column][i].Tag!;
                _armorBoxes[column][i].IsChecked = _query.RelevantArmor[column].Contains(armor) || armor.ForceEnable;
            }
        }
        else
        {
            for (int i = 0; i < _decorationBoxes.Count; i++)
            {
                var deco = (Decoration)_decorationBoxes[i].Tag!;
                _decorationBoxes[i].IsChecked = _query.RelevantDecorations.Contains(deco) || deco.ForceEnable;
            }
        }
    }

    private IEnumerable<CheckBox> BoxesFor(int column) =>
        column < 5 ? _armorBoxes[column] : _decorationBoxes;

    private void OnSearch(object? sender, RoutedEventArgs e)
    {
        for (int slot = 0; slot < 5; slot++)
        {
            _query.RelevantArmor[slot].Clear();
            foreach (var box in _armorBoxes[slot])
            {
                if (box.IsChecked == true)
                    _query.RelevantArmor[slot].Add((Armor)box.Tag!);
            }
        }

        _query.RelevantDecorations.Clear();
        foreach (var box in _decorationBoxes)
        {
            if (box.IsChecked == true)
                _query.RelevantDecorations.Add((Decoration)box.Tag!);
        }

        Close(true);
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);

    private async void OnArmorContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (sender is not CheckBox box || box.Tag is not Armor armor)
            return;
        var menu = new ContextMenu();
        var copy = new MenuItem { Header = armor.Name };
        copy.Click += async (_, _) => await ClipboardUtil.CopyAsync(this, armor.Name);
        menu.Items.Add(copy);
        if (!GameData.Strings.Japanese && armor.JapaneseName != armor.Name)
        {
            var japanese = new MenuItem { Header = armor.JapaneseName };
            japanese.Click += async (_, _) => await ClipboardUtil.CopyAsync(this, armor.JapaneseName);
            menu.Items.Add(japanese);
        }
        foreach (var part in armor.Components)
        {
            var material = new MenuItem { Header = $"{part.Amount}x {part.Material.Name}" };
            material.Click += async (_, _) => await ClipboardUtil.CopyAsync(this, part.Material.Name);
            menu.Items.Add(material);
        }
        bool female = _query.Gender == Gender.Female;
        var preview = ArmorPreview.ComposeSingle(armor, female);
        if (preview is not null)
        {
            var imageItem = new MenuItem { Header = new Image { Source = preview, Width = 175, Height = 195 } };
            menu.Items.Add(imageItem);
        }
        menu.Open(box);
        e.Handled = true;
        await Task.CompletedTask;
    }
}
