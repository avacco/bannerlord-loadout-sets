using TaleWorlds.Library;

namespace LoadoutSets;

/// <summary>The bars shown while characters change gear in battle.</summary>
public sealed class LoadoutChangesVM : ViewModel
{
    private MBBindingList<LoadoutChangeVM> _changes;
    private bool _isBesideWheel;

    internal LoadoutChangesVM(MBBindingList<LoadoutChangeVM> changes)
    {
        _changes = changes;
    }

    [DataSourceProperty]
    public MBBindingList<LoadoutChangeVM> Changes
    {
        get => _changes;
        set => SetField(ref _changes, value, nameof(Changes));
    }

    /// <summary>The usual place of the bars is under the wheel, so they move to its left while it is open.</summary>
    internal bool IsBesideWheel
    {
        get => _isBesideWheel;
        set
        {
            if (value != _isBesideWheel)
            {
                _isBesideWheel = value;
                OnPropertyChangedWithValue(OffsetX, nameof(OffsetX));
                OnPropertyChangedWithValue(OffsetY, nameof(OffsetY));
            }
        }
    }

    [DataSourceProperty]
    public float OffsetX => _isBesideWheel ? -600f : 0f;

    [DataSourceProperty]
    public float OffsetY => _isBesideWheel ? -270f : 0f;
}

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
