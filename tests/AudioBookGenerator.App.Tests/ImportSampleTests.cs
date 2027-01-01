using AudioBookGenerator.App.Views;
using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.ViewModels.Characters;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;

namespace AudioBookGenerator.App.Tests;

/// <summary>The import dialog, with a mouse and a keyboard, on a recording of 100 seconds.</summary>
public sealed class ImportSampleTests : IDisposable
{
    private readonly SampleImportViewModel _import;
    private readonly ImportSampleWindow _window;
    private readonly WaveStrip _wave;
    private int _plays;

    public ImportSampleTests()
    {
        short[] samples = [.. Enumerable.Range(0, 100_000).Select(i => (short)(3000 * (1 + (i / 1000 % 5))))];
        var recording = Recording.Read(new Wave(1000, samples).ToFile());
        _import = new SampleImportViewModel("My voice.mp3", recording, _ => _plays++, () => { });
        _window = new ImportSampleWindow { DataContext = _import };
        _window.Show();
        TestWindow.Settle();
        _wave = Assert.IsType<WaveStrip>(_window.FindControl<WaveStrip>("Wave"));
    }

    public void Dispose() => _window.Close();

    private T Find<T>(string name) where T : Control => Assert.IsType<T>(_window.FindControl<T>(name));

    private Point At(double seconds) => _wave.TranslatePoint(new Point(_wave.PlaceOf(seconds), 30), _window)!.Value;

    private void Drag(double from, double to)
    {
        _window.MouseDown(At(from), MouseButton.Left);
        _window.MouseMove(At(to));
        _window.MouseUp(At(to), MouseButton.Left);
        TestWindow.Settle();
    }

    private void CheckPart(double start, double end)
    {
        Assert.Equal(start, _import.Start, 0.3);
        Assert.Equal(end, _import.End, 0.3);
    }

    [AvaloniaFact]
    public void A_drag_moves_the_start_the_end_or_the_whole_part()
    {
        CheckPart(0, 15);

        Drag(15, 25);
        CheckPart(0, 25);
        Drag(0, 10);
        CheckPart(10, 25);
        Drag(18, 48);
        CheckPart(40, 55);
        Assert.Equal(_import.StartText, Find<TextBox>("StartBox").Text);

        Drag(80, 80);
        CheckPart(72.5, 87.5);
    }

    [AvaloniaFact]
    public void The_wheel_zooms_at_the_pointer_and_moves_the_view_with_shift()
    {
        Point pointer = At(50);

        for (int i = 0; i < 5; i++)
        {
            _window.MouseWheel(pointer, new Vector(0, 1));
        }

        Assert.InRange(_wave.ViewLength, 30, 35);
        Assert.Equal(pointer.X, At(50).X, 0.5);

        double start = _wave.ViewStart;
        _window.MouseWheel(pointer, new Vector(0, -1), RawInputModifiers.Shift);
        Assert.Equal(start + (_wave.ViewLength / 10), _wave.ViewStart, 0.01);

        for (int i = 0; i < 40; i++)
        {
            _window.MouseWheel(pointer, new Vector(0, -1));
        }

        Assert.Equal((0, 100), (_wave.ViewStart, _wave.ViewLength));
    }

    [AvaloniaFact]
    public void The_scroll_bar_shows_after_a_zoom_and_moves_the_view_but_not_the_marked_part()
    {
        ScrollBar bar = Find<ScrollBar>("WaveScroll");
        double height = _window.Bounds.Height;
        Assert.False(bar.IsVisible);

        for (int i = 0; i < 8; i++)
        {
            _window.MouseWheel(At(99), new Vector(0, 1));
        }

        TestWindow.Settle();
        Assert.True(bar.IsVisible);
        Assert.Equal(height, _window.Bounds.Height);
        Assert.Equal((_wave.ViewStart, 100 - _wave.ViewLength), (bar.Value, bar.Maximum));
        Assert.InRange(_wave.ViewStart + _wave.ViewLength, 99, 100);

        Point left = bar.TranslatePoint(new Point(30, bar.Bounds.Height / 2), _window)!.Value;
        double before = _wave.ViewStart;
        _window.MouseDown(left, MouseButton.Left);
        _window.MouseUp(left, MouseButton.Left);
        TestWindow.Settle();
        Assert.Equal(before - _wave.ViewLength, _wave.ViewStart, 0.01);

        bar.Value = 0;
        TestWindow.Settle();
        Drag(15, 10);
        CheckPart(0, 10);

        for (int i = 0; i < 10; i++)
        {
            _window.MouseWheel(At(5), new Vector(0, -1));
        }

        TestWindow.Settle();
        Assert.False(bar.IsVisible);
        Assert.Equal((0, 100), (_wave.ViewStart, _wave.ViewLength));
    }

    [AvaloniaFact]
    public void A_typed_time_moves_the_part_when_the_box_loses_the_focus()
    {
        TextBox end = Find<TextBox>("EndBox");
        end.Focus();
        end.SelectAll();
        _window.KeyTextInput("20");

        Find<TextBox>("WordsBox").Focus();
        TestWindow.Settle();

        CheckPart(0, 20);
        Assert.Equal("0:20.0", end.Text);
        end.Focus();
        end.SelectAll();
        _window.KeyTextInput("x");
        Find<TextBox>("WordsBox").Focus();
        TestWindow.Settle();
        Assert.Equal("0:20.0", end.Text);

        TextBox start = Find<TextBox>("StartBox");
        start.Focus();
        start.SelectAll();
        _window.KeyTextInput("5");
        _window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, keySymbol: null);
        CheckPart(5, 20);
        Assert.Equal("0:05.0", start.Text);
    }

    [AvaloniaFact]
    public void The_play_button_plays_and_cancel_closes_without_a_sample()
    {
        bool isClosed = false;
        _window.Closed += (_, _) => isClosed = true;

        TestWindow.ClickInPopup(Find<Button>("PlayPartButton"));
        Assert.Equal(1, _plays);
        TestWindow.ClickInPopup(Find<Button>("CancelButton"));

        Assert.True(isClosed);
        Assert.Null(_import.Result);
    }
}
