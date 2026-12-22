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
/// </summary>
internal sealed class LoadoutStorage
{
    public const int SetCount = 3;
    public const int MaxNameLength = 20;

    // Braces and angle brackets would be read as markup by the game's texts.
    private static readonly char[] ForbiddenNameChars = { '{', '}', '<', '>', '\n', '\r' };

    private readonly string[] _names;

    public EquipmentType Outfit { get; }

    public List<Equipment> Sets { get; }

    public int ActiveIndex { get; private set; }

    /// <summary>Accepts whatever a save contains and fills in anything missing.</summary>
    public LoadoutStorage(EquipmentType outfit, List<Equipment> sets = null, int activeIndex = 0, IEnumerable<string> names = null)
    {
        Outfit = outfit;
        Sets = (sets ?? new List<Equipment>()).Select(set => set ?? new Equipment(outfit)).ToList();
        while (Sets.Count < SetCount)
        {
            Sets.Add(new Equipment(outfit));
        }

        ActiveIndex = activeIndex >= 0 && activeIndex < Sets.Count ? activeIndex : 0;
        _names = new string[Sets.Count];
        CopyNames(names ?? new string[0]);
    }

    /// <summary>One per set; empty for sets the player has not named.</summary>
    public IReadOnlyList<string> Names => _names;

    public bool HasNames => _names.Any(name => name.Length > 0);

    public bool IsValidIndex(int index) => index >= 0 && index < Sets.Count;

    public bool HasStoredItems => Sets.Any(HasItems);

    public bool IsInUse => HasStoredItems || ActiveIndex != 0;

    public int StoredItemCount => Sets.Sum(set => Slots.Count(slot => !set[slot].IsEmpty));

    public static bool HasItems(Equipment set) => Slots.Any(slot => !set[slot].IsEmpty);

    /// <summary>
    /// Every slot except the banner. Banners can be quest items and belong to the
    /// character rather than to a fighting style, so they stay put.
    /// </summary>
    public static IEnumerable<EquipmentIndex> Slots
    {
        get
        {
            for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
            {
                if (i != (int)EquipmentIndex.ExtraWeaponSlot)
                {
                    yield return (EquipmentIndex)i;
                }
            }
        }
    }

    public static bool IsValidName(string name) =>
        name == null || (name.Trim().Length <= MaxNameLength && name.IndexOfAny(ForbiddenNameChars) < 0);

    /// <summary>Names a set, or removes its name if it is blank.</summary>
    public void Rename(int index, string name)
    {
        if (IsValidIndex(index) && IsValidName(name))
        {
            _names[index] = name?.Trim() ?? string.Empty;
        }
    }

    public void CopyNames(IEnumerable<string> names)
    {
        string[] source = names.ToArray();
        for (int i = 0; i < _names.Length; i++)
        {
            string name = i < source.Length ? source[i] : null;
            _names[i] = IsValidName(name) ? name?.Trim() ?? string.Empty : string.Empty;
        }
    }

    /// <summary>Stores the worn gear in the current set and puts on the requested one.</summary>
    public bool SwitchTo(int index, Equipment worn)
    {
        if (!IsValidIndex(index) || index == ActiveIndex)
        {
            return false;
        }

        Equipment outgoing = Sets[ActiveIndex];
        Equipment incoming = Sets[index];
        foreach (EquipmentIndex slot in Slots)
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
    public List<EquipmentElement> MoveAllTo(ItemRoster roster)
    {
        var moved = new List<EquipmentElement>();
        foreach (Equipment set in Sets)
        {
            foreach (EquipmentIndex slot in Slots)
            {
                EquipmentElement element = set[slot];
                if (element.IsEmpty)
                {
                    continue;
                }

                roster.AddToCounts(element, 1);
                set[slot] = default;
                moved.Add(element);
            }
        }

        return moved;
    }

    /// <summary>Drops items whose definition no longer exists, e.g. after removing an item mod.</summary>
    public int RemoveInvalidItems()
    {
        int removed = 0;
        foreach (Equipment set in Sets)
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
                    set[slot] = new EquipmentElement(element.Item);
                }
            }
        }

        return removed;
    }

    public LoadoutStorage Clone() => new LoadoutStorage(Outfit, Sets.Select(set => new Equipment(set)).ToList(), ActiveIndex, _names);
}
