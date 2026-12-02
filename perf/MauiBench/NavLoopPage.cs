namespace MauiBench;

/// <summary>
/// Pushes and pops a detail page <see cref="Iterations"/> times, then logs the
/// JNI global reference count and managed memory before and after (logcat tag
/// <c>MauiBench</c>). Growth that scales with the iteration count is a leak.
/// </summary>
public static class NavLoopPage
{
    /// <summary>Push/pop cycles.</summary>
    public const int Iterations = 100;

    /// <summary>Create the root page; the loop starts once it is loaded.</summary>
    public static ContentPage Create()
    {
        var status = new Label { Text = "Starting…", Margin = 16 };
        var page = new ContentPage { Title = "Navigation loop", Content = status };
        bool started = false;
        page.Loaded += async (_, _) =>
        {
            if (started)
                return;
            started = true;
            await Task.Delay(500);
            var before = Snapshot();
            Log($"before: {before}");
            // Warm-up round so lazily created singletons don't count as growth.
            await Cycle(page, 5);
            var warm = Snapshot();
            Log($"after warm-up (5): {warm}");
            await Cycle(page, Iterations);
            var after = Snapshot();
            Log($"after {Iterations}: {after}");
            Log($"growth per cycle: grefs {(after.Grefs - warm.Grefs) / (double)Iterations:0.00}, " +
                $"managed {(after.ManagedKb - warm.ManagedKb) / (double)Iterations:0.0} KB");
            status.Text = $"done: {after}";
            global::Android.Util.Log.Info("MauiBench", "nav loop done");
        };
        return page;
    }

    static async Task Cycle(ContentPage root, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var detail = new ContentPage
            {
                Title = $"Detail {i}",
                Content = new VerticalStackLayout
                {
                    Padding = 16,
                    Children =
                    {
                        new Label { Text = $"Detail page {i}" },
                        new Entry { Placeholder = "Type here" },
                        new Button { Text = "Back" },
                        new CollectionView { ItemsSource = Enumerable.Range(0, 20).Select(n => $"Row {n}").ToList(), HeightRequest = 300 },
                    },
                },
            };
            await root.Navigation.PushAsync(detail, animated: false);
            await Task.Delay(30);
            await root.Navigation.PopAsync(animated: false);
            await Task.Delay(10);
        }
    }

    readonly record struct Stats(int Grefs, long ManagedKb, long JavaKb)
    {
        public override string ToString() => $"grefs={Grefs} managed={ManagedKb} KB java={JavaKb} KB";
    }

    static Stats Snapshot()
    {
        for (int i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            Java.Lang.JavaSystem.Gc();
            Thread.Sleep(100);
        }
        var runtime = Java.Lang.Runtime.GetRuntime()!;
        return new Stats(
            Java.Interop.JniEnvironment.Runtime.GlobalReferenceCount,
            GC.GetTotalMemory(forceFullCollection: true) / 1024,
            (runtime.TotalMemory() - runtime.FreeMemory()) / 1024);
    }

    static void Log(string message) => global::Android.Util.Log.Info("MauiBench", message);
}
