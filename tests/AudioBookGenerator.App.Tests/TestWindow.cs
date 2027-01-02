using AudioBookGenerator.App.Views;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels;
using AudioBookGenerator.ViewModels.Books;
using AudioBookGenerator.ViewModels.Tests;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace AudioBookGenerator.App.Tests;

/// <summary>The main window over fakes, with the work that a user does on it.</summary>
internal sealed class TestWindow : IDisposable
{
    private TestWindow()
    {
        Services.Projects.CreateProject("The Lanterns");
        Services.Projects.SaveCharacter("The Lanterns", SampleBook.Character("Malin", (CharacterField.Hair, "black")));
        Main = new MainViewModel(Services, Dialogs);
        Window = new MainWindow { DataContext = Main };
        Window.Show();
    }

    public FakeServices Services { get; } = new();

    public FakeDialogs Dialogs { get; } = new();

    public MainViewModel Main { get; }

    public MainWindow Window { get; }

    public static async Task<TestWindow> StartAsync()
    {
        var test = new TestWindow();
        await test.Main.StartCommand.ExecuteAsync(null);
        Settle();
        return test;
    }

    /// <summary>The Characters page.</summary>
    public static async Task<TestWindow> OpenAsync()
    {
        TestWindow test = await StartAsync();
        test.Main.Page = 1;
        Settle();
        return test;
    }

    /// <summary>The Books page, after an import with a click.</summary>
    public static async Task<TestWindow> OpenWithBookAsync()
    {
        TestWindow test = await StartAsync();
        test.Main.Settings.ModelName = "qwen";
        test.Services.Reader.Source = new SourceText("Stone Lantern", SampleBook.Text);
        test.Dialogs.PickedFiles = ["book.txt"];
        test.Click(test.Find<Button>(b => b.Name == "ImportButton"), new Point(10, 10));
        return test;
    }

    public void Dispose()
    {
        Window.Close();
        Services.Dispose();
    }

    public void Type(TextBox box, string text)
    {
        box.Focus();
        box.SelectAll();
        Window.KeyTextInput(text);
        Settle();
    }

    /// <summary>Runs the layout and the render passes that the last change asked for.</summary>
    public static void Settle()
    {
        for (int i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    public T Find<T>() where T : Control => Find<T>(_ => true);

    public T Find<T>(Func<T, bool> match) where T : Control =>
        Window.GetVisualDescendants().OfType<T>().First(c => c.IsEffectivelyVisible && match(c));

    /// <summary>Opens a tab of the profile.</summary>
    public void OpenTab(string header)
    {
        TabItem tab = Find<TabItem>(t => Equals(t.Header, header));
        Click(tab, new Point(tab.Bounds.Width / 2, tab.Bounds.Height / 2));
    }

    /// <summary>The name of a character or a persona in the tree.</summary>
    public Border Node(string name) =>
        Find<Border>(b => b.Classes.Contains("node") && b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == name));

    /// <summary>Right-clicks a node, and then chooses an item of its menu.</summary>
    public void Choose(string node, string item) => Choose(Node(node), item);

    /// <summary>Right-clicks a control, and then chooses an item of its menu.</summary>
    public void Choose(Control target, string item)
    {
        Point point = target.TranslatePoint(new Point(5, 5), Window)!.Value;
        Window.MouseDown(point, MouseButton.Right);
        Window.MouseUp(point, MouseButton.Right);
        Settle();

        ContextMenu menu = target.ContextMenu!;
        Assert.True(menu.IsOpen);
        menu.Items.OfType<MenuItem>().Single(i => Equals(i.Header, item)).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        menu.Close();
        Settle();
    }

    public Button Tile(string title) => Find<Button>(b => b.Classes.Contains("tile") && b.DataContext is BookViewModel book && book.Title == title);

    /// <summary>From the Books page to the characters of this book.</summary>
    public void FindCharactersOf(string book) => Choose(Tile(book), "Find characters");

    public void PressFind() => Click(Find<Button>(b => b.Name == "FindButton"), new Point(10, 10));

    /// <summary>The search for names is on another thread, so <see cref="Settle"/> alone can return before its end.</summary>
    public async Task WaitForFindAsync()
    {
        await Assert.IsAssignableFrom<Task>(Main.Characters.Casting.FindCommand.ExecutionTask);
        Settle();
    }

    /// <summary>A popup can be a window of its own.</summary>
    public static void ClickInPopup(Control target)
    {
        TopLevel top = TopLevel.GetTopLevel(target)!;
        Point point = target.TranslatePoint(new Point(5, 5), top)!.Value;
        top.MouseDown(point, MouseButton.Left);
        top.MouseUp(point, MouseButton.Left);
        Settle();
    }

    public void Click(Visual target, Point at) => Click(target, at, RawInputModifiers.None);

    public void Click(Visual target, Point at, RawInputModifiers keys)
    {
        Point point = target.TranslatePoint(at, Window)!.Value;
        Window.MouseDown(point, MouseButton.Left, keys);
        Window.MouseUp(point, MouseButton.Left, keys);
        Settle();
    }
}
