using System.Linq;
using TaleWorlds.InputSystem;
using TaleWorlds.MountAndBlade;

namespace LoadoutSets;

/// <summary>
/// The keys of the mod, one for the campaign map and one for battles. Registering them with the game
/// makes them appear in Options > Keybindings, where they are changed and saved like any other.
/// </summary>
internal sealed class LoadoutWheelKey : GameKeyContext
{
    // Repeated with the ids in ModuleData/global_strings.xml, which names the keys in the options.
    private const string CategoryId = "LoadoutSetsHotKeyCategory";

    // The options screen assumes ids are unique across all categories, other mods included.
    private const int OpenWheelId = 7431;
    private const int OpenWheelInBattleId = 7432;

    private LoadoutWheelKey() : base(CategoryId, OpenWheelInBattleId + 1)
    {
        RegisterGameKey(new GameKey(OpenWheelId, "LoadoutSetsOpenWheel", CategoryId, InputKey.X,
            GameKeyMainCategories.CampaignMapCategory));
        RegisterGameKey(new GameKey(OpenWheelInBattleId, "LoadoutSetsOpenWheelInBattle", CategoryId, InputKey.H,
            GameKeyMainCategories.ActionCategory));
    }

    /// <summary>The key the player has currently assigned for the campaign map.</summary>
    public static InputKey Current => GetKey(OpenWheelId);

    /// <summary>The one for battles, where the other already has a use in the game.</summary>
    public static InputKey CurrentInBattle => GetKey(OpenWheelInBattleId);

    public static void Register()
    {
        if (Find() == null)
        {
            HotKeyManager.RegisterContext(new LoadoutWheelKey());
        }
    }

    private static InputKey GetKey(int id) => Find()?.GetGameKey(id)?.KeyboardKey?.InputKey ?? InputKey.Invalid;

    private static GameKeyContext Find() =>
        HotKeyManager.GetAllCategories().FirstOrDefault(category => category.GameKeyCategoryId == CategoryId);
}
