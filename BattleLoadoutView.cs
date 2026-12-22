using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View;
using TaleWorlds.MountAndBlade.View.MissionViews;
using TaleWorlds.MountAndBlade.ViewModelCollection;
using TaleWorlds.ScreenSystem;
using EquipmentType = TaleWorlds.Core.Equipment.EquipmentType;

namespace LoadoutSets;

/// <summary>
/// Changes the player's set in the middle of a battle: a wheel to choose it, with time slowed down,
/// and then a couple of seconds to put it on, which a wound interrupts.
/// </summary>
public sealed class BattleLoadoutView : MissionView
{
    // Below this the key was tapped rather than held, and the wheel stays open for clicking.
    private const float HoldSeconds = 0.25f;
    private const float ChangeSeconds = 2f;

    // How long to wait after that for the character to finish a jump, a reload or the like.
    private const float MaxWaitSeconds = 3f;

    // The same as the game's own weapon wheel.
    private const float SlowMotion = 0.25f;
    private const int SlowMotionId = 7432;

    private readonly Action<Exception> _reportError;
    private readonly BattleGear _gear = new BattleGear();

    private bool _isDisabled;
    private bool _isTimeSlowed;
    private GauntletLayer _wheelLayer;
    private LoadoutWheelVM _wheel;
    private bool _isWheelDone;
    private bool _isKeyHeld;
    private float _heldSeconds;

    private GauntletLayer _changeLayer;
    private LoadoutChangeVM _change;
    private Agent _changingAgent;
    private EquipmentType _changingOutfit;
    private int _changingTo;
    private float _changeSeconds;
    private bool _isHurt;

    internal BattleLoadoutView(Action<Exception> reportError)
    {
        _reportError = reportError;

        // Asked before the escape menu, so that Esc closes the wheel first.
        ViewOrderPriority = 10;
    }

    public override void OnMissionScreenTick(float dt)
    {
        base.OnMissionScreenTick(dt);
        Guard(() => TickWheel(dt));
    }

    public override void OnMissionTick(float dt)
    {
        base.OnMissionTick(dt);
        Guard(() => TickChange(dt));
    }

    public override void OnAgentHit(Agent affectedAgent, Agent affectorAgent, in MissionWeapon affectorWeapon, in Blow blow, in AttackCollisionData attackCollisionData)
    {
        base.OnAgentHit(affectedAgent, affectorAgent, in affectorWeapon, in blow, in attackCollisionData);
        if (affectedAgent == _changingAgent && blow.InflictedDamage > 0)
        {
            // Handled in the next tick: the game is still resolving the blow.
            _isHurt = true;
        }
    }

    public override bool OnEscape()
    {
        if (_wheel == null)
        {
            return base.OnEscape();
        }

        _isWheelDone = true;
        return true;
    }

    public override void OnFocusChangeOnGameWindow(bool focusGained)
    {
        base.OnFocusChangeOnGameWindow(focusGained);
        if (!focusGained)
        {
            // Straight away, because the game opens its menu next and pauses the battle.
            Guard(CloseWheel);
        }
    }

    public override void OnMissionScreenFinalize()
    {
        Guard(CloseEverything);
        base.OnMissionScreenFinalize();
    }

    /// <summary>An error here must not bring down the battle: only this feature is turned off.</summary>
    private void Guard(Action action)
    {
        if (_isDisabled)
        {
            return;
        }

        try
        {
            action();
        }
        catch (Exception exception)
        {
            _isDisabled = true;
            _reportError(exception);
            CloseEverything();
        }
    }

    private void CloseEverything()
    {
        CloseWheel();
        EndChange();
    }

    private void TickWheel(float dt)
    {
        if (_wheel == null)
        {
            if (Input.IsKeyPressed(LoadoutWheelKey.CurrentInBattle)
                && !Input.IsShiftDown() && !Input.IsControlDown() && !Input.IsAltDown())
            {
                TryOpenWheel();
            }

            return;
        }

        if (_isWheelDone || !CanUse() || _wheelLayer.Input.IsKeyReleased(InputKey.RightMouseButton))
        {
            CloseWheel();
            return;
        }

        TickOpeningKey(dt);
    }

