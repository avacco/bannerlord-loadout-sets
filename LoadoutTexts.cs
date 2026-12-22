using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using EquipmentType = TaleWorlds.Core.Equipment.EquipmentType;

namespace LoadoutSets;

/// <summary>Wording shared by the inventory buttons and the wheels of the map and the battle.</summary>
internal static class LoadoutTexts
{
    public static string GetNumeral(int index)
    {
        string[] numerals = { "I", "II", "III", "IV", "V" };
        return index < numerals.Length ? numerals[index] : (index + 1).ToString();
    }

    /// <summary>The numeral, followed by the player's name for the set if it has one.</summary>
    public static string GetSetName(LoadoutStorage storage, int index)
    {
        string name = storage.Names[index];
        return name.Length > 0 ? GetNumeral(index) + " - " + name : GetNumeral(index);
    }

    public static string GetSetTitle(string setName, bool isActive)
    {
        TextObject title = isActive
            ? new TextObject("{=LSetActive}Set {SET} (equipped)")
            : new TextObject("{=LSetInactive}Set {SET}");
        title.SetTextVariable("SET", setName);
        return title.ToString();
    }

    public static TextObject GetSwitchedMessage(List<Hero> heroes, EquipmentType outfit, string setName)
    {
        TextObject message = heroes.Count == 1
            ? new TextObject("{=LSetSwitched}{HERO} - {OUTFIT}: set {SET} equipped.").SetTextVariable("HERO", heroes[0].Name)
            : new TextObject("{=LSetSwitchedMany}{OUTFIT}: {COUNT} heroes switched to set {SET}.").SetTextVariable("COUNT", heroes.Count);
        return message.SetTextVariable("OUTFIT", Outfits.GetName(outfit)).SetTextVariable("SET", setName);
    }

    /// <summary>The items of a set, one per line.</summary>
    public static string GetSetContents(Hero hero, LoadoutStorage storage, int index)
    {
        Equipment gear = index == storage.ActiveIndex ? Outfits.GetGear(hero, storage.Outfit) : storage.Sets[index];
        string[] names = LoadoutStorage.Slots
            .Where(slot => gear != null && !gear[slot].IsEmpty)
            .Select(slot => gear[slot].GetModifiedItemName().ToString())
            .ToArray();
        return names.Length > 0 ? string.Join("\n", names) : new TextObject("{=LSetEmpty}Empty").ToString();
    }
}
