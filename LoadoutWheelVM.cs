using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using EquipmentType = TaleWorlds.Core.Equipment.EquipmentType;

namespace LoadoutSets;

public sealed class LoadoutWheelVM : ViewModel
{
    private readonly Func<EquipmentType, List<LoadoutTarget>> _getTargets;
    private readonly Action<LoadoutTarget, int> _apply;
    private readonly Action _close;
    private readonly List<LoadoutOutfitVM> _outfits;

    private List<LoadoutTarget> _targets;
    private int _targetIndex;
    private LoadoutWheelItemVM _hovered;
    private MBBindingList<LoadoutWheelItemVM> _items = new MBBindingList<LoadoutWheelItemVM>();
    private string _targetName;
    private string _helpText;
    private string _detailTitle;
    private string _detailText;
    private bool _hasManyTargets;
    private bool _isDetailVisible;

    /// <param name="onlyOutfit">In battle, the outfit being worn: no other can be chosen there.</param>
    internal LoadoutWheelVM(Func<EquipmentType, List<LoadoutTarget>> getTargets, Action<LoadoutTarget, int> apply, Action close,
        EquipmentType? onlyOutfit = null)
    {
        CanChangeOutfit = onlyOutfit == null;
        _getTargets = getTargets;
        _apply = apply;
        _close = close;
        for (int i = 0; i < LoadoutStorage.SetCount; i++)
        {
            _items.Add(new LoadoutWheelItemVM(i, Select, SetHovered));
        }

        _outfits = Outfits.All.Select(outfit => new LoadoutOutfitVM(outfit, ShowOutfit)).ToList();

        ShowOutfit(onlyOutfit ?? EquipmentType.Battle);
    }

    private LoadoutTarget Target => _targets[_targetIndex];

    [DataSourceProperty]
    public MBBindingList<LoadoutWheelItemVM> Items
    {
        get => _items;
        set => SetField(ref _items, value, nameof(Items));
    }

    [DataSourceProperty]
    public bool CanChangeOutfit { get; }

    // One property per tab, not a list: each has its own shape.
    [DataSourceProperty]
    public LoadoutOutfitVM BattleTab => GetTab(EquipmentType.Battle);

    [DataSourceProperty]
    public LoadoutOutfitVM CivilianTab => GetTab(EquipmentType.Civilian);

    [DataSourceProperty]
    public LoadoutOutfitVM StealthTab => GetTab(EquipmentType.Stealth);

    [DataSourceProperty]
    public string TargetName
    {
        get => _targetName;
        set => SetField(ref _targetName, value, nameof(TargetName));
    }

    [DataSourceProperty]
    public string HelpText
    {
        get => _helpText;
        set => SetField(ref _helpText, value, nameof(HelpText));
    }

    [DataSourceProperty]
    public string DetailTitle
    {
        get => _detailTitle;
        set => SetField(ref _detailTitle, value, nameof(DetailTitle));
    }

    [DataSourceProperty]
    public string DetailText
    {
        get => _detailText;
        set => SetField(ref _detailText, value, nameof(DetailText));
    }

    [DataSourceProperty]
    public bool HasManyTargets
    {
        get => _hasManyTargets;
        set => SetField(ref _hasManyTargets, value, nameof(HasManyTargets));
    }

    [DataSourceProperty]
    public bool IsDetailVisible
    {
        get => _isDetailVisible;
        set => SetField(ref _isDetailVisible, value, nameof(IsDetailVisible));
    }

    public void ExecutePreviousTarget() => MoveTarget(-1);

    public void ExecuteNextTarget() => MoveTarget(1);

    public void ExecuteClose() => _close();

    internal void MoveTarget(int step)
    {
        _targetIndex = (_targetIndex + step + _targets.Count) % _targets.Count;
        Refresh();
    }

    internal void MoveOutfit(int step)
    {
        if (!CanChangeOutfit)
        {
            return;
        }

        int count = _outfits.Count;
        int current = _outfits.FindIndex(tab => tab.IsSelected);
        ShowOutfit(_outfits[(current + step + count) % count].Outfit);
    }

    private LoadoutOutfitVM GetTab(EquipmentType outfit) => _outfits.Find(tab => tab.Outfit == outfit);

    private void ShowOutfit(EquipmentType outfit)
    {
        LoadoutTarget previous = _targets?[_targetIndex];
        _targets = _getTargets(outfit);

        // Stay on the same hero if they use sets in this outfit too, or go back to the player.
        _targetIndex = previous == null ? 0 : Math.Max(0, _targets.FindIndex(target =>
            target.IsEveryone == previous.IsEveryone && target.Heroes[0] == previous.Heroes[0]));
        foreach (LoadoutOutfitVM tab in _outfits)
        {
            tab.IsSelected = tab.Outfit == outfit;
        }

        HasManyTargets = _targets.Count > 1;
        HelpText = GetHelpText().ToString();
        Refresh();
    }

