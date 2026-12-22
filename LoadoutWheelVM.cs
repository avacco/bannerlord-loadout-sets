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

    // More than three sets need a wider circle. Decided once, so that nothing jumps when changing hero.
    private readonly bool _isLarge;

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
        _outfits = Outfits.All.Select(outfit => new LoadoutOutfitVM(outfit, ShowOutfit)).ToList();

        _isLarge = (onlyOutfit == null ? Outfits.All : new[] { onlyOutfit.Value })
            .SelectMany(getTargets).Any(target => target.SetCount > LoadoutStorage.DefaultSetCount);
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

    [DataSourceProperty]
    public float BackgroundSize => _isLarge ? 800f : 640f;

    [DataSourceProperty]
    public float TabsOffset => _isLarge ? -325f : -270f;

    [DataSourceProperty]
    public float HelpOffset => _isLarge ? 325f : 265f;

    [DataSourceProperty]
    public float DetailOffset => _isLarge ? 480f : 420f;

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
        HelpText = GetHelpText();
        Refresh();
    }

    private string GetHelpText()
    {
        var parts = new List<TextObject>();
        if (HasManyTargets)
        {
            parts.Add(new TextObject("{=LSetHelpHero}Mouse wheel: change hero"));
        }

        if (CanChangeOutfit)
        {
            parts.Add(new TextObject("{=LSetHelpOutfit}Q / E: change outfit"));
        }
        else if (LoadoutSettings.ChangeSeconds > 0f)
        {
            parts.Add(new TextObject("{=LSetHelpTime}Changing takes {SECONDS} s")
                .SetTextVariable("SECONDS", LoadoutSettings.ChangeSeconds.ToString("0.#")));
            parts.Add(LoadoutSettings.DoWoundsInterrupt
                ? new TextObject("{=LSetHelpInterruptWound}Being hurt, attacking or blocking interrupts it")
                : new TextObject("{=LSetHelpInterrupt}Attacking or blocking interrupts it"));
        }

        parts.Add(new TextObject("{=LSetHelpClose}Esc: close"));
        return string.Join("    ", parts);
    }

    /// <summary>The wheel stays open, for changing more than one hero or outfit.</summary>
    internal void Select(int index)
    {
        if (index >= _items.Count)
        {
            return;
        }

        if (Target.GetHeroesToSwitch(index).Count > 0)
        {
            _apply(Target, index);
            Refresh();
        }
    }

    /// <summary>For the key being let go over a set: that is a single choice, so the wheel is done.</summary>
    internal void SelectHovered()
    {
        if (_hovered?.IsAvailable == true)
        {
            Select(_hovered.Index);
            _close();
        }
    }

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

    internal void Refresh()
    {
        TargetName = Target.IsEveryone
            ? new TextObject("{=LSetEveryone}Everyone").ToString()
            : Target.Heroes[0].Name.ToString();
        if (!GetTab(Target.Outfit).IsSelected)
        {
            // A companion who came to the battle in a different outfit.
            TargetName += " (" + Outfits.GetName(Target.Outfit) + ")";
        }

        RefreshItemCount();
        foreach (LoadoutWheelItemVM item in _items)
        {
            item.Name = Target.GetName(item.Index);
            item.IsActive = Target.IsWorn(item.Index);
            item.IsAvailable = item.IsActive || Target.GetHeroesToSwitch(item.Index).Count > 0;
        }

        RefreshDetail();
    }

    private void RefreshItemCount()
    {
        int count = Target.SetCount;
        while (_items.Count < count)
        {
            _items.Add(new LoadoutWheelItemVM(_items.Count, Select, SetHovered));
        }

        while (_items.Count > count)
        {
            if (_hovered == _items[_items.Count - 1])
            {
                _hovered = null;
            }

            _items.RemoveAt(_items.Count - 1);
        }

        // Evenly around the circle, clockwise from the top.
        float distance = _isLarge ? 215f : 160f;
        foreach (LoadoutWheelItemVM item in _items)
        {
            double angle = 2 * Math.PI * item.Index / count;
            item.OffsetX = (float)(Math.Sin(angle) * distance);
            item.OffsetY = (float)(-Math.Cos(angle) * distance);
        }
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
    private float _offsetX;
    private float _offsetY;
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
    public float OffsetX
    {
        get => _offsetX;
        set => SetField(ref _offsetX, value, nameof(OffsetX));
    }

    [DataSourceProperty]
    public float OffsetY
    {
        get => _offsetY;
        set => SetField(ref _offsetY, value, nameof(OffsetY));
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
