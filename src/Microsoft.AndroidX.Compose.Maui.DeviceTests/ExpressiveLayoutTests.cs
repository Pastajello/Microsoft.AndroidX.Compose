namespace Microsoft.AndroidX.Compose.Maui.DeviceTests;

/// <summary>Expressive controls get sensible frames from the MAUI layouts.</summary>
[TestClass]
[DoNotParallelize]
public class ExpressiveLayoutTests
{
    /// <summary>
    /// Material3's FloatingActionButtonMenu reports a ~32767 px intrinsic
    /// height; the MAUI stack used to make that the menu's frame and push the
    /// following views off the page.
    /// </summary>
    [TestMethod]
    public async Task FabMenu_InVerticalStack_GetsItsMeasuredHeight()
    {
        var activity = await Start();
        try
        {
            // The menu's measured size reaches the MAUI layout one frame
            // after its first real measure. No WaitForIdleSync: with the bug
            // the main thread never goes idle.
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
            Rect menu = default, after = default;
            while (true)
            {
                await Task.Delay(100);
                (menu, after) = await OnMain(activity, () => (activity.Menu.Frame, activity.After.Frame));
                if (menu.Height > 0 || DateTime.UtcNow > deadline)
                    break;
            }

            // Collapsed: a FAB (56 dp) plus the menu's paddings.
            Assert.IsTrue(menu.Height is > 40 and < 200, $"FabMenu frame {menu}.");
            Assert.AreEqual(menu.Bottom + 8, after.Y, 1, $"Label frame {after} after FabMenu {menu}.");
        }
        finally
        {
            activity.RunOnUiThread(activity.Finish);
            await activity.Destroyed.Task.WaitAsync(TimeSpan.FromSeconds(15));
        }
    }

    static async Task<ExpressiveLayoutTestActivity> Start()
    {
        var context = global::Android.App.Application.Context
            ?? throw new InvalidOperationException("Android application context is unavailable.");
        ExpressiveLayoutTestActivity.ResetCreated();
        using var intent = new global::Android.Content.Intent(context, typeof(ExpressiveLayoutTestActivity));
        intent.AddFlags(global::Android.Content.ActivityFlags.NewTask);
        context.StartActivity(intent);
        var activity = await ExpressiveLayoutTestActivity.Created.WaitAsync(TimeSpan.FromSeconds(15));
        await activity.Composed.Task.WaitAsync(TimeSpan.FromSeconds(15));
        return activity;
    }

    static Task<T> OnMain<T>(global::Android.App.Activity activity, Func<T> read)
    {
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        activity.RunOnUiThread(() =>
        {
            try { result.TrySetResult(read()); }
            catch (Exception e) { result.TrySetException(e); }
        });
        return result.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }
}
