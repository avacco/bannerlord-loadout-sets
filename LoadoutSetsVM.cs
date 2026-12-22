using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using EquipmentType = TaleWorlds.Core.Equipment.EquipmentType;

namespace LoadoutSets;

public sealed class LoadoutSetsVM : ViewModel
{
    private readonly InventorySession _session;
    private readonly SPInventoryVM _inventory;

    private MBBindingList<LoadoutSetVM> _sets = new MBBindingList<LoadoutSetVM>();
    private BasicTooltipViewModel _returnAllHint;
    private Hero _hero;
    private EquipmentType _outfit;
    private string _returnAllText;
    private bool _isVisible;
    private bool _canReturnAll;

    internal LoadoutSetsVM(InventorySession session, SPInventoryVM inventory)
    {
        _session = session;
        _inventory = inventory;
        for (int i = 0; i < LoadoutStorage.SetCount; i++)
        {
            _sets.Add(new LoadoutSetVM(i, SwitchTo, AskForName, GetSetHint));
        }

        _returnAllText = new TextObject("{=LSetReturn}Unload").ToString();
        _returnAllHint = new BasicTooltipViewModel(() => new TextObject(
            "{=LSetReturnHint}Move the gear of inactive sets, including civilian and stealth ones, back to your inventory, for this or any other hero. Do this for everyone before uninstalling the mod.").ToString());
        _session.Changed += RefreshSets;
        Tick();
        RefreshSets();
    }

    [DataSourceProperty]
    public MBBindingList<LoadoutSetVM> Sets
    {
        get => _sets;
        set => SetField(ref _sets, value, nameof(Sets));
    }

    [DataSourceProperty]
    public BasicTooltipViewModel ReturnAllHint
    {
        get => _returnAllHint;
        set => SetField(ref _returnAllHint, value, nameof(ReturnAllHint));
    }

    [DataSourceProperty]
    public string ReturnAllText
    {
        get => _returnAllText;
        set => SetField(ref _returnAllText, value, nameof(ReturnAllText));
    }

    [DataSourceProperty]
    public bool IsVisible
    {
        get => _isVisible;
        set => SetField(ref _isVisible, value, nameof(IsVisible));
    }

    [DataSourceProperty]
    public bool CanReturnAll
    {
        get => _canReturnAll;
        set => SetField(ref _canReturnAll, value, nameof(CanReturnAll));
    }

    internal void Tick()
    {
        Hero hero = _session.GetShownHero(_inventory);
        EquipmentType outfit = InventorySession.GetShownOutfit(_inventory);
        if (hero != _hero || outfit != _outfit)
        {
            _hero = hero;
            _outfit = outfit;
            RefreshSets();
        }

        IsVisible = hero != null;
    }

    public override void OnFinalize()
    {
        _session.Changed -= RefreshSets;
        base.OnFinalize();
    }

    public void ExecuteReturnAll()
    {
        List<Hero> heroes = _session.Registry.GetHeroesWithStoredItems();
        if (heroes.Count == 1)
        {
            AskToUnload(heroes[0]);
        }
        else if (heroes.Count > 1)
        {
            AskWhoToUnload(heroes.OrderByDescending(hero => hero == _hero).ToList());
        }
    }

    private void AskToUnload(Hero hero)
    {
        var question = new TextObject("{=LSetReturnAsk}Move the gear of the inactive sets of {HERO} ({COUNT} items) back to your inventory? The gear being worn will not change.");
        question.SetTextVariable("HERO", hero.Name);
        question.SetTextVariable("COUNT", _session.Registry.Get(hero).StoredItemCount);
        InformationManager.ShowInquiry(new InquiryData(
            new TextObject("{=LSetReturnTitle}Unload sets").ToString(),
            question.ToString(),
            isAffirmativeOptionShown: true,
            isNegativeOptionShown: true,
            GameTexts.FindText("str_yes").ToString(),
            GameTexts.FindText("str_no").ToString(),
            () => _session.Unload(new[] { hero }, _inventory),
            null));
    }

