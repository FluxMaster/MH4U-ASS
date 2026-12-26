using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Mh4uAss.Core;

namespace Mh4uAss.App;

public partial class MainWindow : Window
{
    private const int SkillSlots = 7;
    private readonly SkillRow[] _bladeRows = new SkillRow[SkillSlots];
    private readonly SkillRow[] _gunnerRows = new SkillRow[SkillSlots];
    private readonly List<string> _languages = [];
    private AppSettings _settings = new();
    private SearchResult? _lastResult;
    private Query? _lastQuery;
    private CancellationTokenSource? _searchCts;
    private bool _updatingUi;
    private FindWindow? _findDialog;
    private int _findStart;
    private int _findLength;

    public MainWindow()
    {
        InitializeComponent();
        Opened += OnOpened;
        Closing += (_, _) => SaveCurrentSettings();
        KeyDown += OnWindowKeyDown;
        ResultsGrid.ContextRequested += OnResultsContextRequested;
        SolutionDetails.KeyDown += OnDetailsKeyDown;
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        _settings = SettingsStore.Load(SettingsPath());
        BuildSkillRows();
        BuildLanguageMenu();
        ApplySettingsToUi();
        LoadLanguage(ResolveLanguage());
        RefreshSkillCombos();
        RestoreSkillSelections();
        RestoreSavedResults();
        StatusText.Text = _lastResult is null ? "Data loaded." : StatusText.Text;
    }

    private void BuildSkillRows()
    {
        for (int i = 0; i < SkillSlots; i++)
        {
            _bladeRows[i] = CreateSkillRow(true, i);
            _gunnerRows[i] = CreateSkillRow(false, i);
            BladeSkillPanel.Children.Add(_bladeRows[i].Panel);
            GunnerSkillPanel.Children.Add(_gunnerRows[i].Panel);
        }
    }

