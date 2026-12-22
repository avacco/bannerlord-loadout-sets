using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using EquipmentType = TaleWorlds.Core.Equipment.EquipmentType;

namespace LoadoutSets;

/// <summary>All the sets of one hero: a separate group for each outfit.</summary>
internal sealed class HeroLoadouts
{
    private readonly Dictionary<EquipmentType, LoadoutStorage> _outfits;

    public HeroLoadouts() : this(Outfits.All.Select(outfit => new LoadoutStorage(outfit)))
    {
    }

    /// <summary>Expects one storage per outfit.</summary>
    public HeroLoadouts(IEnumerable<LoadoutStorage> outfits)
    {
        _outfits = outfits.ToDictionary(storage => storage.Outfit);
    }

    public LoadoutStorage this[EquipmentType outfit] => _outfits[outfit];

    public bool HasStoredItems => _outfits.Values.Any(storage => storage.HasStoredItems);

    /// <summary>Whether there is anything worth saving.</summary>
    public bool IsInUse => _outfits.Values.Any(storage => storage.IsInUse || storage.HasNames);

    public int StoredItemCount => _outfits.Values.Sum(storage => storage.StoredItemCount);

    /// <summary>Moves all stored gear to the roster and returns the items that were moved.</summary>
    public List<EquipmentElement> MoveAllTo(ItemRoster roster) =>
        _outfits.Values.SelectMany(storage => storage.MoveAllTo(roster)).ToList();

    public int RemoveInvalidItems() => _outfits.Values.Sum(storage => storage.RemoveInvalidItems());

    public void CopyNames(HeroLoadouts source)
    {
        foreach (LoadoutStorage storage in _outfits.Values)
        {
            storage.CopyNames(source[storage.Outfit].Names);
        }
    }

    public HeroLoadouts Clone() => new HeroLoadouts(_outfits.Values.Select(storage => storage.Clone()));
}
