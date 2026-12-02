using Android.Runtime;
using Microsoft.Testing.Extensions;
using Microsoft.Testing.Platform.Builder;
using Microsoft.Testing.Platform.Extensions;
using Microsoft.Testing.Platform.Extensions.Messages;

[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]

namespace Microsoft.AndroidX.Compose.DeviceTests;

/// <summary>
/// Android <c>Instrumentation</c> entry point. Drives the MSTest runner
/// on-device and reports pass/fail/skip counts back via
/// <c>am instrument -w</c>'s <c>INSTRUMENTATION_RESULT</c> stream so a
/// host PC can surface results without launching an activity.
/// </summary>
[Instrumentation(Name = "net.compose.devicetests.TestInstrumentation")]
public class TestInstrumentation : Instrumentation
{
    internal static TestInstrumentation? Current { get; private set; }

    string? _filter;

    protected TestInstrumentation(IntPtr handle, JniHandleOwnership ownership)
        : base(handle, ownership) { }

    public override void OnCreate(Bundle? arguments)
    {
        base.OnCreate(arguments);
        Current = this;
        _filter = arguments?.GetString("filter");
        if (arguments?.GetString("composeBackend") is { } backend)
        {
            global::AndroidX.Compose.Runtime.ComposeRuntimeFlags.IsLinkBufferComposerEnabled = backend switch
            {
                "gap" => false,
                "link" => true,
                _ => throw new ArgumentException("composeBackend must be 'gap' or 'link'.", nameof(arguments))
            };
        }
        Start();
    }

    /// <summary>Releases the current test-host reference when Android destroys the instrumentation.</summary>
    public override void OnDestroy()
    {
        Current = null;
        base.OnDestroy();
    }

    public override async void OnStart()
    {
        base.OnStart();

        var started = new Bundle();
        started.PutInt("pid", global::Android.OS.Process.MyPid());
        SendStatus(0, started);
        ActivityTracker.Register(Application.Context);
        var consumer = new ResultConsumer(this);
        var bundle = new Bundle();
        try
        {
            var ctx = Application.Context
                ?? throw new InvalidOperationException("Application.Context not set on TestInstrumentation.");
            var writeablePath = ctx.GetExternalFilesDir(null)?.AbsolutePath ?? Path.GetTempPath();
            var resultsPath = Path.Combine(writeablePath, "TestResults");
            List<string> runnerArguments = [
                "--results-directory", resultsPath,
                "--report-trx"
            ];
            if (!string.IsNullOrWhiteSpace(_filter))
            {
                runnerArguments.Add("--filter");
                runnerArguments.Add(_filter);
            }

            var builder = await TestApplication.CreateBuilderAsync([.. runnerArguments]);
            builder.AddMSTest(() => [GetType().Assembly]);
            builder.AddTrxReportProvider();
            builder.TestHost.AddDataConsumer(_ => consumer);

            using ITestApplication app = await builder.BuildAsync();
            await app.RunAsync();

            bundle.PutInt("passed", consumer.Passed);
            bundle.PutInt("failed", consumer.Failed);
            bundle.PutInt("skipped", consumer.Skipped);
            bundle.PutString("resultsPath", consumer.TrxReportPath);
            Finish(Result.Ok, bundle);
        }
        catch (Exception ex)
        {
            bundle.PutString("error", ex.ToString());
            Finish(Result.Canceled, bundle);
        }
        finally
        {
            Current = null;
        }
    }

    class ResultConsumer(Instrumentation instrumentation) : IDataConsumer
    {
        int _passed, _failed, _skipped;
        public int Passed => _passed;
        public int Failed => _failed;
        public int Skipped => _skipped;
        public string? TrxReportPath;

        public string Uid => nameof(ResultConsumer);
        public string DisplayName => nameof(ResultConsumer);
        public string Description => "";
        public string Version => "1.0";
        public Task<bool> IsEnabledAsync() => Task.FromResult(true);

        public Type[] DataTypesConsumed => [typeof(TestNodeUpdateMessage), typeof(SessionFileArtifact)];