    private void AskWhoToUnload(List<Hero> heroes)
    {
        List<InquiryElement> options = heroes.Select(hero =>
        {
            var title = new TextObject("{=LSetReturnOption}{HERO} ({COUNT} items)");
            title.SetTextVariable("HERO", hero.Name);
            title.SetTextVariable("COUNT", _session.Registry.Get(hero).StoredItemCount);
            return new InquiryElement(hero, title.ToString(),
                new CharacterImageIdentifier(CharacterCode.CreateFrom(hero.CharacterObject)));
        }).ToList();
        MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
            new TextObject("{=LSetReturnTitle}Unload sets").ToString(),
            new TextObject("{=LSetReturnWho}Whose inactive sets do you want to move back to your inventory? The gear being worn will not change.").ToString(),
            options,
            isExitShown: true,
            minSelectableOptionCount: 1,
            maxSelectableOptionCount: options.Count,
            GameTexts.FindText("str_done").ToString(),
            GameTexts.FindText("str_cancel").ToString(),
            selected => _session.Unload(selected.Select(option => (Hero)option.Identifier), _inventory),
            null));
    }

    private void SwitchTo(int index)
    {
        if (!_session.SwitchTo(index, _inventory))
        {
            return;
        }

        if (!LoadoutStorage.HasItems(Outfits.GetGear(_hero, _outfit)))
        {
            var message = new TextObject("{=LSetEmptySwitch}Set {SET} is empty. Equip the gear you want to keep in it.");
            message.SetTextVariable("SET", LoadoutTexts.GetNumeral(index));
            MBInformationManager.AddQuickInformation(message);
        }
    }

    private void AskForName(int index)
    {
        if (_hero == null)
        {
            return;
        }

        LoadoutStorage storage = _session.Registry.Get(_hero, _outfit);

        var title = new TextObject("{=LSetRenameTitle}Name of set {SET}");
        title.SetTextVariable("SET", LoadoutTexts.GetNumeral(index));
        var text = new TextObject("{=LSetRenameText}Up to {COUNT} characters, without braces or angle brackets. Leave it blank to remove the name.");
        text.SetTextVariable("COUNT", LoadoutStorage.MaxNameLength);
        InformationManager.ShowTextInquiry(new TextInquiryData(
            title.ToString(),
            text.ToString(),
            isAffirmativeOptionShown: true,
            isNegativeOptionShown: true,
            GameTexts.FindText("str_done").ToString(),
            GameTexts.FindText("str_cancel").ToString(),
            name => storage.Rename(index, name),
            null,
            textCondition: name => Tuple.Create(LoadoutStorage.IsValidName(name), text.ToString()),
            defaultInputText: storage.Names[index]));
    }

    private void RefreshSets()
    {
        if (_hero != null)
        {
            int activeIndex = _session.Registry.Get(_hero, _outfit).ActiveIndex;
            for (int i = 0; i < _sets.Count; i++)
            {
                _sets[i].IsActive = i == activeIndex;
            }
        }

        CanReturnAll = _session.Registry.HasStoredItems;
    }

    private string GetSetHint(int index)
    {
        if (_hero == null)
        {
            return string.Empty;
        }

        LoadoutStorage storage = _session.Registry.Get(_hero, _outfit);
        return LoadoutTexts.GetSetTitle(LoadoutTexts.GetSetName(storage, index), index == storage.ActiveIndex)
            + "\n" + LoadoutTexts.GetSetContents(_hero, storage, index)
            + "\n\n" + new TextObject("{=LSetRenameHint}Right click: rename");
    }
}

public sealed class LoadoutSetVM : ViewModel
{
    private readonly int _index;
    private readonly Action<int> _select;
    private readonly Action<int> _rename;

    private BasicTooltipViewModel _hint;
    private string _label;
    private bool _isActive;

    internal LoadoutSetVM(int index, Action<int> select, Action<int> rename, Func<int, string> getHint)
    {
        _index = index;
        _select = select;
        _rename = rename;
        _label = LoadoutTexts.GetNumeral(index);
        _hint = new BasicTooltipViewModel(() => getHint(index));
    }

    [DataSourceProperty]
    public string Label
    {
        get => _label;
        set => SetField(ref _label, value, nameof(Label));
    }

    [DataSourceProperty]
    public BasicTooltipViewModel Hint
    {
        get => _hint;
        set => SetField(ref _hint, value, nameof(Hint));
    }

    [DataSourceProperty]
    public bool IsActive
    {
        get => _isActive;
        set => SetField(ref _isActive, value, nameof(IsActive));
    }

    public void ExecuteSelect() => _select(_index);

    public void ExecuteRename() => _rename(_index);
}
