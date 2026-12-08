using System.Collections.Generic;
using System.Linq;

namespace TextBoxRepeaterUnload;

public sealed class Item
{
    public string Name { get; set; } = "";
}

public sealed partial class MainPage : Page
{
    public MainPage()
    {
        this.InitializeComponent();
        Repeater.ItemsSource = Enumerable.Range(1, 3).Select(i => new Item { Name = $"Item {i}" }).ToList();
        ReproLogProvider.Changed += () => DispatcherQueue.TryEnqueue(UpdateStatus);

        // --auto: remove the repeater once it has rendered, report, and exit (for scripted runs).
        if (System.Environment.GetCommandLineArgs().Contains("--auto"))
            Loaded += async (_, _) =>
            {
                await System.Threading.Tasks.Task.Delay(1500);
                var args = System.Environment.GetCommandLineArgs();
                var mode = args.Contains("--move") ? "move" : args.Contains("--replace") ? "replace" : args.Contains("--clear-in-loaded") ? "clear-in-loaded" : args.Contains("--clear") ? "clear" : "remove";
                if (mode == "move") Move_Click(this, new RoutedEventArgs());
                else if (mode == "clear-in-loaded") ClearInLoaded_Click(this, new RoutedEventArgs());
                else if (mode == "clear") Clear_Click(this, new RoutedEventArgs());
                else if (mode == "replace") Replace_Click(this, new RoutedEventArgs());
                else Remove_Click(this, new RoutedEventArgs());
                await System.Threading.Tasks.Task.Delay(1500);
                if (mode == "clear")
                {
                    // Put the same repeater back and give it a fresh list: does it lay its rows out again?
                    HostPanel.Children.Add(HostControl);
                    Repeater.ItemsSource = Enumerable.Range(1, 3).Select(i => new Item { Name = $"Back {i}" }).ToList();
                    await System.Threading.Tasks.Task.Delay(1500);
                    var boxes = Enumerable.Range(0, Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(Repeater)).Select(i => Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(Repeater, i)).OfType<TextBox>().Where(b => b.ActualHeight > 0).Select(b => b.Text).ToList();
                    System.Console.WriteLine($"AFTER RE-ADD: repeater loaded={Repeater.IsLoaded} height={Repeater.ActualHeight:0} visible rows={boxes.Count} texts=[{string.Join(", ", boxes)}]");
                }
                System.Console.Write($"[{mode}] ");
                System.Console.WriteLine($"REPRO RESULT: {ReproLogProvider.CollectionChangeErrors} 'Cannot run layout in the middle of a collection change' error(s) logged");
                Application.Current.Exit();
            };
    }

    private void UpdateStatus()
        => Status.Text = $"Errors logged: {ReproLogProvider.CollectionChangeErrors}";

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        HostControl.Content = null;
        UpdateStatus();
    }

    // The same Clear(), but run from a Loaded handler, i.e. inside Uno's layout tick
    // (CoreServices.UpdateLayoutAndRaiseLoaded), the way a docking host rebuilds when it loads.
    private void ClearInLoaded_Click(object sender, RoutedEventArgs e)
    {
        var probe = new Border { Height = 1 };
        probe.Loaded += (_, _) => HostPanel.Children.Clear();
        Root.Children.Add(probe);
        UpdateStatus();
    }

    // UIElementCollection.Clear() on the panel that holds the repeater (what a docking host does on rebuild).
    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        // A docking host is mid-rebuild here, so its measure is already dirty when it clears.
        HostPanel.InvalidateMeasure();
        HostPanel.Children.Clear();
        UpdateStatus();
    }

    // Replace the list while rows are realized (the repeater stays in the window).
    private void Replace_Click(object sender, RoutedEventArgs e)
    {
        Repeater.ItemsSource = Enumerable.Range(1, 3).Select(i => new Item { Name = $"New {i}" }).ToList();
        UpdateStatus();
    }

    // Reparent in one step, the way a docking host re-wraps its content.
    private void Move_Click(object sender, RoutedEventArgs e)
    {
        if (HostControl.Content == Host) { HostControl.Content = null; OtherHost.Content = Host; }
        else { OtherHost.Content = null; HostControl.Content = Host; }
        UpdateStatus();
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        HostControl.Content = Host;
        UpdateStatus();
    }
}
