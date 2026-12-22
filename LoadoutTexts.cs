using System.Collections.Generic;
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
        string[] numerals = { "I", "II", "III", "IV", "V", "VI" };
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

    /// <summary>
    /// What the hero wears with a set, one item per line, and then what the set had in slots that are now fixed.
    /// </summary>
    public static string GetSetContents(Hero hero, LoadoutStorage storage, int index)
    {
        Equipment worn = Outfits.GetGear(hero, storage.Outfit);
        Equipment stored = storage.Sets[index];
        var lines = new List<string>();
        var asideLines = new List<string>();
        foreach (EquipmentIndex slot in LoadoutStorage.Slots)
        {
            bool isFixed = storage.IsFixed(slot);
            EquipmentElement item = (isFixed || index == storage.ActiveIndex ? worn?[slot] : stored[slot]) ?? default;
            if (!item.IsEmpty)
            {
                string name = item.GetModifiedItemName().ToString();
                lines.Add(isFixed ? new TextObject("{=LSetFixedItem}{ITEM} (fixed)").SetTextVariable("ITEM", name).ToString() : name);
            }

            if (isFixed && !stored[slot].IsEmpty)
            {
                asideLines.Add(stored[slot].GetModifiedItemName().ToString());
            }
        }

        if (lines.Count == 0)
        {
            lines.Add(new TextObject("{=LSetEmpty}Empty").ToString());
        }

        if (asideLines.Count > 0)
        {
            lines.Add(string.Empty);
            lines.Add(new TextObject("{=LSetAside}Set aside while the slot is fixed:").ToString());
            lines.AddRange(asideLines);
        }

        return string.Join("\n", lines);
    }
}
