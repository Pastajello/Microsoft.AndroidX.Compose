namespace AndroidX.Compose;

/// <summary>
/// Thread-affinity helpers. Compose UI objects (layout nodes, focus owners,
/// state holders that remeasure synchronously) must only be touched on the
/// main thread; snapshot <c>MutableState</c> reads and writes are the
/// exception. Code that can be reached from a thread-pool continuation (after
/// an <c>await</c>, from a <c>LaunchedEffect</c> body) routes through here.
/// </summary>
internal static class UiThread
{
    static Android.OS.Handler? s_handler;

    /// <summary><see langword="true"/> on the main (UI) thread.</summary>
    internal static bool IsCurrent => Android.OS.Looper.MyLooper() == Android.OS.Looper.MainLooper;

    static Android.OS.Handler Handler => s_handler ??= new Android.OS.Handler(
        Android.OS.Looper.MainLooper ?? throw new InvalidOperationException("The main looper is not available."));

    /// <summary>Run <paramref name="action"/> now on the main thread, or post it there.</summary>
    internal static void RunOrPost(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (IsCurrent)
            action();
        else if (!Handler.Post(action))
            throw new InvalidOperationException("The main looper is not running.");
    }

    /// <summary>Post <paramref name="action"/> to the main thread.</summary>
    internal static bool Post(Action action) => Handler.Post(action);

    /// <summary>
    /// Throw when called off the main thread, for APIs that return a value
    /// and therefore cannot be deferred.
    /// </summary>
    internal static void Verify(string api)
    {
        if (!IsCurrent)
            throw new InvalidOperationException(
                $"{api} must be called on the main thread (Compose UI objects are not thread-safe). " +
                "Use MainThread.InvokeOnMainThreadAsync or call it from an event handler.");
    }
}
