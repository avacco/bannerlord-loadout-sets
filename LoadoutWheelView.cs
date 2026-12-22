using System.Collections.Generic;
using System.Linq;
using SandBox.View.Map;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade.View;
using TaleWorlds.ScreenSystem;

namespace LoadoutSets;

/// <summary>The open wheel. It exists only while it is on screen, and pauses the campaign meanwhile.</summary>
public sealed class LoadoutWheelView : MapView
{
    // Below this the key was tapped rather than held, and the wheel stays open for clicking.
    private const float HoldSeconds = 0.25f;
    private const float ScrollPauseSeconds = 0.1f;

    private LoadoutWheelVM _viewModel;
    private CampaignTimeControlMode _previousTimeMode;
    private bool _isTimePaused;
    private bool _isKeyHeld = true;
    private float _heldSeconds;
    private float _scrollPause;

    /// <summary>
    /// Set when the wheel should go. Its owner removes it a frame later, so the map does not
    /// react to the same key press, e.g. by opening the escape menu.
    /// </summary>
    internal bool IsDone { get; private set; }

    protected override void CreateLayout()
    {
        base.CreateLayout();
        LoadoutRegistry registry = Campaign.Current.GetCampaignBehavior<LoadoutSetsCampaignBehavior>().Registry;
        List<Hero> companions = MobileParty.MainParty.MemberRoster.GetTroopRoster()
            .Where(member => member.Character.IsHero && LoadoutRegistry.CanChangeGear(member.Character.HeroObject))
            .Select(member => member.Character.HeroObject)
            .ToList();
        _viewModel = new LoadoutWheelVM(
            outfit => LoadoutTarget.CreateAll(registry, outfit, Hero.MainHero, companions), Apply, () => IsDone = true);

        var layer = new GauntletLayer("LoadoutWheel", 4500);
        layer.LoadMovie("LoadoutWheel", _viewModel);
        layer.Input.RegisterHotKeyCategory(HotKeyManager.GetCategory("GenericPanelGameKeyCategory"));
        layer.InputRestrictions.SetInputRestrictions();
        layer.IsFocusLayer = true;
        Layer = layer;
        MapScreen.AddLayer(layer);
        ScreenManager.TrySetFocus(layer);

        // If something else has already locked the time, it is not ours to change.
        if (!Campaign.Current.TimeControlModeLock)
        {
            _previousTimeMode = Campaign.Current.TimeControlMode;
            Campaign.Current.TimeControlMode = CampaignTimeControlMode.Stop;
            Campaign.Current.SetTimeControlModeLock(true);
            _isTimePaused = true;
        }
    }

    protected override void OnFinalize()
    {
        base.OnFinalize();
        IsDone = true;
        if (Layer != null)
        {
            MapScreen.RemoveLayer(Layer);
            Layer = null;
        }

        _viewModel?.OnFinalize();
        _viewModel = null;
        if (_isTimePaused && Campaign.Current != null)
        {
            Campaign.Current.SetTimeControlModeLock(false);
            Campaign.Current.TimeControlMode = _previousTimeMode;
        }

        _isTimePaused = false;
    }

    /// <summary>Keeps Esc from also opening the game's menu.</summary>
    protected override bool IsEscaped() => true;

    /// <summary>The campaign is already paused, so the game's menu has no reason to open on Alt+Tab.</summary>
    protected override bool IsOpeningEscapeMenuOnFocusChangeAllowed() => false;

    internal void Tick(float dt)
    {
        IInputContext input = Layer.Input;
        if (input.IsHotKeyReleased("Exit") || input.IsKeyReleased(InputKey.RightMouseButton))
        {
            _viewModel.ExecuteClose();
            return;
        }

        _scrollPause -= dt;
        float scroll = input.GetDeltaMouseScroll();
        if (scroll != 0f && _scrollPause <= 0f)
        {
            _viewModel.MoveTarget(scroll > 0f ? -1 : 1);
            _scrollPause = ScrollPauseSeconds;
        }

        for (int i = 0; i < LoadoutStorage.SetCount; i++)
        {
            if (IsPressed(input, InputKey.D1 + i))
            {
                _viewModel.Select(i);
            }
        }

        if (IsPressed(input, InputKey.Q))
        {
            _viewModel.MoveOutfit(-1);
        }
        else if (IsPressed(input, InputKey.E))
        {
            _viewModel.MoveOutfit(1);
        }

        TickOpeningKey(input, dt);
    }

    /// <summary>The player may have assigned one of these to the wheel itself, and then it only closes it.</summary>
    private static bool IsPressed(IInputContext input, InputKey key) =>
        key != LoadoutWheelKey.Current && input.IsKeyPressed(key);

    /// <summary>Tap to open and click, or hold, point at a set and let go.</summary>
    private void TickOpeningKey(IInputContext input, float dt)
    {
        InputKey key = LoadoutWheelKey.Current;
        if (!_isKeyHeld)
        {
            if (input.IsKeyPressed(key))
            {
                _viewModel.ExecuteClose();
            }

            return;
        }

        _heldSeconds += dt;
        if (!Input.IsKeyDown(key))
        {
            _isKeyHeld = false;
            // Leaving the window also counts as letting go, but is not a choice.
            if (_heldSeconds >= HoldSeconds && ScreenManager.IsWindowFocused)
            {
                _viewModel.SelectHovered();
            }
        }
    }

    private static void Apply(LoadoutTarget target, int index)
    {
        List<Hero> switched = target.SwitchTo(index);
        PartyBase.MainParty.MemberRoster.UpdateVersion();
        PartyBase.MainParty.SetVisualAsDirty();
        UISoundsHelper.PlayUISound(UISoundsHelper.DefaultSounds.TransferSound);

        string setName = target.GetSetName(switched, index);
        MBInformationManager.AddQuickInformation(switched.Count == 1
            ? LoadoutTexts.GetSwitchedMessage(switched[0], target.Outfit, setName)
            : new TextObject("{=LSetSwitchedMany}{OUTFIT}: {COUNT} heroes switched to set {SET}.")
                .SetTextVariable("OUTFIT", Outfits.GetName(target.Outfit))
                .SetTextVariable("COUNT", switched.Count)
                .SetTextVariable("SET", setName));
    }
}
