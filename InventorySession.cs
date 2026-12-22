using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Inventory;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using EquipmentType = TaleWorlds.Core.Equipment.EquipmentType;

namespace LoadoutSets;

/// <summary>
/// One opening of the inventory screen. The game undoes every change when the player cancels
/// or resets, so the sets must be rolled back with it or items would be duplicated or lost.
/// </summary>
internal sealed class InventorySession
{
    private static readonly FieldInfo CurrentCharacterField = Field("_currentCharacter");
    private static readonly MethodInfo UpdateRightCharacterMethod = Method("UpdateRightCharacter");
    private static readonly MethodInfo RefreshInformationValuesMethod = Method("RefreshInformationValues");
    private static readonly MethodInfo AfterTransferMethod =
        Method("AfterTransfer", typeof(InventoryLogic), typeof(List<TransferCommandResult>));

    private readonly InventoryLogic _logic;
    private readonly LoadoutRegistry _registry;
    private readonly LoadoutRegistry _snapshot;

    public InventorySession(InventoryLogic logic, LoadoutRegistry registry)
    {
        _logic = logic;
        _registry = registry;
        _snapshot = registry.Clone();
        _logic.AfterReset += OnAfterReset;
    }

    public event Action Changed;

    /// <summary>False if a game update renamed something this mod relies on.</summary>
    public static bool IsSupported =>
        CurrentCharacterField != null && UpdateRightCharacterMethod != null
        && RefreshInformationValuesMethod != null && AfterTransferMethod != null;

    public LoadoutRegistry Registry => _registry;

    public bool IsFor(InventoryLogic logic) => ReferenceEquals(_logic, logic);

    /// <summary>The outfit whose tab is selected.</summary>
    public static EquipmentType GetShownOutfit(SPInventoryVM inventory)
    {
        switch ((SPInventoryVM.EquipmentModes)inventory.EquipmentMode)
        {
            case SPInventoryVM.EquipmentModes.Civilian:
                return EquipmentType.Civilian;
            case SPInventoryVM.EquipmentModes.Stealth:
                return EquipmentType.Stealth;
            default:
                return EquipmentType.Battle;
        }
    }

    /// <summary>The hero whose gear is on screen, or null if their sets cannot be used now.</summary>
    public Hero GetShownHero(SPInventoryVM inventory)
    {
        var character = CurrentCharacterField.GetValue(inventory) as CharacterObject;
        Hero hero = character?.HeroObject;
        if (hero == null || !IsRolledBackOnCancel(character))
        {
            return null;
        }

        return LoadoutRegistry.CanChangeGear(hero) && Outfits.GetGear(hero, GetShownOutfit(inventory)) != null ? hero : null;
    }

    public bool SwitchTo(int index, SPInventoryVM inventory)
    {
        Hero hero = GetShownHero(inventory);
        EquipmentType outfit = GetShownOutfit(inventory);
        if (hero == null || !_registry.Get(hero, outfit).SwitchTo(index, Outfits.GetGear(hero, outfit)))
        {
            return false;
        }

        inventory.ExecuteClearSelectedItem();
        UpdateRightCharacterMethod.Invoke(inventory, null);
        RefreshInformationValuesMethod.Invoke(inventory, null);
        hero.PartyBelongedTo?.Party.SetVisualAsDirty();
        Changed?.Invoke();
        return true;
    }

    public void Add(Hero hero, EquipmentType outfit)
    {
        if (_registry.Get(hero, outfit).Add())
        {
            Changed?.Invoke();
        }
    }

    /// <summary>Deletes a set and moves its gear to the open inventory.</summary>
    public void Remove(Hero hero, EquipmentType outfit, int index, SPInventoryVM inventory) =>
        MoveToInventory(roster => _registry.Get(hero, outfit).Remove(index, roster), inventory);

    /// <summary>
    /// Fixes a slot, so that it no longer changes with the set, or releases it. The result is what
    /// had to be moved to the open inventory because the active set had it set aside.
    /// </summary>
    public List<EquipmentElement> ToggleFixed(Hero hero, EquipmentType outfit, EquipmentIndex slot, SPInventoryVM inventory)
    {
        LoadoutStorage storage = _registry.Get(hero, outfit);
        if (storage.IsFixed(slot))
        {
            return MoveToInventory(roster => storage.Release(slot, roster), inventory);
        }

        storage.Fix(slot);
        Changed?.Invoke();
        return new List<EquipmentElement>();
    }

    /// <summary>Moves the stored gear of the given heroes, wherever they are, to the open inventory.</summary>
    public void Unload(IEnumerable<Hero> heroes, SPInventoryVM inventory) =>
        MoveToInventory(roster => heroes.SelectMany(hero => _registry.Get(hero).MoveAllTo(roster)).ToList(), inventory);

    private List<EquipmentElement> MoveToInventory(Func<ItemRoster, List<EquipmentElement>> move, SPInventoryVM inventory)
    {
        // The roster on screen is the one the game restores on cancel. It is not always the main party's.
        if (!(_logic.GetElementsInRoster(InventoryLogic.InventorySide.PlayerInventory) is ItemRoster roster))
        {
            return new List<EquipmentElement>();
        }

        List<EquipmentElement> moved = move(roster);
        if (moved.Count > 0)
        {
            // Report the items as ordinary transfers so filters, sorting and locks are kept.
            List<TransferCommandResult> results = moved.Select(element =>
            {
                ItemRosterElement entry = roster.GetElementCopyAtIndex(roster.FindIndexOfElement(element));
                return new TransferCommandResult(InventoryLogic.InventorySide.PlayerInventory, entry, 1, entry.Amount,
                    EquipmentIndex.None, CharacterObject.PlayerCharacter);
            }).ToList();
            AfterTransferMethod.Invoke(inventory, new object[] { _logic, results });
            RefreshInformationValuesMethod.Invoke(inventory, null);
        }

        Changed?.Invoke();
        return moved;
    }

    /// <summary>The game only restores the gear of heroes in these two parties.</summary>
    private bool IsRolledBackOnCancel(CharacterObject character) =>
        _logic.OwnerParty?.MemberRoster.Contains(character) == true
        || (_logic.IsOtherPartyFromPlayerClan && _logic.LeftMemberRoster != null
            && _logic.OtherParty?.MobileParty?.MemberRoster.Contains(character) == true);

    private void OnAfterReset(InventoryLogic logic, bool fromCancel)
    {
        _registry.RestoreFrom(_snapshot);
        Changed?.Invoke();
    }

    private static FieldInfo Field(string name) =>
        typeof(SPInventoryVM).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

    private static MethodInfo Method(string name, params Type[] parameters) =>
        typeof(SPInventoryVM).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic, null, parameters, null);
}