        public Task ConsumeAsync(IDataProducer dataProducer, IData value, CancellationToken cancellationToken)
        {
            if (value is SessionFileArtifact artifact)
            {
                TrxReportPath = artifact.FileInfo.FullName;
            }
            else if (value is TestNodeUpdateMessage { TestNode: var node })
            {
                var state = node.Properties.SingleOrDefault<TestNodeStateProperty>();
                if (state is InProgressTestNodeStateProperty)
                {
                    // Diagnostics for process crashes: which tests were running
                    // (tests run in parallel unless [DoNotParallelize]) and which
                    // activities earlier tests left alive. Status blocks without
                    // "outcome" are ignored by result parsers.
                    var name = TestName(node);
                    var alive = ActivityTracker.Describe();
                    global::Android.Util.Log.Info("DeviceTests", $"start {name}; alive activities: {alive}");
                    var started = new Bundle();
                    started.PutString("test", name);
                    started.PutString("started", alive);
                    instrumentation.SendStatus(0, started);
                    return Task.CompletedTask;
                }
                string? outcome = state switch
                {
                    PassedTestNodeStateProperty => "passed",
                    FailedTestNodeStateProperty or ErrorTestNodeStateProperty
                        or TimeoutTestNodeStateProperty => "failed",
                    SkippedTestNodeStateProperty => "skipped",
                    _ => null
                };
                if (outcome is null)
                    return Task.CompletedTask;

                _ = outcome switch
                {
                    "passed" => Interlocked.Increment(ref _passed),
                    "failed" => Interlocked.Increment(ref _failed),
                    _ => Interlocked.Increment(ref _skipped),
                };

                var b = new Bundle();
                b.PutString("test", TestName(node));
                b.PutString("outcome", outcome);
                instrumentation.SendStatus(0, b);
            }
            return Task.CompletedTask;
        }

        static string TestName(TestNode node) =>
            node.Properties.SingleOrDefault<TestMethodIdentifierProperty>() is { } id
                ? $"{id.Namespace}.{id.TypeName}.{id.MethodName}"
                : node.DisplayName;
    }

    /// <summary>Tracks created-but-not-destroyed activities for crash diagnostics.</summary>
    sealed class ActivityTracker : Java.Lang.Object, global::Android.App.Application.IActivityLifecycleCallbacks
    {
        static readonly object s_gate = new();
        static readonly List<WeakReference<global::Android.App.Activity>> s_alive = [];
        static ActivityTracker? s_instance;

        internal static void Register(global::Android.Content.Context? context)
        {
            if (s_instance is not null || context?.ApplicationContext is not global::Android.App.Application app)
                return;
            s_instance = new ActivityTracker();
            app.RegisterActivityLifecycleCallbacks(s_instance);
        }

        internal static string Describe()
        {
            lock (s_gate)
            {
                s_alive.RemoveAll(r => !r.TryGetTarget(out _));
                var names = s_alive
                    .Select(r => r.TryGetTarget(out var a) ? a.GetType().Name + (a.IsFinishing ? "(finishing)" : "") : null)
                    .Where(n => n is not null);
                var text = string.Join(",", names);
                return text.Length == 0 ? "none" : text;
            }
        }

        public void OnActivityCreated(global::Android.App.Activity activity, Bundle? savedInstanceState)
        {
            lock (s_gate)
                s_alive.Add(new WeakReference<global::Android.App.Activity>(activity));
        }

        public void OnActivityDestroyed(global::Android.App.Activity activity)
        {
            lock (s_gate)
                s_alive.RemoveAll(r => !r.TryGetTarget(out var a) || ReferenceEquals(a, activity));
        }

        public void OnActivityPaused(global::Android.App.Activity activity) { }
        public void OnActivityResumed(global::Android.App.Activity activity) { }
        public void OnActivitySaveInstanceState(global::Android.App.Activity activity, Bundle outState) { }
        public void OnActivityStarted(global::Android.App.Activity activity) { }
        public void OnActivityStopped(global::Android.App.Activity activity) { }
    }
}
