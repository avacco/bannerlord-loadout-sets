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

    // Comes after the sets while there is room for more.
    private readonly LoadoutSetVM _addButton;

    private MBBindingList<LoadoutSetVM> _sets = new MBBindingList<LoadoutSetVM>();
    private MBBindingList<LoadoutSlotVM> _leftSlots;
    private MBBindingList<LoadoutSlotVM> _rightSlots;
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
        _addButton = new LoadoutSetVM(-1, "+", _ => AddSet(), null, _ => GetAddHint());

        // Next to the slots of the game's screen, whose places are in its Inventory.xml.
        _leftSlots = CreateSlots(
            (EquipmentIndex.Head, 0), (EquipmentIndex.Cape, 100), (EquipmentIndex.Body, 200), (EquipmentIndex.Gloves, 300),
            (EquipmentIndex.Leg, 400), (EquipmentIndex.Horse, 550), (EquipmentIndex.HorseHarness, 650));
        _rightSlots = CreateSlots(
            (EquipmentIndex.Weapon0, 0), (EquipmentIndex.Weapon1, 100), (EquipmentIndex.Weapon2, 200), (EquipmentIndex.Weapon3, 300),
            (EquipmentIndex.ExtraWeaponSlot, 550));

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
    public MBBindingList<LoadoutSlotVM> LeftSlots
    {
        get => _leftSlots;
        set => SetField(ref _leftSlots, value, nameof(LeftSlots));
    }

    [DataSourceProperty]
    public MBBindingList<LoadoutSlotVM> RightSlots
    {
        get => _rightSlots;
        set => SetField(ref _rightSlots, value, nameof(RightSlots));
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

        if (!_session.Registry.Get(_hero, _outfit).HasChangingItems(Outfits.GetGear(_hero, _outfit)))
        {
            var message = new TextObject("{=LSetEmptySwitch}Set {SET} is empty. Equip the gear you want to keep in it.");
            message.SetTextVariable("SET", LoadoutTexts.GetNumeral(index));
            MBInformationManager.AddQuickInformation(message);
        }
    }

    private void AddSet()
    {
        if (_hero != null)
        {
            _session.Add(_hero, _outfit);
        }
    }

    private void ShowMenu(int index)
    {
        if (_hero == null)
        {
            return;
        }

        Hero hero = _hero;
        EquipmentType outfit = _outfit;
        LoadoutStorage storage = _session.Registry.Get(hero, outfit);
        int count = storage.CountItems(storage.Sets[index]);
        TextObject delete = count > 0
            ? new TextObject("{=LSetDeleteGear}Delete the set and move its gear ({COUNT} items) to your inventory").SetTextVariable("COUNT", count)
            : new TextObject("{=LSetDelete}Delete the set");
        TextObject deleteHint = storage.CanRemove(index)
            ? new TextObject("{=LSetDeleteHint}It is undone if you cancel or reset the inventory.")
            : new TextObject("{=LSetDeleteWorn}The set being worn cannot be deleted. Change to another one first.");
        var options = new List<InquiryElement>
        {
            new InquiryElement(false, new TextObject("{=LSetRename}Change the name").ToString(), null),
            new InquiryElement(true, delete.ToString(), null, storage.CanRemove(index), deleteHint.ToString()),
        };
        MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
            LoadoutTexts.GetSetTitle(LoadoutTexts.GetSetName(storage, index), index == storage.ActiveIndex),
            string.Empty,
            options,
            isExitShown: true,
            minSelectableOptionCount: 1,
            maxSelectableOptionCount: 1,
            GameTexts.FindText("str_done").ToString(),
            GameTexts.FindText("str_cancel").ToString(),
            selected =>
            {
                if ((bool)selected[0].Identifier)
                {
                    _session.Remove(hero, outfit, index, _inventory);
                }
                else
                {
                    AskForName(storage, index);
                }
            },
            null));
    }

    private static void AskForName(LoadoutStorage storage, int index)
    {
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

    private void ToggleFixed(EquipmentIndex slot)
    {
        if (_hero == null)
        {
            return;
        }

        foreach (EquipmentElement item in _session.ToggleFixed(_hero, _outfit, slot, _inventory))
        {
            var message = new TextObject("{=LSetReleased}{ITEM}, which this set had set aside, is back in your inventory.");
            message.SetTextVariable("ITEM", item.GetModifiedItemName());
            MBInformationManager.AddQuickInformation(message);
        }
    }

    private MBBindingList<LoadoutSlotVM> CreateSlots(params (EquipmentIndex Slot, float Top)[] slots)
    {
        var list = new MBBindingList<LoadoutSlotVM>();
        foreach ((EquipmentIndex slot, float top) in slots)
        {
            list.Add(new LoadoutSlotVM(slot, top, ToggleFixed));
        }

        return list;
    }

    private void RefreshSets()
    {
        if (_hero != null)
        {
            LoadoutStorage storage = _session.Registry.Get(_hero, _outfit);
            RefreshSetCount(storage);
            for (int i = 0; i < storage.Sets.Count; i++)
            {
                _sets[i].IsActive = i == storage.ActiveIndex;
            }

            foreach (LoadoutSlotVM slot in _leftSlots.Concat(_rightSlots))
            {
                slot.IsFixed = storage.IsFixed(slot.Slot);

                // The game also hides the horse and its harness with the stealth outfit.
                slot.IsVisible = storage.Slots.Contains(slot.Slot) && (_outfit != EquipmentType.Stealth
                    || (slot.Slot != EquipmentIndex.Horse && slot.Slot != EquipmentIndex.HorseHarness));
            }
        }

        CanReturnAll = _session.Registry.HasStoredItems;
    }

    private void RefreshSetCount(LoadoutStorage storage)
    {
        int count = _sets.Count(set => set != _addButton);
        for (; count > storage.Sets.Count; count--)
        {
            _sets.RemoveAt(count - 1);
        }

        for (; count < storage.Sets.Count; count++)
        {
            _sets.Insert(count, new LoadoutSetVM(count, LoadoutTexts.GetNumeral(count), SwitchTo, ShowMenu, GetSetHint));
        }

        if (storage.CanAdd && !_sets.Contains(_addButton))
        {
            _sets.Add(_addButton);
        }
        else if (!storage.CanAdd && _sets.Remove(_addButton))
        {
            // It was under the cursor, and nothing else would take its hint away.
            _addButton.Hint.ExecuteEndHint();
        }
    }

    private static string GetAddHint() =>
        new TextObject("{=LSetAddHint}Add a set. There can be up to {COUNT}.").SetTextVariable("COUNT", LoadoutStorage.MaxSetCount).ToString();

    private string GetSetHint(int index)
    {
        if (_hero == null)
        {
            return string.Empty;
        }

        LoadoutStorage storage = _session.Registry.Get(_hero, _outfit);
        return LoadoutTexts.GetSetTitle(LoadoutTexts.GetSetName(storage, index), index == storage.ActiveIndex)
            + "\n" + LoadoutTexts.GetSetContents(_hero, storage, index)
            + "\n\n" + new TextObject("{=LSetMenuHint}Right click: rename or delete");
    }
}

