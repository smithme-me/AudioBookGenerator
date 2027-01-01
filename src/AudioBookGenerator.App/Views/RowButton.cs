using Avalonia.Controls;
using Avalonia.Input;

namespace AudioBookGenerator.App.Views;

/// <summary>A button that knows which keys were down at its click, which the click itself does not say.</summary>
internal sealed class RowButton : Button
{
    private KeyModifiers _keys;

    /// <summary>Ctrl, or Command on a Mac.</summary>
    public bool IsAdded => (_keys & (KeyModifiers.Control | KeyModifiers.Meta)) != KeyModifiers.None;

    public bool IsRange => _keys.HasFlag(KeyModifiers.Shift);

    protected override Type StyleKeyOverride => typeof(Button);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        _keys = e.KeyModifiers;
        base.OnPointerPressed(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        _keys = e.KeyModifiers;
        base.OnKeyDown(e);
    }
}
