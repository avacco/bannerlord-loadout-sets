using System;
using System.Linq;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;
using TaleWorlds.InputSystem;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace LoadoutSets;

/// <summary>The page of the mod in the Mod Configuration Menu, which finds this class by itself and saves the values.</summary>
public sealed class LoadoutSettings : AttributeGlobalSettings<LoadoutSettings>
{
    private const string KeysGroup = "{=LSetMcmKeys}Keys";
    private const string BattleGroup = "{=LSetMcmBattle}Battle";
    private const InputKey DefaultMapKey = InputKey.X;
    private const InputKey DefaultBattleKey = InputKey.H;
    private const float DefaultChangeSeconds = 2f;
    private const float MaxChangeSeconds = 10f;

    // The same as the game's own weapon wheel.
    private const int DefaultWheelSpeed = 25;
    private const int MinWheelSpeed = 10;

    public override string Id => "LoadoutSets";

    public override string DisplayName => "Loadout Sets";

    public override string FolderName => "LoadoutSets";

    public override string FormatType => "json2";

    [SettingPropertyDropdown("{=LSetMcmMapKey}Wheel on the campaign map", Order = 0, RequireRestart = false,
        HintText = "{=LSetMcmMapKeyHint}Opens the wheel for switching gear sets on the campaign map. Tap the key and click a set, or hold it, point at a set and let go.")]
    [SettingPropertyGroup(KeysGroup, GroupOrder = 0)]
    public Dropdown<KeyChoice> MapWheelKey { get; set; } = KeyChoice.CreateDropdown(DefaultMapKey);

    [SettingPropertyDropdown("{=LSetMcmBattleKey}Wheel in battle", Order = 1, RequireRestart = false,
        HintText = "{=LSetMcmBattleKeyHint}Opens the wheel for switching your gear sets and those of your companions in the middle of a battle. It is used in the same way.")]
    [SettingPropertyGroup(KeysGroup, GroupOrder = 0)]
    public Dropdown<KeyChoice> BattleWheelKey { get; set; } = KeyChoice.CreateDropdown(DefaultBattleKey);

    [SettingPropertyBool("{=LSetMcmAllowBattle}Allow changing sets in battle", Order = 0, RequireRestart = false,
        HintText = "{=LSetMcmAllowBattleHint}If disabled, you and your companions fight the whole battle with the sets you brought, and the battle key does nothing.")]
    [SettingPropertyGroup(BattleGroup, GroupOrder = 1)]
    public bool AllowInBattle { get; set; } = true;

    [SettingPropertyBool("{=LSetMcmCompanions}Include companions", Order = 1, RequireRestart = false,
        HintText = "{=LSetMcmCompanionsHint}If disabled, the wheel changes only your own sets in battle. On the campaign map it still includes your companions.")]
    [SettingPropertyGroup(BattleGroup, GroupOrder = 1)]
    public bool IncludeCompanionsInBattle { get; set; } = true;

    [SettingPropertyFloatingInteger("{=LSetMcmSeconds}Seconds to change", 0f, MaxChangeSeconds, "0.0", Order = 2, RequireRestart = false,
        HintText = "{=LSetMcmSecondsHint}How long it takes to change sets in battle. With 0, the change is made as soon as the character is free to do it, for example after landing from a jump.")]
    [SettingPropertyGroup(BattleGroup, GroupOrder = 1)]
    public float SecondsToChange { get; set; } = DefaultChangeSeconds;

    [SettingPropertyBool("{=LSetMcmWounds}Wounds interrupt the change", Order = 3, RequireRestart = false,
        HintText = "{=LSetMcmWoundsHint}If disabled, being hurt does not stop the change. Attacking or blocking still does.")]
    [SettingPropertyGroup(BattleGroup, GroupOrder = 1)]
    public bool InterruptOnWound { get; set; } = true;

    [SettingPropertyInteger("{=LSetMcmSpeed}Battle speed while the wheel is open", MinWheelSpeed, 100, "0'%'", Order = 4, RequireRestart = false,
        HintText = "{=LSetMcmSpeedHint}Time slows down to this speed while you choose. With 100%, the battle goes on as usual.")]
    [SettingPropertyGroup(BattleGroup, GroupOrder = 1)]
    public int WheelSpeed { get; set; } = DefaultWheelSpeed;

