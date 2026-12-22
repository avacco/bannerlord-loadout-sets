using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using EquipmentType = TaleWorlds.Core.Equipment.EquipmentType;

namespace LoadoutSets;

/// <summary>
/// Puts another set on a character who is already in a battle. Remembers the ammunition, shield damage
/// and dropped weapons of each set, so that switching back and forth does not restore them.
/// </summary>
internal sealed class BattleGear
{
    // These stay as they entered the battle: the game takes the hero's banner on arrival, to give it to
    // the formation they lead, and the horse is a separate creature in the field, already with its rider
    // or left somewhere.
    private static readonly EquipmentIndex[] UnchangeableSlots =
        { EquipmentIndex.ExtraWeaponSlot, EquipmentIndex.Horse, EquipmentIndex.HorseHarness };

    private readonly Dictionary<(Agent Agent, EquipmentType Outfit, int Set), MissionWeapon[]> _usedWeapons =
        new Dictionary<(Agent, EquipmentType, int), MissionWeapon[]>();

    /// <summary>
    /// The outfit the hero brought to the battle, or null if they are wearing something that is not
    /// theirs, such as the gear lent for tournaments.
    /// </summary>
    public static EquipmentType? GetWornOutfit(Hero hero, Agent agent) =>
        GetWornOutfit(hero, agent.SpawnEquipment, agent.Mission.DoesMissionRequireCivilianEquipment);

    public static EquipmentType? GetWornOutfit(Hero hero, Equipment worn, bool isCivilianFirst)
    {
        EquipmentType[] order = isCivilianFirst
            ? new[] { EquipmentType.Civilian, EquipmentType.Battle, EquipmentType.Stealth }
            : new[] { EquipmentType.Battle, EquipmentType.Stealth, EquipmentType.Civilian };
        foreach (EquipmentType outfit in order)
        {
            Equipment gear = Outfits.GetGear(hero, outfit);
            if (gear != null && worn != null && LoadoutStorage.GetSlots(outfit).Except(UnchangeableSlots).All(slot => IsSame(gear[slot], worn[slot])))
            {
                return outfit;
            }
        }

        return null;
    }

    /// <summary>The gear of a set as worn in this battle: all of it but the slots that cannot change here.</summary>
    public static Equipment Combine(Equipment gear, Equipment worn)
    {
        var combined = new Equipment(gear);
        foreach (EquipmentIndex slot in UnchangeableSlots)
        {
            combined[slot] = worn[slot];
        }

        return combined;
    }

    /// <summary>Switches the hero's set for good, as on the map, and dresses the character in the battle accordingly.</summary>
    public void SwitchTo(Agent agent, LoadoutStorage storage, Equipment gear, int index)
    {
        MissionWeapon[] current = Enumerable.Range(0, (int)EquipmentIndex.NumAllWeaponSlots).Select(slot => agent.Equipment[slot]).ToArray();
        int previous = storage.ActiveIndex;
        if (!storage.SwitchTo(index, gear))
        {
            return;
        }

        _usedWeapons[(agent, storage.Outfit, previous)] = current;
        _usedWeapons.TryGetValue((agent, storage.Outfit, index), out MissionWeapon[] weapons);
        PutOn(agent, Combine(gear, agent.SpawnEquipment), GetWeapons(storage, current, weapons));
    }

    /// <summary>
    /// The weapon to put in each slot, or null for a new one. A slot that does not change with the set keeps
    /// what it has, with the ammunition left, and stays empty if it was dropped.
    /// </summary>
    public static MissionWeapon?[] GetWeapons(LoadoutStorage storage, MissionWeapon[] current, MissionWeapon[] used) =>
        current.Select((weapon, slot) => slot == (int)EquipmentIndex.ExtraWeaponSlot || storage.IsFixed((EquipmentIndex)slot) ? weapon : used?[slot]).ToArray();

    /// <summary>
    /// The same steps as Agent.UpdateSpawnEquipmentAndRefreshVisuals, which the game uses when gear changes
    /// during a mission. That method always hands out new weapons, so it cannot be called directly.
    /// </summary>
    private static void PutOn(Agent agent, Equipment gear, MissionWeapon?[] weapons)
    {
        agent.InitializeSpawnEquipment(gear);
        agent.AgentVisuals.ClearVisualComponents(false, false);
        agent.Mission.OnEquipItemsFromSpawnEquipment(agent, Agent.CreationType.FromCharacterObj);
        agent.AgentVisuals.ClearAllWeaponMeshes();

        agent.Equipment.FillFrom(gear, agent.Origin?.Banner);

        // Extra ammunition and sturdier shields from perks, which the game adds when a character enters.
        AgentStatCalculateModel model = MissionGameModels.Current.AgentStatCalculateModel;
        model.InitializeMissionEquipment(agent);
        if (agent.Mission.IsDeploymentFinished)
        {
            model.InitializeMissionEquipmentAfterDeploymentFinished(agent);
        }

        for (int slot = 0; slot < weapons.Length; slot++)
        {
            if (weapons[slot] is MissionWeapon weapon)
            {
                agent.Equipment[slot] = weapon;
            }
        }

        agent.CheckEquipmentForCapeClothSimulationStateChange();
        agent.EquipItemsFromSpawnEquipment(true, true, false, 0);
        agent.UpdateAgentProperties();
        if (!agent.Mission.DoesMissionRequireCivilianEquipment)
        {
            agent.WieldInitialWeapons();
        }

        agent.PreloadForRendering();
    }

    private static bool IsSame(EquipmentElement a, EquipmentElement b) => a.Item == b.Item && a.ItemModifier == b.ItemModifier;
}