public sealed class LoadoutSetVM : ViewModel
{
    private readonly int _index;
    private readonly Action<int> _select;
    private readonly Action<int> _showMenu;

    private BasicTooltipViewModel _hint;
    private string _label;
    private bool _isActive;

    internal LoadoutSetVM(int index, string label, Action<int> select, Action<int> showMenu, Func<int, string> getHint)
    {
        _index = index;
        _select = select;
        _showMenu = showMenu;
        _label = label;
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

    /// <summary>One of UIContext.MouseCursors: the one that announces a right click, for the buttons that have one.</summary>
    [DataSourceProperty]
    public string CursorState => _showMenu != null ? "RightClickLink" : "Default";

    public void ExecuteSelect() => _select(_index);

    public void ExecuteShowMenu() => _showMenu?.Invoke(_index);
}

/// <summary>The padlock on one equipment slot.</summary>
public sealed class LoadoutSlotVM : ViewModel
{
    private readonly Action<EquipmentIndex> _toggle;

    private BasicTooltipViewModel _hint;
    private bool _isFixed;
    private bool _isVisible = true;

    internal LoadoutSlotVM(EquipmentIndex slot, float top, Action<EquipmentIndex> toggle)
    {
        Slot = slot;
        Top = top;
        _toggle = toggle;
        _hint = new BasicTooltipViewModel(() => (IsFixed
            ? new TextObject("{=LSetFixedHint}Fixed: this slot stays the same with every set of this outfit. Click to let each set have its own again.")
            : new TextObject("{=LSetFixHint}Click to fix this slot: what you wear in it will stay on when changing sets of this outfit. What other sets have in it is set aside until then.")).ToString());
    }

    internal EquipmentIndex Slot { get; }

    [DataSourceProperty]
    public float Top { get; }

    [DataSourceProperty]
    public BasicTooltipViewModel Hint
    {
        get => _hint;
        set => SetField(ref _hint, value, nameof(Hint));
    }

    [DataSourceProperty]
    public bool IsFixed
    {
        get => _isFixed;
        set => SetField(ref _isFixed, value, nameof(IsFixed));
    }

    [DataSourceProperty]
    public bool IsVisible
    {
        get => _isVisible;
        set => SetField(ref _isVisible, value, nameof(IsVisible));
    }

    public void ExecuteToggle() => _toggle(Slot);
}
