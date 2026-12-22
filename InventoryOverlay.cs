using System.Linq;
using SandBox.GauntletUI;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Inventory;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.ScreenSystem;

namespace LoadoutSets;

/// <summary>Adds the set buttons to the inventory screen without replacing any of its files.</summary>
internal sealed class InventoryOverlay
{
    private const string MovieName = "LoadoutSets";

    private GauntletInventoryScreen _screen;
    private GauntletLayer _layer;
    private GauntletMovieIdentifier _movie;
    private LoadoutSetsVM _viewModel;
    private InventorySession _session;

    public void Tick()
    {
        var screen = ScreenManager.TopScreen as GauntletInventoryScreen;
        if (screen != _screen)
        {
            Detach();
        }

        if (screen == null)
        {
            return;
        }

        if (_viewModel == null)
        {
            TryAttach(screen);
        }

        _viewModel?.Tick();
    }

    public void Detach()
    {
        if (_layer != null && _movie != null && !_movie.Movie.IsReleased)
        {
            _layer.ReleaseMovie(_movie);
        }

        _viewModel?.OnFinalize();
        _viewModel = null;
        _movie = null;
        _layer = null;
        _screen = null;
    }

    private void TryAttach(GauntletInventoryScreen screen)
    {
        LoadoutRegistry registry = Campaign.Current?.GetCampaignBehavior<LoadoutSetsCampaignBehavior>()?.Registry;
        InventoryLogic logic = (GameStateManager.Current?.ActiveState as InventoryState)?.InventoryLogic;
        GauntletLayer layer = screen.Layers.OfType<GauntletLayer>()
            .FirstOrDefault(candidate => candidate.GetMovieIdentifier("Inventory") != null);
        if (registry == null || logic == null || layer == null)
        {
            return;
        }

        GauntletMovieIdentifier inventoryMovie = layer.GetMovieIdentifier("Inventory");
        if (!(inventoryMovie.DataSource is SPInventoryVM inventory))
        {
            return;
        }

        // Reattaching to the same visit must keep the original snapshot, or cancelling
        // would roll the sets back to a state the game itself does not go back to.
        if (_session == null || !_session.IsFor(logic))
        {
            _session = new InventorySession(logic, registry);
        }

        _screen = screen;
        _layer = layer;
        _viewModel = new LoadoutSetsVM(_session, inventory);
        _movie = layer.LoadMovie(MovieName, _viewModel);
        PlaceBelowTooltips(inventoryMovie.Movie.RootWidget, _movie.Movie.RootWidget);
    }

    /// <summary>A second movie draws on top of the whole screen, including item tooltips.</summary>
    private static void PlaceBelowTooltips(Widget inventoryRoot, Widget ownRoot)
    {
        Widget tooltip = inventoryRoot?.FindChild("InventoryTooltip");
        Widget container = ownRoot?.ParentWidget;
        if (tooltip != null && container != null)
        {
            inventoryRoot.AddChildAtIndex(container, tooltip.GetSiblingIndex());
        }
    }
}