    /// <summary>Tap to open and click, or hold, point at a set and let go.</summary>
    private void TickOpeningKey(float dt)
    {
        InputKey key = LoadoutWheelKey.CurrentInBattle;
        if (!_isKeyHeld)
        {
            if (Input.IsKeyPressed(key))
            {
                CloseWheel();
            }

            return;
        }

        _heldSeconds += dt;
        if (!TaleWorlds.InputSystem.Input.IsKeyDown(key))
        {
            _isKeyHeld = false;
            if (_heldSeconds >= HoldSeconds && ScreenManager.IsWindowFocused)
            {
                _wheel.SelectHovered();
            }
        }
    }

    /// <summary>Whether the player is fighting as themselves and with their hands free.</summary>
    private bool CanUse()
    {
        Agent agent = Mission.MainAgent;
        return agent != null && agent.IsActive() && agent.IsPlayerControlled && !agent.IsUsingGameObject && !agent.IsInWater()
            && agent.Character == CharacterObject.PlayerCharacter
            && (Mission.Mode == MissionMode.Battle || Mission.Mode == MissionMode.Stealth)
            && !Mission.MissionEnded && !Mission.IsOrderMenuOpen && !MBCommon.IsPaused && !IsViewSuspended
            && !MissionScreen.IsPhotoModeEnabled && !((IMissionScreen)MissionScreen).GetDisplayDialog();
    }

    private void TryOpenWheel()
    {
        if (_change != null || MissionScreen.IsRadialMenuActive || !CanUse())
        {
            // Nothing is shown, since the key may be pressed by accident, but the log tells why it did not open.
            Agent main = Mission.MainAgent;
            Debug.Print($"[LoadoutSets] The battle wheel cannot open now. Changing: {_change != null}, other wheel: {MissionScreen.IsRadialMenuActive}, "
                + $"mode: {Mission.Mode}, ended: {Mission.MissionEnded}, orders: {Mission.IsOrderMenuOpen}, paused: {MBCommon.IsPaused}, "
                + $"suspended: {IsViewSuspended}, photo: {MissionScreen.IsPhotoModeEnabled}, dialog: {((IMissionScreen)MissionScreen).GetDisplayDialog()}, "
                + $"character: {main?.Name}, controlled: {main?.IsPlayerControlled}, busy: {main?.IsUsingGameObject}, in water: {main?.IsInWater()}");
            return;
        }

        Agent agent = Mission.MainAgent;
        EquipmentType? outfit = BattleGear.GetWornOutfit(Hero.MainHero, agent.SpawnEquipment, Mission.DoesMissionRequireCivilianEquipment);
        if (outfit == null)
        {
            MBInformationManager.AddQuickInformation(new TextObject("{=LSetBattleNotOwn}You are not wearing your own gear, so you cannot change sets here."));
            return;
        }

        if (!agent.Equipment[EquipmentIndex.ExtraWeaponSlot].IsEmpty)
        {
            MBInformationManager.AddQuickInformation(new TextObject("{=LSetBattleCarrying}Drop what you are carrying before changing sets."));
            return;
        }

        LoadoutRegistry registry = GetRegistry();
        _wheel = new LoadoutWheelVM(
            worn => LoadoutTarget.CreateAll(registry, worn, Hero.MainHero, Enumerable.Empty<Hero>()),
            StartChange, () => _isWheelDone = true, outfit);
        _isWheelDone = false;
        _isKeyHeld = true;
        _heldSeconds = 0f;

        // Only takes the mouse: the player can keep moving while choosing.
        _wheelLayer = new GauntletLayer("LoadoutWheel", 60);
        _wheelLayer.LoadMovie("LoadoutWheel", _wheel);
        _wheelLayer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
        MissionScreen.AddLayer(_wheelLayer);
        MissionScreen.RegisterRadialMenuObject(this);
        Mission.AddTimeSpeedRequest(new Mission.TimeSpeedRequest(SlowMotion, SlowMotionId));
        _isTimeSlowed = true;
    }

