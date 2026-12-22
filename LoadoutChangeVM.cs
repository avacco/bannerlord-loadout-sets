using TaleWorlds.Library;

namespace LoadoutSets;

/// <summary>The bar shown while the player changes gear in battle.</summary>
public sealed class LoadoutChangeVM : ViewModel
{
    private string _text;
    private int _progress;

    internal LoadoutChangeVM(string text)
    {
        _text = text;
    }

    [DataSourceProperty]
    public string Text
    {
        get => _text;
        set => SetField(ref _text, value, nameof(Text));
    }

    /// <summary>From 0 to 100.</summary>
    [DataSourceProperty]
    public int Progress
    {
        get => _progress;
        set => SetField(ref _progress, value, nameof(Progress));
    }
}
