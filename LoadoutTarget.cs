using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using EquipmentType = TaleWorlds.Core.Equipment.EquipmentType;

namespace LoadoutSets;

/// <summary>Who the wheel acts on: one hero, or the player and companions together, in one outfit.</summary>
internal sealed class LoadoutTarget
{
    private readonly LoadoutRegistry _registry;

    private LoadoutTarget(LoadoutRegistry registry, EquipmentType outfit, IEnumerable<Hero> heroes)
    {
        _registry = registry;
        Outfit = outfit;
        Heroes = heroes.ToList();
    }

    public EquipmentType Outfit { get; }

    public IReadOnlyList<Hero> Heroes { get; }

    public bool IsEveryone => Heroes.Count > 1;

    /// <summary>
    /// The player, then everyone at once, then each companion. Companions whose sets have
    /// never been used are left out: there is nothing to switch them to.
    /// </summary>
    public static List<LoadoutTarget> CreateAll(
        LoadoutRegistry registry, EquipmentType outfit, Hero player, IEnumerable<Hero> companions) =>
        CreateAll(registry, outfit, player, companions.Select(hero => (hero, outfit)));

    /// <summary>
    /// The same when each companion may be wearing a different outfit, as in some hideouts.
    /// "Everyone" is then the player and those dressed like them.
    /// </summary>
    public static List<LoadoutTarget> CreateAll(
        LoadoutRegistry registry, EquipmentType outfit, Hero player, IEnumerable<(Hero Hero, EquipmentType Outfit)> companions)
    {
        var targets = new List<LoadoutTarget> { new LoadoutTarget(registry, outfit, new[] { player }) };
        List<(Hero Hero, EquipmentType Outfit)> used = companions.Where(companion => companion.Hero != player
            && registry.Get(companion.Hero, companion.Outfit).IsInUse && Outfits.GetGear(companion.Hero, companion.Outfit) != null).ToList();
        List<Hero> alike = used.Where(companion => companion.Outfit == outfit).Select(companion => companion.Hero).ToList();
        if (alike.Count > 0)
        {
            targets.Add(new LoadoutTarget(registry, outfit, new[] { player }.Concat(alike)));
        }

        targets.AddRange(used.Select(companion => new LoadoutTarget(registry, companion.Outfit, new[] { companion.Hero })));
        return targets;
    }

    /// <summary>How many sets to offer. Not everyone may have that many.</summary>
    public int SetCount => Heroes.Max(hero => _registry.Get(hero, Outfit).Sets.Count);

    public bool IsWorn(int index) => Heroes.All(hero => _registry.Get(hero, Outfit).ActiveIndex == index);

    /// <summary>Heroes with gear waiting in that set. The rest keep what they wear, so nobody is left undressed.</summary>
    public List<Hero> GetHeroesToSwitch(int index) => Heroes.Where(hero =>
    {
        LoadoutStorage storage = _registry.Get(hero, Outfit);
        return storage.IsValidIndex(index) && storage.ActiveIndex != index && storage.HasChangingItems(storage.Sets[index])
            && Outfits.GetGear(hero, Outfit) != null;
    }).ToList();

    /// <summary>Switches every hero who has that set and returns them.</summary>
    public List<Hero> SwitchTo(int index)
    {
        List<Hero> heroes = GetHeroesToSwitch(index);
        foreach (Hero hero in heroes)
        {
            _registry.Get(hero, Outfit).SwitchTo(index, Outfits.GetGear(hero, Outfit));
        }

        return heroes;
    }

    /// <summary>The name of the set, or empty if it has none or the heroes call it differently.</summary>
    public string GetName(int index)
    {
        List<string> names = Heroes.Select(hero => _registry.Get(hero, Outfit))
            .Where(storage => storage.IsValidIndex(index)).Select(storage => storage.Names[index]).Distinct().ToList();
        return names.Count == 1 ? names[0] : string.Empty;
    }

    /// <summary>How to refer to the set when only these heroes are concerned.</summary>
    public string GetSetName(List<Hero> heroes, int index) => heroes.Count == 1
        ? LoadoutTexts.GetSetName(_registry.Get(heroes[0], Outfit), index)
        : LoadoutTexts.GetNumeral(index);

    public string GetTitle(int index) => LoadoutTexts.GetSetTitle(
        IsEveryone ? LoadoutTexts.GetNumeral(index) : LoadoutTexts.GetSetName(_registry.Get(Heroes[0], Outfit), index), IsWorn(index));

    public string GetContents(int index)
    {
        if (!IsEveryone)
        {
            return LoadoutTexts.GetSetContents(Heroes[0], _registry.Get(Heroes[0], Outfit), index);
        }

        return string.Join("\n", GetHeroesToSwitch(index).Select(hero =>
        {
            string name = _registry.Get(hero, Outfit).Names[index];
            return name.Length > 0 ? hero.Name + " (" + name + ")" : hero.Name.ToString();
        }));
    }
}
