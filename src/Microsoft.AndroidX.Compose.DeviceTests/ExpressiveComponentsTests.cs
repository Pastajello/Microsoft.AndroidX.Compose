namespace Microsoft.AndroidX.Compose.DeviceTests;

/// <summary>
/// Smoke tests for the Material 3 Expressive bridges (Material3 1.5.0): every
/// node composes, and recomposes after state changes, without JNI errors.
/// </summary>
[TestClass]
[DoNotParallelize]
public class ExpressiveComponentsTests
{
    [TestMethod]
    public async Task AllExpressiveNodes_ComposeInExpressiveTheme()
    {
        var activity = await StartActivity();
        try
        {
            await WaitFor(
                static () => ExpressiveComponentsTestActivity.RenderCount,
                static count => count > 0,
                "The Expressive composition did not complete a render pass.");
            Assert.AreEqual(0, ExpressiveComponentsTestActivity.LastToggle);
        }
        finally
        {
            await FinishActivity(activity);
        }
    }

    [TestMethod]
    public async Task StateChanges_RecomposeExpressiveNodes()
    {
        var activity = await StartActivity();
        try
        {
            await WaitFor(
                static () => ExpressiveComponentsTestActivity.RenderCount,
                static count => count > 0,
                "The Expressive composition did not complete a render pass.");

            for (int expected = 1; expected <= 3; expected++)
            {
                ExpressiveComponentsTestActivity.Toggle.Value = expected;
                int target = expected;
                await WaitFor(
                    static () => ExpressiveComponentsTestActivity.LastToggle,
                    toggle => toggle == target,
                    $"The Expressive composition did not recompose for toggle {target}.");
            }
        }
        finally
        {
            await FinishActivity(activity);
        }
    }

    static async Task<ExpressiveComponentsTestActivity> StartActivity()
    {
        var context = global::Android.App.Application.Context
            ?? throw new InvalidOperationException("Application.Context not set for Expressive tests.");
        ExpressiveComponentsTestActivity.Reset();
        using var intent = new global::Android.Content.Intent(context, typeof(ExpressiveComponentsTestActivity));
        intent.AddFlags(global::Android.Content.ActivityFlags.NewTask);
        context.StartActivity(intent);

        return await WaitFor(
            static () => ExpressiveComponentsTestActivity.Current,
            static activity => activity is not null,
            "Expressive test activity did not start.")
            ?? throw new InvalidOperationException("Expressive test activity was not available.");
    }

    /// <summary>Finishes the activity and waits for OnDestroy, so the next test gets a fresh instance.</summary>
    static async Task FinishActivity(ExpressiveComponentsTestActivity activity)
    {
        activity.RunOnUiThread(activity.Finish);
        await WaitFor(
            static () => ExpressiveComponentsTestActivity.Current is null,
            static destroyed => destroyed,
            "Expressive test activity did not finish.");
    }

    static async Task<T> WaitFor<T>(Func<T> read, Func<T, bool> predicate, string message)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
        T value;
        do
        {
            value = read();
            if (predicate(value))
                return value;
            await Task.Delay(20);
        }
        while (DateTime.UtcNow < deadline);

        Assert.Fail($"{message} Last observed value: {value}.");
        return value;
    }
}
