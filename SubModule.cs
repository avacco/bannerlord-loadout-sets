using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.Screens;

namespace LoadoutSets;

public sealed class SubModule : MBSubModuleBase
{
    private readonly InventoryOverlay _overlay = new InventoryOverlay();
    private readonly LoadoutWheel _wheel = new LoadoutWheel();
    private bool _isOverlayDisabled;
    private bool _isWheelDisabled;

    protected override void OnBeforeInitialModuleScreenSetAsRoot()
    {
        base.OnBeforeInitialModuleScreenSetAsRoot();
        LoadoutWheelKey.Register();
    }

    protected override void OnGameStart(Game game, IGameStarter gameStarter)
    {
        base.OnGameStart(game, gameStarter);
        if (gameStarter is CampaignGameStarter campaignStarter)
        {
            campaignStarter.AddBehavior(new LoadoutSetsCampaignBehavior());
        }
    }

    public override void OnMissionBehaviorInitialize(Mission mission)
    {
        base.OnMissionBehaviorInitialize(mission);
        LoadoutRegistry registry = Campaign.Current?.GetCampaignBehavior<LoadoutSetsCampaignBehavior>()?.Registry;
        if (registry != null && MissionState.Current?.Handler is MissionScreen screen)
        {
            var view = new BattleLoadoutView(registry, exception => Report(exception,
                new TextObject("{=LSetBattleError}Loadout Sets: changing sets in this battle was disabled because of an error. Your gear is safe.")));
            mission.AddMissionBehavior(view);

            // The screen has already collected the views of the mission, just before asking the mods for theirs.
            screen.RegisterView(view);
        }
    }

    protected override void OnApplicationTick(float dt)
    {
        base.OnApplicationTick(dt);
        if (Campaign.Current == null)
        {
            return;
        }

        if (!_isOverlayDisabled)
        {
            TickOverlay();
        }

        if (!_isWheelDisabled)
        {
            TickWheel(dt);
        }
    }

    private void TickOverlay()
    {
        try
        {
            if (!InventorySession.IsSupported)
            {
                throw new MissingMemberException("The inventory screen of this game version is not supported.");
            }

            _overlay.Tick();
        }
        catch (Exception exception)
        {
            // The stored gear is kept in the save; only the buttons are turned off.
            _isOverlayDisabled = true;
            Report(exception, new TextObject("{=LSetError}Loadout Sets: the buttons were disabled because of an error. Your stored gear is still in the save."));
        }
    }

    private void TickWheel(float dt)
    {
        try
        {
            _wheel.Tick(dt);
        }
        catch (Exception exception)
        {
            _isWheelDisabled = true;
            Report(exception, new TextObject("{=LSetWheelError}Loadout Sets: the wheel was disabled because of an error. Your gear is safe and the inventory buttons still work."));

            // It holds the input and the campaign clock, so it must not stay behind.
            _wheel.Close();
        }
    }

    private static void Report(Exception exception, TextObject message)
    {
        Debug.Print("[LoadoutSets] " + exception);
        InformationManager.DisplayMessage(new InformationMessage(message.ToString(), Colors.Red));
    }
}
