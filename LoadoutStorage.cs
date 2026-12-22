using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using EquipmentType = TaleWorlds.Core.Equipment.EquipmentType;

namespace LoadoutSets;

/// <summary>
/// The sets of one hero for one outfit. Holds the gear of the inactive ones. The active set always lives in the hero's own
/// equipment, so its entry here stays empty: every item exists in exactly one place.
/// Fixed slots are shared by all the sets: switching leaves them alone, and whatever each set had
/// there is set aside in its entry, the active one included, until the slot is released.
/// </summary>
internal sealed class LoadoutStorage
{
    public const int DefaultSetCount = 3;
    public const int MaxSetCount = 6;
    public const int MaxNameLength = 20;

    // Braces and angle brackets would be read as markup by the game's texts.
    private static readonly char[] ForbiddenNameChars = { '{', '}', '<', '>', '\n', '\r' };

    private readonly List<Equipment> _sets;
    private readonly List<string> _names;

    // Tell the sets apart when some have been added or deleted since a copy was made.
    private readonly List<int> _ids;
    private int _nextId;

    /// <summary>Accepts whatever a save contains and fills in anything missing.</summary>
    /// <param name="fixedSlots">One bit per slot.</param>
    public LoadoutStorage(EquipmentType outfit, IEnumerable<Equipment> sets = null, int activeIndex = 0,
        IEnumerable<string> names = null, int fixedSlots = 0)
    {
        Outfit = outfit;
        _sets = (sets ?? Enumerable.Empty<Equipment>()).Select(set => set ?? new Equipment(outfit)).ToList();
        if (_sets.Count == 0)
        {
            _sets.AddRange(Enumerable.Range(0, DefaultSetCount).Select(_ => new Equipment(outfit)));
        }

        ActiveIndex = IsValidIndex(activeIndex) ? activeIndex : 0;
        _ids = Enumerable.Range(0, _sets.Count).ToList();
        _nextId = _sets.Count;
        _names = (names ?? Enumerable.Empty<string>())
            .Select(name => IsValidName(name) ? name?.Trim() ?? string.Empty : string.Empty)
            .Concat(Enumerable.Repeat(string.Empty, _sets.Count)).Take(_sets.Count).ToList();
        FixedSlots = Slots.Where(slot => (fixedSlots & GetBit(slot)) != 0).Sum(GetBit);
    }

    public EquipmentType Outfit { get; }

    public IReadOnlyList<Equipment> Sets => _sets;

    public int ActiveIndex { get; private set; }

    /// <summary>One bit per slot.</summary>
    public int FixedSlots { get; private set; }

    /// <summary>One per set; empty for sets the player has not named.</summary>
    public IReadOnlyList<string> Names => _names;

    public bool HasNames => _names.Any(name => name.Length > 0);

    public bool CanAdd => _sets.Count < MaxSetCount;

    public bool HasStoredItems => _sets.Any(HasItems);

    public bool IsInUse => HasStoredItems || ActiveIndex != 0;

    /// <summary>Whether there is anything worth saving.</summary>
    public bool IsChanged => IsInUse || HasNames || FixedSlots != 0 || _sets.Count != DefaultSetCount;

    public int StoredItemCount => _sets.Sum(CountItems);

    /// <summary>The slots that belong to these sets.</summary>
    public IEnumerable<EquipmentIndex> Slots => GetSlots(Outfit);

    /// <summary>Every slot, but the banner's only with the battle outfit: the game does not show it with the others.</summary>
    public static IEnumerable<EquipmentIndex> GetSlots(EquipmentType outfit) =>
        Enumerable.Range(0, Equipment.EquipmentSlotLength).Select(i => (EquipmentIndex)i)
            .Where(slot => slot != EquipmentIndex.ExtraWeaponSlot || outfit == EquipmentType.Battle);

    public bool HasItems(Equipment set) => CountItems(set) > 0;

    public int CountItems(Equipment set) => Slots.Count(slot => !set[slot].IsEmpty);

    public static bool IsValidName(string name) =>
        name == null || (name.Trim().Length <= MaxNameLength && name.IndexOfAny(ForbiddenNameChars) < 0);

    public bool IsValidIndex(int index) => index >= 0 && index < _sets.Count;

    public bool IsFixed(EquipmentIndex slot) => (FixedSlots & GetBit(slot)) != 0;

    /// <summary>Whether the gear has anything in the slots that change with the set.</summary>
    public bool HasChangingItems(Equipment gear) => Slots.Any(slot => !IsFixed(slot) && !gear[slot].IsEmpty);

    /// <summary>Names a set, or removes its name if it is blank.</summary>
    public void Rename(int index, string name)
    {
        if (IsValidIndex(index) && IsValidName(name))
        {
            _names[index] = name?.Trim() ?? string.Empty;
        }
    }

