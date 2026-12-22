using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using EquipmentType = TaleWorlds.Core.Equipment.EquipmentType;

namespace LoadoutSets;

/// <summary>
/// The sets of every hero. The player's are kept apart because they belong to whoever is
/// being played: when the main hero dies, the heir takes them over.
/// </summary>
internal sealed class LoadoutRegistry
{
    private readonly Func<Hero> _getPlayer;
    private Dictionary<Hero, HeroLoadouts> _others;

    public LoadoutRegistry(Func<Hero> getPlayer, HeroLoadouts player = null, Dictionary<Hero, HeroLoadouts> others = null)
    {
        _getPlayer = getPlayer;
        _others = others ?? new Dictionary<Hero, HeroLoadouts>();
        Player = player ?? new HeroLoadouts();
    }

    public HeroLoadouts Player { get; private set; }

    /// <summary>Heroes other than the player whose sets have ever been used, named or changed in any way.</summary>
    public IReadOnlyList<KeyValuePair<Hero, HeroLoadouts>> Others =>
        _others.Where(entry => entry.Value.IsInUse).ToList();

    public IEnumerable<HeroLoadouts> All => _others.Values.Concat(new[] { Player });

    public bool HasStoredItems => All.Any(storage => storage.HasStoredItems);

    /// <summary>Whether the player decides what this hero wears.</summary>
    public static bool CanChangeGear(Hero hero) =>
        hero == Hero.MainHero || (hero.Clan == Clan.PlayerClan && hero.CanHeroEquipmentBeChanged());

    public HeroLoadouts Get(Hero hero)
    {
        if (hero == _getPlayer())
        {
            return Player;
        }

        if (!_others.TryGetValue(hero, out HeroLoadouts storage))
        {
            storage = new HeroLoadouts();
            _others.Add(hero, storage);
        }

        return storage;
    }

    public LoadoutStorage Get(Hero hero, EquipmentType outfit) => Get(hero)[outfit];

    public List<Hero> GetHeroesWithStoredItems()
    {
        var heroes = new List<Hero>();
        if (Player.HasStoredItems)
        {
            heroes.Add(_getPlayer());
        }

        heroes.AddRange(_others.Where(entry => entry.Value.HasStoredItems).Select(entry => entry.Key));
        return heroes;
    }

    /// <summary>Forgets a hero and hands over their sets, or null if they never had any.</summary>
    public HeroLoadouts RemoveOther(Hero hero)
    {
        _others.TryGetValue(hero, out HeroLoadouts storage);
        _others.Remove(hero);
        return storage;
    }

    public LoadoutRegistry Clone() =>
        new LoadoutRegistry(_getPlayer, Player.Clone(), _others.ToDictionary(entry => entry.Key, entry => entry.Value.Clone()));

    /// <summary>
    /// Goes back to the snapshot's sets, with the gear and fixed slots they had. Only the names given
    /// since then are kept: they have nothing to do with what the game undoes.
    /// </summary>
    public void RestoreFrom(LoadoutRegistry snapshot)
    {
        LoadoutRegistry copy = snapshot.Clone();
        copy.Player.CopyNames(Player);
        foreach (KeyValuePair<Hero, HeroLoadouts> entry in _others)
        {
            copy.Get(entry.Key).CopyNames(entry.Value);
        }

        Player = copy.Player;
        _others = copy._others;
    }
}
