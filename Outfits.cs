using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using EquipmentType = TaleWorlds.Core.Equipment.EquipmentType;

namespace LoadoutSets;

/// <summary>The three outfits every hero has at once. Each has its own sets.</summary>
internal static class Outfits
{
    public static readonly IReadOnlyList<EquipmentType> All =
        new[] { EquipmentType.Battle, EquipmentType.Civilian, EquipmentType.Stealth };

    /// <summary>
    /// What the hero wears in that outfit, or null if sets cannot be used with it. A hero without
    /// an outfit of their own is given one shared by everybody, which must not be changed. And
    /// cancelling the inventory restores each outfit by its type, so a mislabelled one is not restored.
    /// </summary>
    public static Equipment GetGear(Hero hero, EquipmentType outfit)
    {
        Campaign campaign = Campaign.Current;
        Equipment gear;
        Equipment shared;
        switch (outfit)
        {
            case EquipmentType.Battle:
                gear = hero.BattleEquipment;
                shared = campaign?.DeadBattleEquipment;
                break;
            case EquipmentType.Civilian:
                gear = hero.CivilianEquipment;
                shared = campaign?.DeadCivilianEquipment;
                break;
            case EquipmentType.Stealth:
                gear = hero.StealthEquipment;
                shared = campaign?.DefaultStealthEquipment;
                break;
            default:
                return null;
        }

        return gear != null && gear != shared && gear.ItemEquipmentType == outfit ? gear : null;
    }

    public static string GetName(EquipmentType outfit)
    {
        switch (outfit)
        {
            case EquipmentType.Civilian:
                return new TextObject("{=LSetCivilian}Civilian").ToString();
            case EquipmentType.Stealth:
                return new TextObject("{=LSetStealth}Stealth").ToString();
            default:
                return new TextObject("{=LSetBattle}Battle").ToString();
        }
    }
}
