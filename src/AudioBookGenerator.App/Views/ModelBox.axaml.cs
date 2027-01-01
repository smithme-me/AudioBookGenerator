using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace AudioBookGenerator.App.Views;

/// <summary>The name of a model: the user types it, or chooses it from a list. A long list has a search.</summary>
internal sealed partial class ModelBox : UserControl
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<ModelBox, string?>(nameof(Text), defaultValue: "", defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<ObservableCollection<string>?> ModelsProperty =
        AvaloniaProperty.Register<ModelBox, ObservableCollection<string>?>(nameof(Models));

    /// <summary>A longer list has a search.</summary>
    private const int ShortList = 10;

    /// <summary>The padding and the border of the flyout.</summary>
    private const double FlyoutEdges = 26;

    private ObservableCollection<string>? _openModels;

    public ModelBox()
    {
        InitializeComponent();

        // Before the controls: a text box uses the arrow keys itself.
        NameField.AddHandler(KeyDownEvent, OnNameKey, RoutingStrategies.Tunnel);
        ModelFilter.AddHandler(KeyDownEvent, OnFilterKey, RoutingStrategies.Tunnel);
        ModelList.AddHandler(KeyDownEvent, OnListKey, RoutingStrategies.Tunnel);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public ObservableCollection<string>? Models
    {
        get => GetValue(ModelsProperty);
        set => SetValue(ModelsProperty, value);
    }

    private void OnOpening(object? sender, EventArgs e)
    {
        ListPanel.Width = Math.Max(0, Bounds.Width - FlyoutEdges);
        ModelFilter.Text = "";

        // The provider can answer while the list is open.
        _openModels = Models;
        _openModels?.CollectionChanged += OnModelsChanged;
        ShowModels();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _openModels?.CollectionChanged -= OnModelsChanged;
        _openModels = null;
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        if (ModelList.SelectedItem is { } selected)
        {
            ModelList.ScrollIntoView(selected);
        }

        (ModelFilter.IsVisible ? ModelFilter : (Control)ModelList).Focus();
    }

    private void OnModelsChanged(object? sender, NotifyCollectionChangedEventArgs e) => ShowModels();

    private void OnFilterChanged(object? sender, TextChangedEventArgs e) => ShowModels();

    private void ShowModels()
    {
        ObservableCollection<string> models = Models ?? [];
        string filter = ModelFilter.Text?.Trim() ?? "";
        string[] found = [.. models.Where(m => m.Contains(filter, StringComparison.OrdinalIgnoreCase))];
        ModelFilter.IsVisible = models.Count > ShortList;
        NoModel.IsVisible = found.Length == 0;
        ModelList.ItemsSource = found;
        ModelList.SelectedItem = found.Contains(Text) ? Text : null;
    }

    private void OnNameKey(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.Down or Key.F4)
        {
            ListButton.Flyout?.ShowAt(ListButton);
            e.Handled = true;
        }
    }

    private void OnFilterKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Down && ModelList.ItemCount > 0)
        {
            ModelList.SelectedIndex = Math.Max(0, ModelList.SelectedIndex);
            ModelList.ContainerFromIndex(ModelList.SelectedIndex)?.Focus(NavigationMethod.Directional);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            Choose(ModelList.ItemCount > 0 ? ModelList.Items[0] as string : null);
            e.Handled = true;
        }
    }

    private void OnListKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Choose(ModelList.SelectedItem as string);
            e.Handled = true;
        }
    }

    /// <summary>A tap on the scroll bar or beside the rows is no choice.</summary>
    private void OnModelTapped(object? sender, TappedEventArgs e) =>
        Choose((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext as string);

    private void Choose(string? model)
    {
        if (model is not null)
        {
            SetCurrentValue(TextProperty, model);
            ListButton.Flyout?.Hide();
            NameField.Focus();
        }
    }
}
