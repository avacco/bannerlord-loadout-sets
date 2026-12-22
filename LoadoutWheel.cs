using SandBox.View.Map;
using TaleWorlds.CampaignSystem;
using TaleWorlds.InputSystem;
using TaleWorlds.ScreenSystem;

namespace LoadoutSets;

/// <summary>Opens the wheel on the campaign map and takes it away when it is done.</summary>
internal sealed class LoadoutWheel
{
    private LoadoutWheelView _view;

    public void Tick(float dt)
    {
        var screen = ScreenManager.TopScreen as MapScreen;
        if (_view != null)
        {
            if (screen != _view.MapScreen || _view.IsDone)
            {
                Close();
            }
            else
            {
                _view.Tick(dt);
            }
        }
        else if (screen != null && IsKeyPressed(screen) && CanOpen(screen))
        {
            screen.AddMapView<LoadoutWheelView>();
            _view = screen.GetMapView<LoadoutWheelView>();
        }
    }

    public void Close()
    {
        // Opening may have failed halfway, before the view was handed over.
        LoadoutWheelView view = _view ?? (ScreenManager.TopScreen as MapScreen)?.GetMapView<LoadoutWheelView>();
        _view = null;
        if (view != null && !view.IsFinalized)
        {
            view.MapScreen.RemoveMapView(view);
        }
    }

    /// <summary>Read through the map's own layer, so typing in a text box or a popup does not open the wheel.</summary>
    private static bool IsKeyPressed(MapScreen screen)
    {
        IInputContext input = screen.SceneLayer?.Input;
        return input != null && input.IsKeyPressed(LoadoutWheelKey.Current)
            && !input.IsShiftDown() && !input.IsControlDown() && !input.IsAltDown();
    }

    /// <summary>The same rule the game uses for opening the inventory from the map.</summary>
    private static bool CanOpen(MapScreen screen) =>
        screen.IsReady && !screen.IsOverlayContextMenuEnabled
        && screen.NavigationHandler?.GetPermission(MapNavigationItemType.Inventory).IsAuthorized == true;
}