    internal static InputKey MapKey => GetKey(Instance?.MapWheelKey, DefaultMapKey);

    internal static InputKey BattleKey => GetKey(Instance?.BattleWheelKey, DefaultBattleKey);

    internal static bool IsBattleAllowed => Instance?.AllowInBattle ?? true;

    internal static bool AreCompanionsIncluded => Instance?.IncludeCompanionsInBattle ?? true;

    /// <summary>In tenths, as it is displayed: the slider stops anywhere in between.</summary>
    internal static float ChangeSeconds =>
        (float)Math.Round(Math.Max(0f, Math.Min(MaxChangeSeconds, Instance?.SecondsToChange ?? DefaultChangeSeconds)), 1);

    internal static bool DoWoundsInterrupt => Instance?.InterruptOnWound ?? true;

    /// <summary>From 0.1 to 1, which is the normal speed.</summary>
    internal static float BattleSpeed => Math.Max(MinWheelSpeed, Math.Min(100, Instance?.WheelSpeed ?? DefaultWheelSpeed)) / 100f;

    private static InputKey GetKey(Dropdown<KeyChoice> choices, InputKey defaultKey) =>
        choices != null && choices.SelectedIndex >= 0 && choices.SelectedIndex < choices.Count ? choices[choices.SelectedIndex].Key : defaultKey;
}

/// <summary>A key as listed in the settings.</summary>
public sealed class KeyChoice
{
    // The settings file only keeps the position in this list: add new keys at the end.
    // Shift, Ctrl, Alt, Esc and the mouse are left out because the wheel or the game already give them a meaning.
    private static readonly InputKey[] Keys =
    {
        InputKey.A, InputKey.B, InputKey.C, InputKey.D, InputKey.E, InputKey.F, InputKey.G, InputKey.H, InputKey.I,
        InputKey.J, InputKey.K, InputKey.L, InputKey.M, InputKey.N, InputKey.O, InputKey.P, InputKey.Q, InputKey.R,
        InputKey.S, InputKey.T, InputKey.U, InputKey.V, InputKey.W, InputKey.X, InputKey.Y, InputKey.Z,
        InputKey.D1, InputKey.D2, InputKey.D3, InputKey.D4, InputKey.D5, InputKey.D6, InputKey.D7, InputKey.D8, InputKey.D9, InputKey.D0,
        InputKey.F1, InputKey.F2, InputKey.F3, InputKey.F4, InputKey.F5, InputKey.F6,
        InputKey.F7, InputKey.F8, InputKey.F9, InputKey.F10, InputKey.F11, InputKey.F12,
        InputKey.Numpad0, InputKey.Numpad1, InputKey.Numpad2, InputKey.Numpad3, InputKey.Numpad4,
        InputKey.Numpad5, InputKey.Numpad6, InputKey.Numpad7, InputKey.Numpad8, InputKey.Numpad9,
        InputKey.NumpadSlash, InputKey.NumpadMultiply, InputKey.NumpadMinus, InputKey.NumpadPlus, InputKey.NumpadPeriod,
        InputKey.Tab, InputKey.CapsLock, InputKey.Space, InputKey.BackSpace,
        InputKey.Insert, InputKey.Delete, InputKey.Home, InputKey.End, InputKey.PageUp, InputKey.PageDown,
        InputKey.Tilde, InputKey.Minus, InputKey.Equals, InputKey.OpenBraces, InputKey.CloseBraces, InputKey.SemiColon,
        InputKey.Apostrophe, InputKey.Comma, InputKey.Period, InputKey.Slash, InputKey.BackSlash, InputKey.Extended,
    };

    private KeyChoice(InputKey key)
    {
        Key = key;
    }

    internal InputKey Key { get; }

    internal static Dropdown<KeyChoice> CreateDropdown(InputKey selected) =>
        new Dropdown<KeyChoice>(Keys.Select(key => new KeyChoice(key)), Array.IndexOf(Keys, selected));

    /// <summary>The name the game gives to the key in its own options.</summary>
    public override string ToString()
    {
        TextObject name = null;
        return Module.CurrentModule?.GlobalTextManager?.TryGetText("str_game_key_text", Key.ToString().ToLowerInvariant(), out name) == true
            ? name.ToString()
            : Key.ToString();
    }
}