    private TextObject GetHelpText()
    {
        if (!CanChangeOutfit)
        {
            return HasManyTargets
                ? new TextObject("{=LSetWheelHelpBattleMany}Mouse wheel: change hero    Changing takes 2 seconds and a wound interrupts it.    Esc: close")
                : new TextObject("{=LSetWheelHelpBattle}Changing takes 2 seconds. Being hurt, attacking or blocking interrupts it.    Esc: close");
        }

        return HasManyTargets
            ? new TextObject("{=LSetWheelHelpMany}Mouse wheel: change hero    Q / E: change outfit    Esc: close")
            : new TextObject("{=LSetWheelHelp}Q / E: change outfit    Esc: close");
    }

    internal void Select(int index)
    {
        if (Target.GetHeroesToSwitch(index).Count > 0)
        {
            _apply(Target, index);
            _close();
        }
        else if (Target.IsWorn(index))
        {
            _close();
        }
    }

    internal void SelectHovered() => _hovered?.ExecuteSelect();

    private void SetHovered(LoadoutWheelItemVM item, bool isHovered)
    {
        // Entering a set may be reported before leaving the previous one.
        if (isHovered)
        {
            _hovered = item;
        }
        else if (_hovered == item)
        {
            _hovered = null;
        }

        RefreshDetail();
    }

    private void Refresh()
    {
        TargetName = Target.IsEveryone
            ? new TextObject("{=LSetEveryone}Everyone").ToString()
            : Target.Heroes[0].Name.ToString();
        if (!GetTab(Target.Outfit).IsSelected)
        {
            // A companion who came to the battle in a different outfit.
            TargetName += " (" + Outfits.GetName(Target.Outfit) + ")";
        }

        foreach (LoadoutWheelItemVM item in _items)
        {
            item.Name = Target.GetName(item.Index);
            item.IsActive = Target.IsWorn(item.Index);
            item.IsAvailable = item.IsActive || Target.GetHeroesToSwitch(item.Index).Count > 0;
        }

        RefreshDetail();
    }

    private void RefreshDetail()
    {
        IsDetailVisible = _hovered != null;
        if (_hovered == null)
        {
            return;
        }

        DetailTitle = Target.GetTitle(_hovered.Index);
        if (!_hovered.IsAvailable)
        {
            DetailText = new TextObject("{=LSetWheelEmpty}Empty. Choose this set in the inventory and equip what you want to keep in it.").ToString();
        }
        else if (Target.IsEveryone && _hovered.IsActive)
        {
            DetailText = new TextObject("{=LSetWheelAllWorn}Everyone is already wearing it.").ToString();
        }
        else
        {
            DetailText = Target.GetContents(_hovered.Index);
        }
    }
}

public sealed class LoadoutWheelItemVM : ViewModel
{
    private readonly Action<int> _select;
    private readonly Action<LoadoutWheelItemVM, bool> _setHovered;

    private string _label;
    private string _name;
    private bool _isActive;
    private bool _isAvailable;

    internal LoadoutWheelItemVM(int index, Action<int> select, Action<LoadoutWheelItemVM, bool> setHovered)
    {
        Index = index;
        _select = select;
        _setHovered = setHovered;
        _label = LoadoutTexts.GetNumeral(index);
    }

    internal int Index { get; }

    [DataSourceProperty]
    public string Label
    {
        get => _label;
        set => SetField(ref _label, value, nameof(Label));
    }

    [DataSourceProperty]
    public string Name
    {
        get => _name;
        set => SetField(ref _name, value, nameof(Name));
    }

    [DataSourceProperty]
    public bool IsActive
    {
        get => _isActive;
        set => SetField(ref _isActive, value, nameof(IsActive));
    }

    [DataSourceProperty]
    public bool IsAvailable
    {
        get => _isAvailable;
        set
        {
            if (SetField(ref _isAvailable, value, nameof(IsAvailable)))
            {
                OnPropertyChangedWithValue(!value, nameof(IsUnavailable));
            }
        }
    }

    [DataSourceProperty]
    public bool IsUnavailable => !_isAvailable;

    public void ExecuteSelect() => _select(Index);

    public void ExecuteHoverBegin() => _setHovered(this, true);

    public void ExecuteHoverEnd() => _setHovered(this, false);
}

/// <summary>The button of one outfit, above the wheel.</summary>
public sealed class LoadoutOutfitVM : ViewModel
{
    private readonly Action<EquipmentType> _select;

    private string _name;
    private bool _isSelected;

    internal LoadoutOutfitVM(EquipmentType outfit, Action<EquipmentType> select)
    {
        Outfit = outfit;
        _select = select;
        _name = Outfits.GetName(outfit);
    }

    internal EquipmentType Outfit { get; }

    [DataSourceProperty]
    public string Name
    {
        get => _name;
        set => SetField(ref _name, value, nameof(Name));
    }

    [DataSourceProperty]
    public bool IsSelected
    {
        get => _isSelected;
        set => SetField(ref _isSelected, value, nameof(IsSelected));
    }

    public void ExecuteSelect() => _select(Outfit);
}