    /// <summary>Takes the names of the sets that are also in the other storage, wherever they are in it.</summary>
    public void CopyNames(LoadoutStorage source)
    {
        for (int i = 0; i < _names.Count; i++)
        {
            int index = source._ids.IndexOf(_ids[i]);
            if (index >= 0)
            {
                _names[i] = source._names[index];
            }
        }
    }

    /// <summary>Adds an empty set at the end, unless there are too many already.</summary>
    public bool Add()
    {
        if (!CanAdd)
        {
            return false;
        }

        _sets.Add(new Equipment(Outfit));
        _names.Add(string.Empty);
        _ids.Add(_nextId++);
        return true;
    }

    /// <summary>The set being worn cannot be deleted, so there is always at least one.</summary>
    public bool CanRemove(int index) => IsValidIndex(index) && index != ActiveIndex;

    /// <summary>Deletes a set and returns the items that were moved from it to the roster.</summary>
    public List<EquipmentElement> Remove(int index, ItemRoster roster)
    {
        if (!CanRemove(index))
        {
            return new List<EquipmentElement>();
        }

        List<EquipmentElement> moved = MoveTo(roster, _sets[index], Slots);
        _sets.RemoveAt(index);
        _names.RemoveAt(index);
        _ids.RemoveAt(index);
        if (index < ActiveIndex)
        {
            ActiveIndex--;
        }

        return moved;
    }

    /// <summary>From now on, switching sets leaves this slot as it is.</summary>
    public void Fix(EquipmentIndex slot)
    {
        if (Slots.Contains(slot))
        {
            FixedSlots |= GetBit(slot);
        }
    }

    /// <summary>
    /// Makes the slot change with the set again. The item in it stays on and becomes part of the active set,
    /// so if that one had another set aside, it is moved to the roster and returned.
    /// </summary>
    public List<EquipmentElement> Release(EquipmentIndex slot, ItemRoster roster)
    {
        if (!IsFixed(slot))
        {
            return new List<EquipmentElement>();
        }

        FixedSlots &= ~GetBit(slot);
        return MoveTo(roster, _sets[ActiveIndex], new[] { slot });
    }

    /// <summary>Stores the worn gear in the current set and puts on the requested one.</summary>
    public bool SwitchTo(int index, Equipment worn)
    {
        if (!IsValidIndex(index) || index == ActiveIndex)
        {
            return false;
        }

        Equipment outgoing = _sets[ActiveIndex];
        Equipment incoming = _sets[index];
        foreach (EquipmentIndex slot in Slots.Where(slot => !IsFixed(slot)))
        {
            // The active entry should be empty. If it is not (a damaged save), keep its item
            // by leaving it in the slot being vacated rather than overwriting it.
            EquipmentElement leftover = outgoing[slot];
            outgoing[slot] = worn[slot];
            worn[slot] = incoming[slot];
            incoming[slot] = leftover;
        }

        ActiveIndex = index;
        return true;
    }

    /// <summary>Moves all stored gear to the roster and returns the items that were moved.</summary>
    public List<EquipmentElement> MoveAllTo(ItemRoster roster) =>
        _sets.SelectMany(set => MoveTo(roster, set, Slots)).ToList();

    /// <summary>Drops items whose definition no longer exists, e.g. after removing an item mod.</summary>
    public int RemoveInvalidItems()
    {
        int removed = 0;
        foreach (Equipment set in _sets)
        {
            foreach (EquipmentIndex slot in Slots)
            {
                EquipmentElement element = set[slot];
                if (element.IsEmpty)
                {
                    continue;
                }

                if (!element.Item.IsReady || element.Item == DefaultItems.Trash)
                {
                    set[slot] = default;
                    removed++;
                }
                else if (element.ItemModifier != null && !element.ItemModifier.IsReady)
                {
                    // Only the modifier is dropped: a quest item is still one.
                    set[slot] = new EquipmentElement(element.Item, isQuestItem: element.IsQuestItem);
                }
            }
        }

        return removed;
    }

    public LoadoutStorage Clone()
    {
        var clone = new LoadoutStorage(Outfit, _sets.Select(set => new Equipment(set)), ActiveIndex, _names, FixedSlots);
        clone._ids.Clear();
        clone._ids.AddRange(_ids);
        clone._nextId = _nextId;
        return clone;
    }

    private static int GetBit(EquipmentIndex slot) => 1 << (int)slot;

    private static List<EquipmentElement> MoveTo(ItemRoster roster, Equipment set, IEnumerable<EquipmentIndex> slots)
    {
        var moved = new List<EquipmentElement>();
        foreach (EquipmentIndex slot in slots)
        {
            EquipmentElement element = set[slot];
            if (!element.IsEmpty)
            {
                roster.AddToCounts(element, 1);
                set[slot] = default;
                moved.Add(element);
            }
        }

        return moved;
    }
}