    private void CloseWheel()
    {
        if (_isTimeSlowed)
        {
            _isTimeSlowed = false;
            Mission.RemoveTimeSpeedRequest(SlowMotionId);
        }

        if (_wheelLayer != null)
        {
            MissionScreen.UnregisterRadialMenuObject(this);
            _wheelLayer.InputRestrictions.ResetInputRestrictions();
            MissionScreen.RemoveLayer(_wheelLayer);
            _wheelLayer = null;
        }

        _wheel?.OnFinalize();
        _wheel = null;
    }

    private void StartChange(LoadoutTarget target, int index)
    {
        _changingAgent = Mission.MainAgent;
        _changingOutfit = target.Outfit;
        _changingTo = index;
        _changeSeconds = 0f;
        _isHurt = false;

        TextObject text = new TextObject("{=LSetChanging}Changing to set {SET}")
            .SetTextVariable("SET", target.GetSetName(target.Heroes.ToList(), index));
        _change = new LoadoutChangeVM(text.ToString());
        _changeLayer = new GauntletLayer("LoadoutChange", 20);
        _changeLayer.LoadMovie("LoadoutChange", _change);
        MissionScreen.AddLayer(_changeLayer);
    }

    private void TickChange(float dt)
    {
        if (_change == null)
        {
            return;
        }

        Agent agent = _changingAgent;
        if (agent != Mission.MainAgent || !agent.IsActive() || Mission.MissionEnded)
        {
            EndChange();
            return;
        }

        const Agent.MovementControlFlag fighting = Agent.MovementControlFlag.AttackMask
            | Agent.MovementControlFlag.DefendMask | Agent.MovementControlFlag.DefendBlock;
        if (_isHurt || (agent.MovementFlags & fighting) != 0 || agent.IsUsingGameObject || agent.IsInWater()
            || !agent.Equipment[EquipmentIndex.ExtraWeaponSlot].IsEmpty)
        {
            Interrupt();
            return;
        }

        _changeSeconds += dt;
        _change.Progress = Math.Min(100, (int)(_changeSeconds / ChangeSeconds * 100f));
        if (_changeSeconds < ChangeSeconds)
        {
            return;
        }

        if (!IsBusy(agent))
        {
            FinishChange();
        }
        else if (_changeSeconds > ChangeSeconds + MaxWaitSeconds)
        {
            Interrupt();
        }
    }

    /// <summary>Whether the character is in the middle of a movement that involves the weapons or the whole body.</summary>
    private static bool IsBusy(Agent agent)
    {
        for (int channel = 0; channel <= 1; channel++)
        {
            Agent.ActionCodeType action = agent.GetCurrentActionType(channel);
            if ((action >= Agent.ActionCodeType.DefendFist && action <= Agent.ActionCodeType.SwitchAlternative)
                || (action >= Agent.ActionCodeType.Mount && action <= Agent.ActionCodeType.Dash)
                || (action >= Agent.ActionCodeType.LadderRaise && action <= Agent.ActionCodeType.MountStrike))
            {
                return true;
            }
        }

        return false;
    }

    private void FinishChange()
    {
        Agent agent = _changingAgent;
        EquipmentType outfit = _changingOutfit;
        int index = _changingTo;
        EndChange();

        Hero hero = Hero.MainHero;
        LoadoutStorage storage = GetRegistry().Get(hero, outfit);
        _gear.SwitchTo(agent, storage, Outfits.GetGear(hero, outfit), index);
        PartyBase.MainParty.MemberRoster.UpdateVersion();
        PartyBase.MainParty.SetVisualAsDirty();
        UISoundsHelper.PlayUISound(UISoundsHelper.DefaultSounds.TransferSound);
        MBInformationManager.AddQuickInformation(LoadoutTexts.GetSwitchedMessage(hero, outfit, LoadoutTexts.GetSetName(storage, index)));
    }

    private void Interrupt()
    {
        EndChange();
        MBInformationManager.AddQuickInformation(new TextObject("{=LSetInterrupted}Set change interrupted."));
    }

    private void EndChange()
    {
        _changingAgent = null;
        if (_changeLayer != null)
        {
            MissionScreen.RemoveLayer(_changeLayer);
            _changeLayer = null;
        }

        _change?.OnFinalize();
        _change = null;
    }

    private static LoadoutRegistry GetRegistry() => Campaign.Current.GetCampaignBehavior<LoadoutSetsCampaignBehavior>().Registry;
}
