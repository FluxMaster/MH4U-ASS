using Avalonia.Controls;
using Avalonia.Interactivity;
using Mh4uAss.Core;

namespace Mh4uAss.App;

public partial class ImportCharmsWindow : Window
{
    private readonly List<Charm> _charms;
    private readonly List<CheckBox> _boxes = [];

    public List<Charm> SelectedCharms { get; } = [];
    public bool DeleteExisting => DeleteExistingBox.IsChecked == true;

    public ImportCharmsWindow() : this([])
    {
    }

    public ImportCharmsWindow(List<Charm> charms)
    {
        _charms = charms;
        InitializeComponent();
        Title = GameData.Strings.Get(StringId.ImportCharmsFromSaveData);
        BtnSelectBest.Content = GameData.Strings.Basic(StringId.SelectBest);
        BtnSelectNone.Content = GameData.Strings.Basic(StringId.SelectNone);
        BtnSort.Content = GameData.Strings.Basic(StringId.Sort);
        BtnImport.Content = GameData.Strings.Basic(StringId.Import);
        BtnCancel.Content = GameData.Strings.Basic(StringId.Cancel);
        DeleteExistingBox.Content = GameData.Strings.Get(StringId.DeleteExistingCharms);
        Refresh();
        OnSelectBest(null, new RoutedEventArgs());
    }

    private void Refresh()
    {
        CharmList.Items.Clear();
        _boxes.Clear();
        foreach (var charm in _charms)
        {
            var box = new CheckBox { Content = charm.GetName(), Tag = charm };
            _boxes.Add(box);
            CharmList.Items.Add(box);
        }
    }

    private void OnSelectBest(object? sender, RoutedEventArgs e)
    {
        var best = SaveImport.SelectBest(_charms);
        foreach (var box in _boxes)
            box.IsChecked = best.Contains((Charm)box.Tag!);
    }

    private void OnSelectNone(object? sender, RoutedEventArgs e)
    {
        foreach (var box in _boxes)
            box.IsChecked = false;
    }

    private void OnSort(object? sender, RoutedEventArgs e)
    {
        _charms.Sort((a, b) => string.Compare(a.GetName(), b.GetName(), StringComparison.CurrentCulture));
        Refresh();
        OnSelectBest(null, new RoutedEventArgs());
    }

    private void OnImport(object? sender, RoutedEventArgs e)
    {
        SelectedCharms.Clear();
        foreach (var box in _boxes)
        {
            if (box.IsChecked == true)
                SelectedCharms.Add((Charm)box.Tag!);
        }
        Close(true);
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
