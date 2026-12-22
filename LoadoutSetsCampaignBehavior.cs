using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using EquipmentType = TaleWorlds.Core.Equipment.EquipmentType;

namespace LoadoutSets;

/// <summary>Keeps the sets inside the save game, using only types the base game can load.</summary>
internal sealed class LoadoutSetsCampaignBehavior : CampaignBehaviorBase
{
    public LoadoutRegistry Registry { get; private set; } = new LoadoutRegistry(() => Hero.MainHero);

    public override void RegisterEvents()
    {
        // Late enough for player-crafted weapons to have been rebuilt.
        CampaignEvents.OnAfterSessionLaunchedEvent.AddNonSerializedListener(this, OnAfterSessionLaunched);
        CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, OnHourlyTick);
        CampaignEvents.OnPlayerCharacterChangedEvent.AddNonSerializedListener(this, OnPlayerCharacterChanged);
    }

    public override void SyncData(IDataStore dataStore)
    {
        IReadOnlyList<KeyValuePair<Hero, HeroLoadouts>> others = Registry.Others;
        List<Hero> heroes = others.Select(entry => entry.Key).ToList();
        dataStore.SyncData("_loadoutSetsHeroes", ref heroes);

        // Keys missing from older saves leave the variables as they are, which is empty.
        var player = new List<LoadoutStorage>();
        var otherOutfits = new List<List<LoadoutStorage>>();
        foreach (EquipmentType outfit in Outfits.All)
        {
            string key = GetSaveKey(outfit);
            LoadoutStorage current = Registry.Player[outfit];
            List<Equipment> playerSets = current.Sets.ToList();
            int playerActiveIndex = current.ActiveIndex;
            List<string> playerNames = current.Names.ToList();
            int playerFixedSlots = current.FixedSlots;
            dataStore.SyncData(key, ref playerSets);
            dataStore.SyncData(key + "ActiveIndex", ref playerActiveIndex);
            dataStore.SyncData(key + "Names", ref playerNames);
            dataStore.SyncData(key + "FixedSlots", ref playerFixedSlots);
            player.Add(new LoadoutStorage(outfit, playerSets, playerActiveIndex, playerNames, playerFixedSlots));

            // Other heroes: parallel lists. The sets and names of each one are consecutive.
            List<LoadoutStorage> storages = others.Select(entry => entry.Value[outfit]).ToList();
            List<int> activeIndices = storages.Select(storage => storage.ActiveIndex).ToList();
            List<Equipment> sets = storages.SelectMany(storage => storage.Sets).ToList();
            List<string> names = storages.SelectMany(storage => storage.Names).ToList();
            List<int> counts = storages.Select(storage => storage.Sets.Count).ToList();
            List<int> fixedSlots = storages.Select(storage => storage.FixedSlots).ToList();
            dataStore.SyncData(key + "HeroActiveIndices", ref activeIndices);
            dataStore.SyncData(key + "HeroSets", ref sets);
            dataStore.SyncData(key + "HeroNames", ref names);
            dataStore.SyncData(key + "HeroSetCounts", ref counts);
            dataStore.SyncData(key + "HeroFixedSlots", ref fixedSlots);
            otherOutfits.Add(Unpack(outfit, heroes?.Count ?? 0, activeIndices, sets, names, counts, fixedSlots));
        }

        if (!dataStore.IsLoading)
        {
            return;
        }

        var loaded = new Dictionary<Hero, HeroLoadouts>();
        for (int i = 0; heroes != null && i < heroes.Count; i++)
        {
            if (heroes[i] != null)
            {
                loaded[heroes[i]] = new HeroLoadouts(otherOutfits.Select(storages => storages[i]));
            }
        }

        Registry = new LoadoutRegistry(() => Hero.MainHero, new HeroLoadouts(player), loaded);
    }

    /// <summary>These are in existing saves and must not change. The battle one dates from v1.0.0.</summary>
    private static string GetSaveKey(EquipmentType outfit)
    {
        switch (outfit)
        {
            case EquipmentType.Civilian:
                return "_loadoutSetsCivilian";
            case EquipmentType.Stealth:
                return "_loadoutSetsStealth";
            default:
                return "_loadoutSets";
        }
    }

    private static List<LoadoutStorage> Unpack(EquipmentType outfit, int heroCount,
        List<int> activeIndices, List<Equipment> sets, List<string> names, List<int> counts, List<int> fixedSlots)
    {
        var result = new List<LoadoutStorage>();
        int start = 0;
        for (int i = 0; i < heroCount; i++)
        {
            // Saves from before v1.9.0 have no counts: every hero had the same number of sets.
            int count = GetOrDefault(counts, i, LoadoutStorage.DefaultSetCount);
            result.Add(new LoadoutStorage(outfit, sets?.Skip(start).Take(count), GetOrDefault(activeIndices, i, 0),
                names?.Skip(start).Take(count), GetOrDefault(fixedSlots, i, 0)));
            start += count;
        }

        return result;
    }

    private static int GetOrDefault(List<int> values, int index, int defaultValue) =>
        values != null && index < values.Count ? values[index] : defaultValue;

    private void OnAfterSessionLaunched(CampaignGameStarter starter)
    {
        int removed = Registry.All.Sum(loadouts => loadouts.RemoveInvalidItems());
        if (removed > 0)
        {
            var message = new TextObject("{=LSetInvalid}Loadout Sets: {COUNT} stored item(s) no longer exist in the game and were removed.");
            message.SetTextVariable("COUNT", removed);
            InformationManager.DisplayMessage(new InformationMessage(message.ToString(), Colors.Red));
        }
    }

    /// <summary>
    /// Recovers the gear of heroes who died or left the clan. Checked on the hour instead of
    /// reacting to each event, because those can fire while a loot screen is open and
    /// cancelling that screen would undo the inventory change but not this one.
    /// </summary>
    private void OnHourlyTick()
    {
        MobileParty party = MobileParty.MainParty;
        if (party == null || !party.IsActive || GameStateManager.Current?.ActiveState is InventoryState)
        {
            return;
        }

        foreach (Hero hero in Registry.Others.Select(entry => entry.Key).ToList())
        {
            if (!hero.IsAlive || hero.Clan != Clan.PlayerClan)
            {
                ReturnGearOf(hero, party);
            }
        }
    }

    private void OnPlayerCharacterChanged(Hero oldPlayer, Hero newPlayer, MobileParty newMainParty, bool isMainPartyChanged)
    {
        // The heir takes over the player's sets, so any they had as a companion are unloaded.
        ReturnGearOf(newPlayer, newMainParty);
    }

    private void ReturnGearOf(Hero hero, MobileParty party)
    {
        HeroLoadouts loadouts = Registry.RemoveOther(hero);
        int count = loadouts?.MoveAllTo(party.ItemRoster).Count ?? 0;
        if (count > 0)
        {
            var message = new TextObject("{=LSetRecovered}{COUNT} item(s) from the inactive sets of {HERO} were returned to your inventory.");
            message.SetTextVariable("COUNT", count);
            message.SetTextVariable("HERO", hero.Name);
            InformationManager.DisplayMessage(new InformationMessage(message.ToString()));
        }
    }
}
