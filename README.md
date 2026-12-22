# Loadout Sets

**English** | [Español](README.es.md)

Keep several complete sets of gear on every hero and switch between them with a click: in the inventory, on the campaign map or in the middle of a battle.

The gear of the sets you are not using stays with its hero, **outside the party inventory**. You cannot sell, discard or give it away by accident, and you never have to look for it again.

A mod for the single-player campaign of Mount & Blade II: Bannerlord.

![The wheel on the campaign map, with the contents of a set](img/map.png)

## Features

- **1 to 6 sets per hero**, for you and your companions. Everyone starts with three.
- **Separate sets for each outfit**: battle, civilian and stealth.
- **A wheel for switching** on the campaign map and in battle, for one hero or for everyone at once.
- **Everything a hero wears**: weapons, armour, horse, harness and banner.
- **Fixed slots**: lock a slot and its item stays on with every set. For example, the same armour with a sword and shield or with a bow.
- **Names** for your sets, up to 20 characters.
- **Battle settings**: how long a change takes, what interrupts it and whether companions are included.
- In **English and Spanish**.

## Requirements

- Mount & Blade II: Bannerlord **v1.5.7**. Other versions have not been tested.
- [Mod Configuration Menu (MCM) v5](https://www.nexusmods.com/mountandblade2bannerlord/mods/612), and the mods it needs: Harmony, ButterLib and UIExtenderEx. Tested with MCM v5.13.1.

## Installation

1. Install MCM and the mods it needs.
2. Download the latest version from [Releases](https://github.com/avacco/bannerlord-loadout-sets/releases).
3. Extract it into the game's `Modules` folder. You should end up with `Modules/LoadoutSets/SubModule.xml`.
4. Enable **Loadout Sets** in the launcher, below MCM.

You can add it to a campaign you have already started.

## How to use it

### In the inventory

![The inventory, with the set buttons on the right and a padlock on each slot](img/inventory.png)

The numbered buttons are the sets of the hero and outfit on screen.

| To do this | Do this |
|---|---|
| Fill a set | Click its number and equip the gear you want in it. Whatever you equip belongs to the set being worn. |
| Switch sets | Click another number. |
| Add a set | Click **+**. |
| Rename or delete a set | Right-click its number. The gear of a deleted set goes back to your inventory. |
| See what a set holds | Hover over its number. |
| Fix a slot | Click the padlock in its corner. Click again to release it. |
| Empty the inactive sets | Click **Unload** and choose the heroes. |

Cancelling or resetting the inventory also undoes the changes made to the sets and the padlocks. Only the names are kept.

### On the campaign map

Press **X** to open the wheel. Click as many sets as you like and close it with Esc, or hold the key, point at a set and let go for a single quick change.

- **Mouse wheel**, or the arrows: change hero. **Everyone** switches you and all the companions who have gear in that set.
- **Q / E**: change outfit.
- **1 to 6**: choose a set.

Companions appear in the wheel once you have used their sets in the inventory.

### In battle

![The wheel in battle, switching everyone at once](img/inbattle.png)

Press **H** to open the wheel. Time slows down while you choose.

- Changing takes 2 seconds. Being hurt, attacking or blocking interrupts it. Companions do not attack while they change.
- Each set remembers its arrows, thrown weapons and shield damage, so switching back and forth does not restore them.
- Your horse and banner do not change during the battle. Those of the new set are used from the next one.
- You can only use sets of the outfit you are wearing, such as stealth sets in a hideout entered by stealth.
- It is not available when you are not wearing your own gear, as in tournaments.

![The wheel in battle, with the contents of a set](img/inbattle2.png)

## Settings

In **Mod Options**, from the main menu, or in the **Mods** tab of the game's options. None of them needs a restart.

| Setting | Default |
|---|---|
| Wheel on the campaign map (key) | X |
| Wheel in battle (key) | H |
| Allow changing sets in battle | On |
| Include companions (in battle) | On |
| Seconds to change | 2 (0 to 10) |
| Wounds interrupt the change | On |
| Battle speed while the wheel is open | 25% (10% to 100%) |

## Questions

**Does the gear of inactive sets count towards the party's weight?**
No. It is not in the inventory.

**What happens if a companion dies or leaves the clan?**
The gear of their inactive sets goes back to your inventory. If your own character dies, your heir takes over your sets.

**How do I uninstall it?**
Open the inventory, click **Unload**, select every hero and confirm. Then save the game and disable the mod. **Any gear still in inactive sets will be lost if you skip this step.**

**Does it conflict with other mods?**
It does not patch the game's code or replace any of its files, so conflicts are unlikely. Mods that redesign the inventory screen may leave the buttons or padlocks out of place.

**Can I use a gamepad?**
Not yet. The wheel needs a mouse and keyboard.

## Reporting a problem

Open an [issue](https://github.com/avacco/bannerlord-loadout-sets/issues) with the version of the game, your list of mods and what you were doing. If you saw a red message from Loadout Sets, attach the latest `rgl_log_*.txt` from `C:\ProgramData\Mount and Blade II Bannerlord\logs`.

## Building from source

You need the .NET SDK, the game and MCM.

```
git clone https://github.com/avacco/bannerlord-loadout-sets.git
cd bannerlord-loadout-sets
dotnet build -c Release -p:GameFolder="C:\Path\To\Mount & Blade II Bannerlord"
```

The finished module is in `bin/Release/net472/LoadoutSets`. Copy that folder into the game's `Modules` folder.

## Credits

- Inspired by the weapon swap of Diablo II.
- Settings menu by [MCM](https://github.com/Aragas/Bannerlord.MBOptionScreen).
- The interface uses the game's own artwork, by TaleWorlds Entertainment. This is an unofficial mod, not affiliated with TaleWorlds.

Some of the items in the screenshots come from other mods.

## License

[The Unlicense](LICENSE): public domain. Nobody claims authorship of the code, anyone may use it for anything, and it comes without any warranty or liability. It does not cover the game's artwork or the screenshots of it.
