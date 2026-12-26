namespace Mh4uAss.Core;

public enum StringId
{
    TranslationCredit = 0,
    File,
    Options,
    Language,
    Help,
    LoadData,
    SaveData,
    SaveCharms,
    Exit,
    ClearSettings,
    AllowBadSkills,
    AllowArena,
    AllowEventArmor,
    AllowJapaneseOnlyDlc,
    AllowLowerTierArmor,
    ShowRequiredSkillPoints,
    SortSkillsAlphabetically,
    AllowExcavatedArmor,
    AllowExcavatedWeapons,
    AllowGunnerHelms,
    Donate,
    SpendSpareSlots,
    SkillHelp,
    CheckForUpdates,
    About,
    MyCharms,
    Import,
    QuickSearch,
    AdvancedSearch,
    Cancel,
    Default,
    AdvancedNone,
    FilterByNone,
    SortByNone,
    Search,
    SelectNone,
    SelectBest,
    AddNewCharm,
    ResetCharm,
    DeleteCharm,
    DeleteAllCharms,
    MoveUp,
    MoveDown,
    TrimCharms,
    Close,
    FindNext,
    Hr,
    VillageQuests,
    MaxWeaponSlots,
    Male,
    Female,
    NoExtraSkillFiltering,
    SortFilterResults,
    All,
    DragonRes,
    FireRes,
    IceRes,
    ThunderRes,
    WaterRes,
    BaseDefence,
    MaxDefence,
    Difficulty,
    Rarity,
    SortSlotsSpare,
    SortFamily,
    SortExtraSkills,
    Charms,
    UseNoCharms,
    UseOnlyMyCharms,
    UseOnlySlottedCharms,
    UseUpToOneSkillCharms,
    UseOnlyTwoSkillCharms,
    Skill,
    Skills,
    SkillFilters,
    Blademaster,
    Gunner,
    SelectArmor,
    ImportCharmsFromSaveData,
    Characters,
    DeleteExistingCharms,
    AreYouSure,
    Sort,
    SortBySkill1,
    SortBySkill2,
    Slots,
    NoneBrackets,
    SlotSpare,
    SlotsSpare,
    OrAnythingWithSingular,
    OrAnythingWithPlural,
    OrAnythingWithTorsoInc,
    SolutionsFound,
    ShowingFirstSolutionsOnly,
    SaveDataFile,
    SaveDataFileCorrupted,
    Version,
    Find,
    Cheater,
    Error,
    To,
    Defence,
    Table,
    Results,
    UnknownCharm,
    DeleteAllCharmsMessage,
    AssSettings,
    MaxResults,
    PrintDecoNames,
    DefEleAbbrev,
    JewelFormat,
    MyEquipment,
    ManageEquipment,
    Equipment,
    SaveGear,
    AddNewGear,
    DeleteGear,
    TrimGear,
    ItemType,
    HunterType,
    BothHunterTypes,
    Weapon,
    Helm,
    Torso,
    Arms,
    Waist,
    Legs,
    SkillPossible,
    Show,
    Description,
    SkillsHelp,
    SkillTrees,
    ArmorsWithSkill,
    VeStar,
    HrNum,
    HrGNum,
    HrAll,
    SkillPointsRequiredFormat,
    NumStrings
}

public sealed class StringTable
{
    public bool Japanese { get; private set; }
    public bool English { get; private set; }
    public string Language { get; private set; } = "English";
    public string[] Text { get; private set; } = new string[(int)StringId.NumStrings];

    public string Get(StringId id)
    {
        int index = (int)id;
        return index >= 0 && index < Text.Length ? Text[index] : id.ToString();
    }

    public string Basic(StringId id) => TextUtil.StripAmpersands(Get(id));

    public void Load(string dataRoot, string language)
    {
        Language = language;
        Japanese = language == "Japanese";
        English = language == "English";

        string dir = Path.Combine(dataRoot, "Languages", language);
        var strings = TextUtil.ReadLanguageLines(Path.Combine(dir, "strings.txt"));
        if (strings.Count < (int)StringId.NumStrings)
            throw new InvalidDataException($"Language '{language}' is missing UI strings.");

        Text = strings.Take((int)StringId.NumStrings).ToArray();
    }
}