    private SkillRow CreateSkillRow(bool blade, int index)
    {
        var filter = new ComboBox { MinWidth = 120, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
        var skill = new ComboBox { MinWidth = 180, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
        filter.SelectionChanged += (_, _) =>
        {
            if (!_updatingUi)
                Avalonia.Threading.Dispatcher.UIThread.Post(RefreshSkillCombos);
        };
        skill.SelectionChanged += (_, _) =>
        {
            if (!_updatingUi)
                Avalonia.Threading.Dispatcher.UIThread.Post(() => OnSkillChanged(blade, index));
        };
        var panel = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("132,*"),
            ColumnSpacing = 8
        };
        Grid.SetColumn(skill, 1);
        panel.Children.Add(filter);
        panel.Children.Add(skill);
        return new SkillRow(filter, skill, panel);
    }

    private void BuildLanguageMenu()
    {
        MenuLanguage.Items.Clear();
        _languages.Clear();
        foreach (string language in GameData.AvailableLanguages())
        {
            _languages.Add(language);
            var item = new MenuItem { Header = language, Tag = language };
            item.Click += (_, _) =>
            {
                LoadLanguage(language);
                RefreshSkillCombos();
                ApplyLanguageStrings();
            };
            MenuLanguage.Items.Add(item);
        }
    }

    private string ResolveLanguage()
    {
        if (_settings.LanguageIndex >= 0 && _settings.LanguageIndex < _languages.Count)
            return _languages[_settings.LanguageIndex];
        return _languages.Contains("English") ? "English" : _languages.FirstOrDefault() ?? "English";
    }

    private void LoadLanguage(string language)
    {
        GameData.LoadLanguage(language);
        CharmDatabase.LoadCustom();
        ExcavatedGear.LoadCustom();
        ApplyLanguageStrings();
        Title = "Athena's ASS for MH4G and MH4U";
    }

    private void ApplyLanguageStrings()
    {
        var s = GameData.Strings;
        MenuFile.Header = s.Basic(StringId.File);
        MenuOptions.Header = s.Basic(StringId.Options);
        MenuLanguage.Header = s.Basic(StringId.Language);
        MenuHelp.Header = s.Basic(StringId.Help);
        MenuLoad.Header = s.Basic(StringId.LoadData);
        MenuSave.Header = s.Basic(StringId.SaveData);
        MenuSaveCharms.Header = s.Basic(StringId.SaveCharms);
        MenuExit.Header = s.Basic(StringId.Exit);
        MenuClearSettings.Header = s.Basic(StringId.ClearSettings);
        OptBadSkills.Header = s.Basic(StringId.AllowBadSkills);
        OptArena.Header = s.Basic(StringId.AllowArena);
        OptEvent.Header = s.Basic(StringId.AllowEventArmor);
        OptJapaneseDlc.Header = s.Basic(StringId.AllowJapaneseOnlyDlc);
        OptLowerTier.Header = s.Basic(StringId.AllowLowerTierArmor);
        OptShowPoints.Header = s.Basic(StringId.ShowRequiredSkillPoints);
        OptSortSkills.Header = s.Basic(StringId.SortSkillsAlphabetically);
        OptExcavatedArmor.Header = s.Basic(StringId.AllowExcavatedArmor);
        OptExcavatedWeapons.Header = s.Basic(StringId.AllowExcavatedWeapons);
        OptGunnerHelms.Header = s.Basic(StringId.AllowGunnerHelms);
        OptSpendSlots.Header = s.Basic(StringId.SpendSpareSlots);
        OptPrintDecoNames.Header = s.Basic(StringId.PrintDecoNames);
        MenuMaxResults.Header = s.Basic(StringId.MaxResults);
        MenuSkillHelp.Header = s.Basic(StringId.SkillHelp);
        MenuAbout.Header = s.Basic(StringId.About);
        MenuUpdates.Header = s.Basic(StringId.CheckForUpdates);
        MenuDonate.Header = s.Basic(StringId.Donate);
        BtnQuickSearch.Content = s.Basic(StringId.QuickSearch);
        BtnAdvancedSearch.Content = s.Basic(StringId.AdvancedSearch);
        BtnCancel.Content = s.Basic(StringId.Cancel);
        BtnMyCharms.Content = s.Basic(StringId.MyCharms);
        BtnMyEquipment.Content = s.Basic(StringId.MyEquipment);
        RadioMale.Content = s.Basic(StringId.Male);
        RadioFemale.Content = s.Basic(StringId.Female);
        TabBlademaster.Header = s.Basic(StringId.Blademaster);
        TabGunner.Header = s.Basic(StringId.Gunner);
        LblHr.Text = s.Basic(StringId.Hr);
        LblVillage.Text = s.Basic(StringId.VillageQuests);
        LblSlots.Text = s.Basic(StringId.MaxWeaponSlots);
        LblCharms.Text = s.Basic(StringId.Charms);
        LblSort.Text = s.Basic(StringId.Sort);

        int charmIndex = CharmModeBox.SelectedIndex;
        CharmModeBox.Items.Clear();
        CharmModeBox.Items.Add(s.Get(StringId.UseNoCharms));
        CharmModeBox.Items.Add(s.Get(StringId.UseOnlyMyCharms));
        CharmModeBox.Items.Add(s.Get(StringId.UseOnlySlottedCharms));
        CharmModeBox.Items.Add(s.Get(StringId.UseUpToOneSkillCharms));
        CharmModeBox.Items.Add(s.Get(StringId.UseOnlyTwoSkillCharms));
        CharmModeBox.SelectedIndex = charmIndex < 0 ? 2 : charmIndex;

        int sortIndex = SortBox.SelectedIndex;
        SortBox.Items.Clear();
        SortBox.Items.Add(s.Basic(StringId.SortByNone));
        SortBox.Items.Add(s.Get(StringId.DragonRes));
        SortBox.Items.Add(s.Get(StringId.FireRes));
        SortBox.Items.Add(s.Get(StringId.IceRes));
        SortBox.Items.Add(s.Get(StringId.ThunderRes));
        SortBox.Items.Add(s.Get(StringId.WaterRes));
        SortBox.Items.Add(s.Get(StringId.BaseDefence));
        SortBox.Items.Add(s.Get(StringId.MaxDefence));
        SortBox.Items.Add(s.Get(StringId.Difficulty));
        SortBox.Items.Add(s.Get(StringId.Rarity));
        SortBox.Items.Add(s.Get(StringId.SortSlotsSpare));
        SortBox.Items.Add(s.Get(StringId.SortFamily));
        SortBox.Items.Add(s.Get(StringId.SortExtraSkills));
        SortBox.SelectedIndex = Math.Max(0, sortIndex);
    }

    private void ApplySettingsToUi()
    {
        _updatingUi = true;
        HunterTabs.SelectedIndex = _settings.HunterTypeIndex;
        RadioMale.IsChecked = _settings.Male;
        RadioFemale.IsChecked = !_settings.Male;
        HrBox.Value = _settings.Hr;
        VillageBox.Value = _settings.ElderStar;
        WeaponSlotsBox.Value = _settings.WeaponSlots;
        MaxResultsBox.Text = _settings.MaxResults.ToString();
        OptBadSkills.IsChecked = _settings.Options.AllowBadSkills;
        OptArena.IsChecked = _settings.Options.AllowArena;
        OptEvent.IsChecked = _settings.Options.AllowEventArmor;
        OptJapaneseDlc.IsChecked = _settings.Options.AllowJapaneseDlc;
        OptLowerTier.IsChecked = _settings.Options.AllowLowerTierArmor;
        OptExcavatedArmor.IsChecked = _settings.Options.AllowExcavatedArmor;
        OptExcavatedWeapons.IsChecked = _settings.Options.AllowExcavatedWeapons;
        OptGunnerHelms.IsChecked = _settings.Options.AllowGunnerHelms;
        OptSpendSlots.IsChecked = _settings.Options.SpendSpareSlots;
        OptPrintDecoNames.IsChecked = _settings.Options.PrintDecorationNames;
        OptSortSkills.IsChecked = _settings.Options.SortSkillsAlphabetically;
        OptShowPoints.IsChecked = _settings.Options.ShowRequiredSkillPoints;
        CharmModeBox.SelectedIndex = _settings.CharmModeIndex;
        SortBox.SelectedIndex = _settings.SortIndex;
        _updatingUi = false;
    }

    private void RestoreSkillSelections()
    {
        _updatingUi = true;
        RestoreRows(_bladeRows, _settings.BlademasterFilters, _settings.BlademasterSkills);
        RestoreRows(_gunnerRows, _settings.GunnerFilters, _settings.GunnerSkills);
        _updatingUi = false;
        RefreshSkillCombos();
    }

    private static void RestoreRows(SkillRow[] rows, int[] filters, int[] skills)
    {
        for (int i = 0; i < rows.Length; i++)
        {
            if (filters[i] >= 0 && filters[i] < rows[i].Filter.Items.Count)
                rows[i].Filter.SelectedIndex = filters[i];
            if (skills[i] >= 0 && skills[i] < GameData.Skills.Count)
            {
                var skill = GameData.Skills[skills[i]];
                int index = rows[i].SkillMap.IndexOf(skill);
                if (index >= 0)
                    rows[i].Skill.SelectedIndex = index + 1;
            }
        }
    }

    private void RefreshSkillCombos()
    {
        _updatingUi = true;
        RefreshRows(_bladeRows, true);
        RefreshRows(_gunnerRows, false);
        _updatingUi = false;
    }

    private void RefreshRows(SkillRow[] rows, bool blade)
    {
        var selected = rows.Select(r => r.SelectedSkill).ToArray();
        GameData.FindRelatedSkills(selected);
        for (int i = 0; i < rows.Length; i++)
        {
            var disallowed = selected.Where((s, idx) => s is not null && idx != i).Select(s => s!.Ability).ToList();
            FillFilter(rows[i].Filter, blade);
            FillSkills(rows[i], blade, disallowed, selected[i]);
        }
    }

    private void FillFilter(ComboBox filter, bool blade)
    {
        int previous = filter.SelectedIndex;
        var labels = new List<string>();
        foreach (var tag in GameData.Tags)
        {
            if (blade && tag.DisableBlademaster)
                continue;
            if (!blade && tag.DisableGunner)
                continue;
            labels.Add(tag.Name);
        }
        filter.ItemsSource = labels;
        filter.SelectedIndex = previous >= 0 && previous < labels.Count ? previous : 0;
    }

    private void FillSkills(SkillRow row, bool blade, List<Ability> disallowed, Skill? keep)
    {
        int filter = Math.Max(0, row.Filter.SelectedIndex);
        row.SkillMap.Clear();
        var labels = new List<string> { GameData.Strings.Get(StringId.NoneBrackets) };
        var skills = OptSortSkills.IsChecked == true ? GameData.OrderedSkills : GameData.Skills;
        foreach (var skill in skills)
        {
            if (skill.PointsRequired <= 0 && !skill.IsTaunt)
                continue;
            if (disallowed.Contains(skill.Ability))
                continue;
            if (!SkillMatchesFilter(skill, filter, blade))
                continue;
            row.SkillMap.Add(skill);
            labels.Add(OptShowPoints.IsChecked == true
                ? TextUtil.Format(GameData.Strings.Get(StringId.SkillPointsRequiredFormat), skill.Name, skill.PointsRequired)
                : skill.Name);
        }

        row.Skill.ItemsSource = labels;
        if (keep is not null)
        {
            int index = row.SkillMap.IndexOf(keep);
            row.Skill.SelectedIndex = index >= 0 ? index + 1 : 0;
        }
        else
        {
            row.Skill.SelectedIndex = 0;
        }
    }

    private static bool SkillMatchesFilter(Skill skill, int filter, bool blade)
    {
        if (filter <= 0)
            return true;
        if (filter == 1)
            return skill.Ability.Tags.Count == 0;
        if (filter == 2)
            return skill.Ability.Related;
        var visibleTags = GameData.Tags.Where(t => blade ? !t.DisableBlademaster : !t.DisableGunner).ToList();
        if (filter >= visibleTags.Count)
            return true;
        return skill.Ability.Tags.Contains(visibleTags[filter]);
    }

    private void OnSkillChanged(bool blade, int index)
    {
        var rows = blade ? _bladeRows : _gunnerRows;
        var selected = rows[index].SelectedSkill;
        if (selected is not null)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                if (i == index)
                    continue;
                var other = rows[i].SelectedSkill;
                if (other is not null &&
                    (GameData.CompoundSkillOverrides(selected, other) || GameData.CompoundSkillOverrides(other, selected)))
                {
                    rows[i].Skill.SelectedIndex = 0;
                }
            }
        }
        RefreshSkillCombos();
    }

    private AppOptions CurrentOptions() => new()
    {
        AllowBadSkills = OptBadSkills.IsChecked == true,
        AllowArena = OptArena.IsChecked == true,
        AllowEventArmor = OptEvent.IsChecked == true,
        AllowJapaneseDlc = OptJapaneseDlc.IsChecked == true,
        AllowLowerTierArmor = OptLowerTier.IsChecked == true,
        AllowExcavatedArmor = OptExcavatedArmor.IsChecked == true,
        AllowExcavatedWeapons = OptExcavatedWeapons.IsChecked == true,
        AllowGunnerHelms = OptGunnerHelms.IsChecked == true,
        SpendSpareSlots = OptSpendSlots.IsChecked == true,
        PrintDecorationNames = OptPrintDecoNames.IsChecked == true,
        SortSkillsAlphabetically = OptSortSkills.IsChecked == true,
        ShowRequiredSkillPoints = OptShowPoints.IsChecked == true,
        MaxResults = int.TryParse(MaxResultsBox.Text, out int max) ? Math.Max(1, max) : 1000
    };

    private List<Skill> SelectedSkills()
    {
        var rows = HunterTabs.SelectedIndex == 1 ? _gunnerRows : _bladeRows;
        return rows.Select(r => r.SelectedSkill).Where(s => s is not null).Cast<Skill>().ToList();
    }

    private Query BuildQuery()
    {
        bool gunner = HunterTabs.SelectedIndex == 1;
        return SearchEngine.CreateQuery(
            SelectedSkills(),
            gunner ? HunterType.Gunner : HunterType.Blademaster,
            RadioFemale.IsChecked == true ? Gender.Female : Gender.Male,
            (int)(HrBox.Value ?? 12),
            (int)(VillageBox.Value ?? 10),
            (int)(WeaponSlotsBox.Value ?? 0),
            CurrentOptions());
    }

    private async void OnQuickSearch(object? sender, RoutedEventArgs e) => await RunSearch(BuildQuery());

    private async void OnAdvancedSearch(object? sender, RoutedEventArgs e)
    {
        var query = BuildQuery();
        if (query.Skills.Count == 0)
            return;
        var dialog = new AdvancedSearchWindow(query);
        var accepted = await dialog.ShowDialog<bool>(this);
        if (accepted)
            await RunSearch(query);
    }

    private async Task RunSearch(Query query)
    {
        if (query.Skills.Count == 0)
        {
            StatusText.Text = "Select at least one skill.";
            return;
        }

        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        SetSearching(true);
        _lastQuery = query;
        var mode = (CharmSearchMode)Math.Max(0, CharmModeBox.SelectedIndex);
        var progress = new Progress<SearchProgress>(p =>
        {
            SearchProgress.Value = p.Total == 0 ? 0 : 100.0 * p.Completed / p.Total;
            StatusText.Text = $"{GameData.Strings.Get(StringId.SolutionsFound)}{p.SolutionsFound}";
        });

        try
        {
            _lastResult = await Task.Run(() => SearchEngine.Search(query, mode, _searchCts.Token, progress));
            ShowResults();
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
        }
        finally
        {
            SetSearching(false);
            SearchProgress.Value = 100;
        }
    }

    private void ShowResults()
    {
        if (_lastResult is null || _lastQuery is null)
            return;

        var solutions = FilteredSortedSolutions();
        int limit = CurrentOptions().MaxResults;
        var rows = solutions.Take(limit).Select(s => new ResultRow(s, _lastQuery, CurrentOptions())).ToList();
        ResultsGrid.ItemsSource = rows;
        RefreshResultFilters(solutions);
        string text = $"{GameData.Strings.Get(StringId.SolutionsFound)}{_lastResult.Solutions.Count}";
        if (solutions.Count > limit)
            text += Environment.NewLine + TextUtil.Format(GameData.Strings.Get(StringId.ShowingFirstSolutionsOnly), limit);
        StatusText.Text = text.Replace(Environment.NewLine, " ");
        if (rows.Count > 0)
        {
            ResultsGrid.SelectedIndex = 0;
            SolutionDetails.Text = rows[0].Details;
            UpdatePreview(rows[0].Solution);
        }
        else
        {
            SolutionDetails.Text = text;
            ArmorPreviewImage.Source = null;
        }
        SaveCurrentSettings();
    }

    private List<Solution> FilteredSortedSolutions()
    {
        if (_lastResult is null)
            return [];
        IEnumerable<Solution> list = _lastResult.Solutions;
        if (CharmFilterBox.SelectedIndex == 0)
            list = _lastResult.NoCharmSolutions;
        else if (CharmFilterBox.SelectedIndex > 1 && CharmFilterBox.SelectedItem is string charmName)
            list = list.Where(s => s.Charm?.GetName() == charmName);

        if (ExtraSkillBox.SelectedIndex > 0 && ExtraSkillBox.SelectedItem is string extra)
            list = list.Where(s => s.ExtraSkills.Any(k => k.Name == extra) || s.PotentialExtraSkills.Any(k => k.Name == extra));

        var result = list.ToList();
        int sort = SortBox.SelectedIndex;
        result.Sort((a, b) => sort switch
        {
            1 => b.DragonRes.CompareTo(a.DragonRes),
            2 => b.FireRes.CompareTo(a.FireRes),
            3 => b.IceRes.CompareTo(a.IceRes),
            4 => b.ThunderRes.CompareTo(a.ThunderRes),
            5 => b.WaterRes.CompareTo(a.WaterRes),
            6 => b.Defence.CompareTo(a.Defence),
            7 => b.MaxDefence.CompareTo(a.MaxDefence),
            8 => a.Difficulty.CompareTo(b.Difficulty),
            9 => b.Rarity.CompareTo(a.Rarity),
            10 => b.TotalSlotsSpare.CompareTo(a.TotalSlotsSpare),
            11 => CompareFamily(a, b),
            12 => b.ExtraSkillScore.CompareTo(a.ExtraSkillScore),
            _ => 0
        });
        return result;
    }

    private static int CompareFamily(Solution a, Solution b)
    {
        int cmp = b.FamilyScore[0].CompareTo(a.FamilyScore[0]);
        if (cmp != 0) return cmp;
        cmp = b.FamilyScore[1].CompareTo(a.FamilyScore[1]);
        if (cmp != 0) return cmp;
        return b.FamilyScore[2].CompareTo(a.FamilyScore[2]);
    }

    private void RefreshResultFilters(List<Solution> solutions)
    {
        _updatingUi = true;
        int charmIndex = CharmFilterBox.SelectedIndex;
        CharmFilterBox.Items.Clear();
        CharmFilterBox.Items.Add(GameData.Strings.Basic(StringId.FilterByNone));
        CharmFilterBox.Items.Add(GameData.Strings.Get(StringId.All));
        foreach (string name in solutions.Where(s => s.Charm is not null).Select(s => s.Charm!.GetName()).Distinct().OrderBy(n => n))
            CharmFilterBox.Items.Add(name);
        CharmFilterBox.SelectedIndex = charmIndex >= 0 && charmIndex < CharmFilterBox.Items.Count ? charmIndex : 1;

        int extraIndex = ExtraSkillBox.SelectedIndex;
        ExtraSkillBox.Items.Clear();
        ExtraSkillBox.Items.Add(GameData.Strings.Get(StringId.NoExtraSkillFiltering));
        var extras = solutions.SelectMany(s => s.ExtraSkills.Concat(s.PotentialExtraSkills))
            .Where(s => !s.AutoDisabled)
            .Select(s => s.Name)
            .Distinct()
            .OrderBy(n => n);
        foreach (string name in extras)
            ExtraSkillBox.Items.Add(name);
        ExtraSkillBox.SelectedIndex = extraIndex >= 0 && extraIndex < ExtraSkillBox.Items.Count ? extraIndex : 0;
        _updatingUi = false;
    }

    private void OnResultSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (ResultsGrid.SelectedItem is ResultRow row)
        {
            SolutionDetails.Text = row.Details;
            UpdatePreview(row.Solution);
        }
    }

    private void OnSortChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_updatingUi && _lastResult is not null)
            ShowResults();
    }

    private void OnResultFilterChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_updatingUi && _lastResult is not null)
            ShowResults();
    }

    private void OnCancelSearch(object? sender, RoutedEventArgs e) => _searchCts?.Cancel();

    private void SetSearching(bool searching)
    {
        BtnQuickSearch.IsEnabled = !searching;
        BtnAdvancedSearch.IsEnabled = !searching;
        BtnCancel.IsEnabled = searching;
        BtnMyCharms.IsEnabled = !searching;
    }

    private async void OnManageCharms(object? sender, RoutedEventArgs e)
    {
        var window = new ManageCharmsWindow();
        await window.ShowDialog(this);
        CharmDatabase.LoadCustom();
    }

    private async void OnManageEquipment(object? sender, RoutedEventArgs e)
    {
        var window = new ManageEquipmentWindow();
        await window.ShowDialog(this);
        ExcavatedGear.LoadCustom();
    }

    private void OnSkillHelp(object? sender, RoutedEventArgs e)
    {
        var window = new SkillHelpWindow(OptSortSkills.IsChecked == true);
        window.Show(this);
    }

    private async void OnAbout(object? sender, RoutedEventArgs e)
    {
        await new AboutWindow().ShowDialog(this);
    }

    private void OnOpenFacebook(object? sender, RoutedEventArgs e) =>
        OpenUrl("https://www.facebook.com/AthenasArmorSetSearch/");

    private void OnDonate(object? sender, RoutedEventArgs e) =>
        OpenUrl("https://www.paypal.com/cgi-bin/webscr?cmd=_donations&business=8A7BDLKN7ZK6W&lc=NZ&item_name=Athena%27s%20Armor%20Set%20Search&currency_code=NZD&bn=PP%2dDonationsBF%3abtn_donateCC_LG%2egif%3aNonHosted");

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // Opening a browser is optional on systems without a desktop handler.
        }
    }

    private void OnOptionChanged(object? sender, RoutedEventArgs e)
    {
        if (_updatingUi)
            return;
        if (sender == OptSortSkills || sender == OptShowPoints)
            RefreshSkillCombos();
        if (sender == OptPrintDecoNames && _lastResult is not null)
            ShowResults();
        SaveCurrentSettings();
    }

    private void OnMaxResultsChanged(object? sender, RoutedEventArgs e) => SaveCurrentSettings();

    private void OnClearSettings(object? sender, RoutedEventArgs e)
    {
        _updatingUi = true;
        foreach (var row in _bladeRows.Concat(_gunnerRows))
        {
            row.Filter.SelectedIndex = 0;
            row.Skill.SelectedIndex = 0;
        }
        SortBox.SelectedIndex = 0;
        _updatingUi = false;
        RefreshSkillCombos();
        SaveCurrentSettings();
    }

    private async void OnLoadSettings(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = GameData.Strings.Basic(StringId.LoadData),
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType(GameData.Strings.Get(StringId.AssSettings)) { Patterns = ["*.ass"] }]
        });
        if (files.Count == 0)
            return;
        _settings = SettingsStore.Load(files[0].Path.LocalPath);
        ApplySettingsToUi();
        LoadLanguage(ResolveLanguage());
        RefreshSkillCombos();
        RestoreSkillSelections();
        RestoreSavedResults();
    }

    private async void OnSaveSettings(object? sender, RoutedEventArgs e)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = GameData.Strings.Basic(StringId.SaveData),
            SuggestedFileName = "results.ass",
            FileTypeChoices = [new FilePickerFileType(GameData.Strings.Get(StringId.AssSettings)) { Patterns = ["*.ass"] }]
        });
        if (file is null)
            return;
        SettingsStore.Save(file.Path.LocalPath, CaptureSettings());
    }

    private void OnSaveCharms(object? sender, RoutedEventArgs e)
    {
        CharmDatabase.SaveCustom();
        StatusText.Text = "Charms saved.";
    }

    private void OnExit(object? sender, RoutedEventArgs e) => Close();

    private AppSettings CaptureSettings()
    {
        var settings = new AppSettings
        {
            LanguageIndex = Math.Max(0, _languages.IndexOf(GameData.Strings.Language)),
            MaxResults = CurrentOptions().MaxResults,
            LastSearchGunner = HunterTabs.SelectedIndex == 1,
            HunterTypeIndex = HunterTabs.SelectedIndex,
            Male = RadioMale.IsChecked == true,
            Options = CurrentOptions(),
            SortIndex = Math.Max(0, SortBox.SelectedIndex),
            CharmModeIndex = Math.Max(0, CharmModeBox.SelectedIndex),
            Hr = (int)(HrBox.Value ?? 12),
            ElderStar = (int)(VillageBox.Value ?? 10),
            WeaponSlots = (int)(WeaponSlotsBox.Value ?? 0)
        };
        for (int i = 0; i < SkillSlots; i++)
        {
            settings.BlademasterFilters[i] = Math.Max(0, _bladeRows[i].Filter.SelectedIndex);
            settings.BlademasterSkills[i] = _bladeRows[i].SelectedSkill?.StaticIndex ?? -1;
            settings.GunnerFilters[i] = Math.Max(0, _gunnerRows[i].Filter.SelectedIndex);
            settings.GunnerSkills[i] = _gunnerRows[i].SelectedSkill?.StaticIndex ?? -1;
        }
        if (_lastQuery is not null)
        {
            foreach (var skill in _lastQuery.Skills)
                settings.SearchedSkillIndices.Add(skill.StaticIndex);
        }
        if (_lastResult is not null)
        {
            foreach (var solution in _lastResult.Solutions)
                settings.SavedSolutionLines.Add(SolutionArchive.Format(solution));
        }
        return settings;
    }

    private void RestoreSavedResults()
    {
        if (_settings.SearchedSkillIndices.Count == 0 || _settings.SavedSolutionLines.Count == 0)
            return;

        var skills = new List<Skill>();
        foreach (int index in _settings.SearchedSkillIndices)
        {
            if (index >= 0 && index < GameData.Skills.Count)
                skills.Add(GameData.Skills[index]);
        }
        if (skills.Count == 0)
            return;

        _lastQuery = SearchEngine.CreateQuery(
            skills,
            _settings.LastSearchGunner || _settings.HunterTypeIndex == 1 ? HunterType.Gunner : HunterType.Blademaster,
            _settings.Male ? Gender.Male : Gender.Female,
            _settings.Hr,
            _settings.ElderStar,
            _settings.WeaponSlots,
            CurrentOptions());
        _lastResult = SolutionArchive.Restore(_settings.SavedSolutionLines, _settings.Version, _lastQuery);
        ShowResults();
    }

    private void UpdatePreview(Solution solution)
    {
        ArmorPreviewImage.Source = ArmorPreview.Compose(solution.Armors, RadioFemale.IsChecked == true);
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            OpenFindDialog();
            e.Handled = true;
        }
    }

    private void OnDetailsKeyDown(object? sender, KeyEventArgs e)
    {
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control))
            return;
        if (e.Key == Key.A)
        {
            SolutionDetails.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.F)
        {
            OpenFindDialog();
            e.Handled = true;
        }
    }

    private void OpenFindDialog()
    {
        if (_findDialog is not null)
        {
            _findDialog.Activate();
            return;
        }
        _findDialog = new FindWindow();
        _findDialog.FindRequested += (_, _) => RunFind();
        _findDialog.Closed += (_, _) => _findDialog = null;
        _findDialog.Show(this);
    }

    private void RunFind()
    {
        if (_findDialog is null)
            return;
        var rows = ResultsGrid.ItemsSource as IEnumerable<ResultRow> ?? [];
        var list = rows.ToList();
        if (list.Count == 0)
        {
            _findDialog.Search(SolutionDetails.Text ?? "", SolutionDetails.SelectionStart, SolutionDetails.SelectionEnd - SolutionDetails.SelectionStart);
            ApplyFindToDetails();
            return;
        }

        string combined = string.Join("\n\n", list.Select(r => r.Details));
        int start = 0;
        int selected = Math.Max(0, ResultsGrid.SelectedIndex);
        for (int i = 0; i < selected && i < list.Count; i++)
            start += list[i].Details.Length + 2;
        start += Math.Max(_findStart, SolutionDetails.SelectionStart);
        _findDialog.Search(combined, start, _findLength);
        if (_findDialog.Index < 0)
        {
            _findStart = 0;
            _findLength = 0;
            return;
        }

        int cursor = 0;
        for (int i = 0; i < list.Count; i++)
        {
            int next = cursor + list[i].Details.Length;
            if (_findDialog.Index <= next)
            {
                ResultsGrid.SelectedIndex = i;
                SolutionDetails.Text = list[i].Details;
                int local = Math.Max(0, _findDialog.Index - cursor);
                SolutionDetails.SelectionStart = local;
                SolutionDetails.SelectionEnd = Math.Min(list[i].Details.Length, local + _findDialog.Length);
                _findStart = SolutionDetails.SelectionStart;
                _findLength = _findDialog.Length;
                SolutionDetails.Focus();
                return;
            }
            cursor = next + 2;
        }
    }

    private void ApplyFindToDetails()
    {
        if (_findDialog is null)
            return;
        if (_findDialog.Index < 0)
        {
            SolutionDetails.SelectionStart = SolutionDetails.Text?.Length ?? 0;
            SolutionDetails.SelectionEnd = SolutionDetails.SelectionStart;
        }
        else
        {
            SolutionDetails.SelectionStart = _findDialog.Index;
            SolutionDetails.SelectionEnd = _findDialog.Index + _findDialog.Length;
        }
        SolutionDetails.Focus();
    }

    private async void OnResultsContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (ResultsGrid.SelectedItem is not ResultRow row)
            return;
        var menu = BuildSolutionMenu(row.Solution);
        menu.Open(ResultsGrid);
        e.Handled = true;
        await Task.CompletedTask;
    }

    private ContextMenu BuildSolutionMenu(Solution solution)
    {
        var menu = new ContextMenu();
        if (solution.Charm is not null)
        {
            string charmName = solution.Charm.GetName();
            menu.Items.Add(CreateCopyItem(charmName));
            var locations = new MenuItem { Header = GameData.Strings.Get(StringId.Table) };
            locations.Click += (_, _) => new CharmLocationsWindow(charmName).Show(this);
            menu.Items.Add(locations);
            menu.Items.Add(new Separator());
        }

        foreach (var armor in solution.Armors)
        {
            if (armor is null)
                continue;
            var armorItem = new MenuItem { Header = armor.Name };
            armorItem.Items.Add(CreateCopyItem(armor.Name));
            if (!GameData.Strings.Japanese && armor.JapaneseName != armor.Name)
                armorItem.Items.Add(CreateCopyItem(armor.JapaneseName));
            armorItem.Items.Add(new MenuItem { Header = TextUtil.SlotString(armor.NumSlots), IsEnabled = false });
            foreach (var part in armor.Components)
                armorItem.Items.Add(CreateCopyItem($"{part.Amount}x {part.Material.Name}", part.Material.Name));
            var preview = new MenuItem { Header = "Preview" };
            preview.Click += (_, _) =>
            {
                bool female = armor.Gender == Gender.Female || (armor.Gender == Gender.Both && RadioFemale.IsChecked == true);
                ArmorPreviewImage.Source = ArmorPreview.ComposeSingle(armor, female);
            };
            armorItem.Items.Add(preview);
            menu.Items.Add(armorItem);
        }

        foreach (var group in solution.Decorations.GroupBy(d => d))
        {
            var decoItem = new MenuItem { Header = $"{group.Count()}x {group.Key.Name}" };
            decoItem.Items.Add(CreateCopyItem(group.Key.Name));
            foreach (var part in group.Key.Components)
                decoItem.Items.Add(CreateCopyItem($"{part.Amount}x {part.Material.Name}", part.Material.Name));
            menu.Items.Add(decoItem);
        }

        return menu;
    }

    private MenuItem CreateCopyItem(string header, string? copyText = null)
    {
        var item = new MenuItem { Header = header };
        item.Click += async (_, _) => await ClipboardUtil.CopyAsync(this, copyText ?? header);
        return item;
    }

    private void SaveCurrentSettings()
    {
        try
        {
            SettingsStore.Save(SettingsPath(), CaptureSettings());
        }
        catch
        {
            // Settings are optional if the working directory is not writable.
        }
    }

    private static string SettingsPath() => Path.Combine(Directory.GetCurrentDirectory(), SettingsStore.DefaultFileName);

    private sealed class SkillRow
    {
        public SkillRow(ComboBox filter, ComboBox skill, Grid panel)
        {
            Filter = filter;
            Skill = skill;
            Panel = panel;
        }

        public ComboBox Filter { get; }
        public ComboBox Skill { get; }
        public Grid Panel { get; }
        public List<Skill> SkillMap { get; } = [];
        public Skill? SelectedSkill => Skill.SelectedIndex > 0 && Skill.SelectedIndex - 1 < SkillMap.Count
            ? SkillMap[Skill.SelectedIndex - 1]
            : null;
    }

    public sealed class ResultRow
    {
        public ResultRow(Solution solution, Query query, AppOptions options)
        {
            Helm = solution.Armors.ElementAtOrDefault(0)?.Name ?? "";
            Torso = solution.Armors.ElementAtOrDefault(1)?.Name ?? "";
            Arms = solution.Armors.ElementAtOrDefault(2)?.Name ?? "";
            Waist = solution.Armors.ElementAtOrDefault(3)?.Name ?? "";
            Legs = solution.Armors.ElementAtOrDefault(4)?.Name ?? "";
            Charm = solution.Charm?.GetName() ?? TextUtil.SlotString(0);
            Defence = solution.Defence;
            Spare = solution.TotalSlotsSpare;
            Details = SolutionFormatter.FormatSolution(solution, query, options);
            Solution = solution;
        }

        public Solution Solution { get; }
        public string Helm { get; }
        public string Torso { get; }
        public string Arms { get; }
        public string Waist { get; }
        public string Legs { get; }
        public string Charm { get; }
        public int Defence { get; }
        public int Spare { get; }
        public string Details { get; }
    }
}
