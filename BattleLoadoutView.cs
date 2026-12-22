using System;
using System.Collections.Generic;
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
/// The wheel for changing the sets of the player and their companions in the middle of a battle.
/// Time slows down while it is open.
/// </summary>
public sealed class BattleLoadoutView : MissionView
{
    // Below this the key was tapped rather than held, and the wheel stays open for clicking.
    private const float HoldSeconds = 0.25f;
    private const float ScrollPauseSeconds = 0.1f;

    private const int SlowMotionId = 7432;

    private readonly LoadoutRegistry _registry;
    private readonly Action<Exception> _reportError;
    private readonly BattleOrders _orders;

    private bool _isDisabled;
    private bool _isTimeSlowed;
    private GauntletLayer _wheelLayer;
    private LoadoutWheelVM _wheel;
    private bool _isWheelDone;
    private bool _isKeyHeld;
    private float _heldSeconds;
    private float _scrollPause;

    private GauntletLayer _barsLayer;
    private LoadoutChangesVM _bars;

    internal BattleLoadoutView(LoadoutRegistry registry, Action<Exception> reportError)
    {
        _registry = registry;
        _orders = new BattleOrders(registry);
        _orders.Dressed += () => _wheel?.Refresh();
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
        Guard(() => TickOrders(dt));
    }

    public override void OnAgentHit(Agent affectedAgent, Agent affectorAgent, in MissionWeapon affectorWeapon, in Blow blow, in AttackCollisionData attackCollisionData)
    {
        base.OnAgentHit(affectedAgent, affectorAgent, in affectorWeapon, in blow, in attackCollisionData);
        if (blow.InflictedDamage > 0)
        {
            _orders.OnHurt(affectedAgent);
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
        // The characters are leaving with the mission, so their orders need no undoing.
        Guard(() =>
        {
            CloseWheel();
            CloseBars();
        });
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
        _orders.CancelAll();
        CloseBars();
    }

    private void TickWheel(float dt)
    {
        if (_wheel == null)
        {
            if (LoadoutSettings.IsBattleAllowed && Input.IsKeyPressed(LoadoutSettings.BattleKey)
                && !Input.IsShiftDown() && !Input.IsControlDown() && !Input.IsAltDown())
            {
                TryOpenWheel();
            }

            return;
        }

        if (_isWheelDone || !CanUse())
        {
            CloseWheel();
            return;
        }

        _scrollPause -= dt;
        float scroll = _wheelLayer.Input.GetDeltaMouseScroll();
        if (scroll != 0f && _scrollPause <= 0f)
        {
            _wheel.MoveTarget(scroll > 0f ? -1 : 1);
            _scrollPause = ScrollPauseSeconds;
        }

        TickOpeningKey(dt);
    }

    /// <summary>Tap to open and click, or hold, point at a set and let go.</summary>
    private void TickOpeningKey(float dt)
    {
        InputKey key = LoadoutSettings.BattleKey;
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
        if (MissionScreen.IsRadialMenuActive || !CanUse())
        {
            // Nothing is shown, since the key may be pressed by accident, but the log tells why it did not open.
            Agent main = Mission.MainAgent;
            Debug.Print($"[LoadoutSets] The battle wheel cannot open now. Other wheel: {MissionScreen.IsRadialMenuActive}, "
                + $"mode: {Mission.Mode}, ended: {Mission.MissionEnded}, orders: {Mission.IsOrderMenuOpen}, paused: {MBCommon.IsPaused}, "
                + $"suspended: {IsViewSuspended}, photo: {MissionScreen.IsPhotoModeEnabled}, dialog: {((IMissionScreen)MissionScreen).GetDisplayDialog()}, "
                + $"character: {main?.Name}, controlled: {main?.IsPlayerControlled}, busy: {main?.IsUsingGameObject}, in water: {main?.IsInWater()}");
            return;
        }

        Agent agent = Mission.MainAgent;
        EquipmentType? outfit = BattleGear.GetWornOutfit(Hero.MainHero, agent);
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

        List<(Hero Hero, Agent Agent, EquipmentType Outfit)> companions = GetCompanions();
        Dictionary<Hero, Agent> agents = companions.ToDictionary(companion => companion.Hero, companion => companion.Agent);
        agents.Add(Hero.MainHero, agent);
        _wheel = new LoadoutWheelVM(
            worn => LoadoutTarget.CreateAll(_registry, worn, Hero.MainHero, companions.Select(companion => (companion.Hero, companion.Outfit))),
            (target, index) => _orders.Start(target, index, agents), () => _isWheelDone = true, outfit);
        _isWheelDone = false;
        _isKeyHeld = true;
        _heldSeconds = 0f;

        // Only takes the mouse: the player can keep moving while choosing.
        _wheelLayer = new GauntletLayer("LoadoutWheel", 60);
        _wheelLayer.LoadMovie("LoadoutWheel", _wheel);
        _wheelLayer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
        MissionScreen.AddLayer(_wheelLayer);
        MissionScreen.RegisterRadialMenuObject(this);
        float speed = LoadoutSettings.BattleSpeed;
        if (speed < 1f)
        {
            Mission.AddTimeSpeedRequest(new Mission.TimeSpeedRequest(speed, SlowMotionId));
            _isTimeSlowed = true;
        }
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

    /// <summary>The player's companions in this battle who are wearing their own gear.</summary>
    private List<(Hero Hero, Agent Agent, EquipmentType Outfit)> GetCompanions()
    {
        var companions = new List<(Hero, Agent, EquipmentType)>();
        if (!LoadoutSettings.AreCompanionsIncluded)
        {
            return companions;
        }

        foreach (Agent agent in Mission.Agents)
        {
            Hero hero = (agent.Character as CharacterObject)?.HeroObject;
            if (hero != null && hero != Hero.MainHero && companions.All(companion => companion.Item1 != hero)
                && hero.PartyBelongedTo == MobileParty.MainParty && LoadoutRegistry.CanChangeGear(hero)
                && agent.IsActive() && agent.IsAIControlled && agent.Team == Mission.MainAgent.Team
                && BattleGear.GetWornOutfit(hero, agent) is EquipmentType outfit)
            {
                companions.Add((hero, agent, outfit));
            }
        }

        return companions;
    }

    private void TickOrders(float dt)
    {
        if (Mission.MissionEnded)
        {
            _orders.CancelAll();
        }

        _orders.Tick(dt);
        if (_orders.Bars.Count > 0 && _barsLayer == null)
        {
            _bars = new LoadoutChangesVM(_orders.Bars) { IsBesideWheel = _wheel != null };
            _barsLayer = new GauntletLayer("LoadoutChange", 20);
            _barsLayer.LoadMovie("LoadoutChange", _bars);
            MissionScreen.AddLayer(_barsLayer);
        }
        else if (_orders.Bars.Count == 0)
        {
            CloseBars();
        }

        if (_bars != null)
        {
            _bars.IsBesideWheel = _wheel != null;
        }
    }

    private void CloseBars()
    {
        if (_barsLayer != null)
        {
            MissionScreen.RemoveLayer(_barsLayer);
            _barsLayer = null;
        }

        _bars?.OnFinalize();
        _bars = null;
    }
}
