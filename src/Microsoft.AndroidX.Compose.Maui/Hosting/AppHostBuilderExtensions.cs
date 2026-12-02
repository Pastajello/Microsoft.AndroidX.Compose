using Microsoft.Maui.LifecycleEvents;
using System.Runtime.CompilerServices;
using Microsoft.AndroidX.Compose.Maui.Handlers;
using Microsoft.AndroidX.Compose.Maui.Platform;
using MauiActivityIndicator = Microsoft.Maui.Controls.ActivityIndicator;
using MauiBorder = Microsoft.Maui.Controls.Border;
using MauiBoxView = Microsoft.Maui.Controls.BoxView;
using MauiButton = Microsoft.Maui.Controls.Button;
using MauiCheckBox = Microsoft.Maui.Controls.CheckBox;
using MauiCollectionView = Microsoft.Maui.Controls.CollectionView;
using MauiContentView = Microsoft.Maui.Controls.ContentView;
using MauiDatePicker = Microsoft.Maui.Controls.DatePicker;
using MauiEditor = Microsoft.Maui.Controls.Editor;
using MauiEntry = Microsoft.Maui.Controls.Entry;
using MauiHorizontalStackLayout = Microsoft.Maui.Controls.HorizontalStackLayout;
using MauiImage = Microsoft.Maui.Controls.Image;
using MauiImageButton = Microsoft.Maui.Controls.ImageButton;
using MauiIndicatorView = Microsoft.Maui.Controls.IndicatorView;
using MauiLabel = Microsoft.Maui.Controls.Label;
using MauiNavigationPage = Microsoft.Maui.Controls.NavigationPage;
using MauiFlyoutPage = Microsoft.Maui.Controls.FlyoutPage;
using MauiPage = Microsoft.Maui.Controls.Page;
using MauiPicker = Microsoft.Maui.Controls.Picker;
using MauiProgressBar = Microsoft.Maui.Controls.ProgressBar;
using MauiRadioButton = Microsoft.Maui.Controls.RadioButton;
using MauiRefreshView = Microsoft.Maui.Controls.RefreshView;
using MauiScrollView = Microsoft.Maui.Controls.ScrollView;
using MauiSearchBar = Microsoft.Maui.Controls.SearchBar;
using MauiSlider = Microsoft.Maui.Controls.Slider;
using MauiStepper = Microsoft.Maui.Controls.Stepper;
using MauiSwitch = Microsoft.Maui.Controls.Switch;
using MauiSwipeItem = Microsoft.Maui.Controls.SwipeItem;
using MauiSwipeItemView = Microsoft.Maui.Controls.SwipeItemView;
using MauiSwipeView = Microsoft.Maui.Controls.SwipeView;
using MauiTimePicker = Microsoft.Maui.Controls.TimePicker;
using MauiTabbedPage = Microsoft.Maui.Controls.TabbedPage;
using MauiVerticalStackLayout = Microsoft.Maui.Controls.VerticalStackLayout;
using MauiWebView = Microsoft.Maui.Controls.WebView;

namespace Microsoft.AndroidX.Compose.Maui.Hosting;

/// <summary>
/// <see cref="MauiAppBuilder"/> extensions that switch MAUI's Android
/// renderers over to Jetpack Compose by registering Compose-backed
/// replacements for the stock view handlers.
/// </summary>
public static class AppHostBuilderExtensions
{
    /// <summary>
    /// Registers the Compose-backed handlers shipped by
    /// <c>Microsoft.AndroidX.Compose.Maui</c>. Call <i>after</i>
    /// <c>UseMauiApp&lt;TApp&gt;()</c> so our handlers overwrite the stock
    /// AppCompat / Material handlers in MAUI's registry (last
    /// <c>AddHandler</c> per virtual-view type wins).
    /// </summary>
    /// <remarks>
    /// <para>Layout coverage in this release:</para>
    /// <list type="bullet">
    ///   <item><description><see cref="MauiPage"/> →
    ///     <see cref="PageHandler"/> owns the <em>single</em>
    ///     <c>ComposeView</c> per page and drives the composition
    ///     for everything below.</description></item>
    ///   <item><description>Every <see cref="Microsoft.Maui.Controls.Layout"/>
    ///     (<see cref="MauiVerticalStackLayout"/> /
    ///     <see cref="MauiHorizontalStackLayout"/>, Grid, StackLayout,
    ///     AbsoluteLayout, FlexLayout, custom layouts) →
    ///     <see cref="LayoutHandler"/> emits one Compose <c>Layout</c>
    ///     whose measure policy runs the layout's own MAUI
    ///     <c>ILayoutManager</c>.</description></item>
    ///   <item><description><see cref="MauiScrollView"/> →
    ///     <see cref="ScrollViewHandler"/> wraps its content in
    ///     <c>Modifier.verticalScroll</c> / <c>horizontalScroll</c>.</description></item>
    ///   <item><description>Leaves
    ///     (<see cref="MauiLabel"/> / <see cref="MauiButton"/> /
    ///     <see cref="MauiEntry"/> / <see cref="MauiEditor"/> /
    ///     <see cref="MauiSearchBar"/> / <see cref="MauiImage"/> /
    ///     <see cref="MauiImageButton"/> / <see cref="MauiCheckBox"/> /
    ///     <see cref="MauiSwitch"/> / <see cref="MauiRadioButton"/> /
    ///     <see cref="MauiPicker"/> / <see cref="MauiDatePicker"/> /
    ///     <see cref="MauiTimePicker"/> /
    ///     <see cref="MauiSlider"/> / <see cref="MauiStepper"/> /
    ///     <see cref="MauiProgressBar"/> /
    ///     <see cref="MauiActivityIndicator"/>) fold into the
    ///     enclosing composition via
    ///     <see cref="IComposeHandler"/>.</description></item>
    ///   <item><description>Visual containers
    ///     (<see cref="MauiBorder"/> / <see cref="MauiBoxView"/> /
    ///     <see cref="MauiContentView"/>) render through Compose's
    ///     <c>Box</c> with stroke / fill / clip modifier
    ///     chains.</description></item>
    ///   <item><description>Pull-to-refresh + indicator dots
    ///     (<see cref="MauiRefreshView"/> / <see cref="MauiIndicatorView"/>):
    ///     <see cref="MauiRefreshView"/> wraps a single child
    ///     through Material 3 <c>PullToRefreshBox</c>;
    ///     <see cref="MauiIndicatorView"/> synthesises a Compose
    ///     <c>Row</c> of dot tiles. CarouselView ↔ IndicatorView
    ///     two-way wiring lands in Phase 3.</description></item>
    ///   <item><description>Lists
    ///     (<see cref="MauiCollectionView"/>):
    ///     <see cref="CollectionViewHandler"/> folds the list into the
    ///     page composition as a Compose <see cref="LazyColumn{T}"/>,
    ///     <see cref="LazyRow{T}"/>, or <see cref="LazyVerticalGrid{T}"/>
    ///     (chosen by
    ///     <see cref="Microsoft.Maui.Controls.StructuredItemsView.ItemsLayout"/>)
    ///     instead of MAUI's stock <c>RecyclerView</c>-per-cell-island
    ///     pattern. Each item template is materialised through
    ///     <see cref="ComposeWalker"/>, so Compose-folded leaves inside
    ///     cells inherit the page's <c>MaterialTheme</c> and snapshot
    ///     graph. Selection / <c>ScrollTo</c> / grouping / sticky
    ///     headers are follow-up slices.</description></item>
    ///   <item><description><see cref="MauiNavigationPage"/> →
    ///     <see cref="NavigationPageHandler"/> renders the stack
    ///     through Material 3 <see cref="Scaffold"/> +
    ///     <see cref="TopAppBar"/> chrome, with hardware-back
    ///     and back-arrow pop.</description></item>
    ///   <item><description><see cref="MauiTabbedPage"/> →
    ///     <see cref="TabbedViewHandler"/> renders Material 3 top or
    ///     bottom tab chrome around a swipeable Compose pager with
    ///     two-way current-page selection.</description></item>
    ///   <item><description><see cref="MauiFlyoutPage"/> →
    ///     <see cref="FlyoutViewHandler"/> renders MAUI's effective
    ///     modal or locked-open layout with Material 3 navigation
    ///     drawers while preserving the child page handlers.</description></item>
    /// </list>
    ///
    /// <para>Controls without a Compose handler (BoxView, custom
    /// renderers, third-party controls) are hosted via
    /// <c>AndroidView { factory = child.ToPlatform(MauiContext) }</c>
    /// inside the page composition, so MAUI's normal handler resolution
    /// keeps working.</para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var builder = MauiApp.CreateBuilder()
    ///     .UseMauiApp&lt;App&gt;()
    ///     .UseAndroidXCompose();
    /// </code>
    /// </example>
    /// <example>
    /// Opt in to the Material 3 Expressive motion scheme with
    /// <see cref="ComposeOptions"/>:
    /// <code>
    /// var builder = MauiApp.CreateBuilder()
    ///     .UseMauiApp&lt;App&gt;()
    ///     .UseAndroidXCompose(o =&gt; o.MotionScheme = MaterialMotionScheme.Expressive);
    /// </code>
    /// </example>
    /// <param name="builder">The app builder.</param>
    /// <param name="configure">Optional <see cref="ComposeOptions"/> callback.</param>
    public static MauiAppBuilder UseAndroidXCompose(this MauiAppBuilder builder, Action<ComposeOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new ComposeOptions();
        configure?.Invoke(options);
        builder.Services.AddSingleton(options);

        // The MAUI Application (and its XAML resources) exists once
        // MauiApplication.OnCreate resolves it, before any window/page.
        builder.ConfigureLifecycleEvents(events => events.AddAndroid(android =>
            android.OnApplicationCreate(_ =>
            {
                if (options.PublishColorResources)
                    MaterialColorResources.Attach(options);
            })));

        // Native AOT cannot generate DispatchProxy implementations.
        // Leave MAUI's stock alert subscription in place when dynamic
        // code is unavailable.
        if (RuntimeFeature.IsDynamicCodeSupported)
            ComposeAlertManagerSubscription.Register(builder.Services);

        // Slice 8: install the cross-cutting view-property bumpers on
        // ViewHandler.ViewMapper *before* per-handler registration so
        // every Compose-backed handler picks up Opacity / Translation
        // / Scale / Rotation / IsVisible / Clip / Shadow recomposition
        // through the shared mapper. Idempotent.
        RemapForCompose();

        // Process-wide bridge between MAUI's RequestedTheme /
        // UserAppTheme and the Compose-side MaterialTheme. Resolved
        // by PageHandler.MapContent — see ThemeManager for resolution
        // rules and trade-offs.
        builder.Services.AddSingleton<ThemeManager>();

        builder.ConfigureMauiHandlers(handlers =>
        {
            // Root: the only handler that creates a ComposeView.
            handlers.AddHandler<MauiPage,                   PageHandler>();

            // Containers — folded into the page composition.
            // Every Layout (stacks, Grid, AbsoluteLayout, FlexLayout,
            // StackLayout, custom ILayoutManager layouts).
            handlers.AddHandler<Microsoft.Maui.Controls.Layout, LayoutHandler>();
            handlers.AddHandler<MauiScrollView,             ScrollViewHandler>();

            // Leaves.
            handlers.AddHandler<MauiLabel,                  LabelHandler>();
            handlers.AddHandler<MauiButton,                 ButtonHandler>();
            handlers.AddHandler<MauiEntry,                  EntryHandler>();
            handlers.AddHandler<MauiEditor,                 EditorHandler>();
            handlers.AddHandler<MauiSearchBar,              SearchBarHandler>();
            handlers.AddHandler<MauiImage,                  ImageHandler>();
            handlers.AddHandler<MauiImageButton,            ImageButtonHandler>();
            handlers.AddHandler<MauiCheckBox,               CheckBoxHandler>();
            handlers.AddHandler<MauiSwitch,                 SwitchHandler>();
            handlers.AddHandler<MauiRadioButton,            RadioButtonHandler>();
            handlers.AddHandler<MauiPicker,                 PickerHandler>();
            handlers.AddHandler<MauiDatePicker,             DatePickerHandler>();
            handlers.AddHandler<MauiTimePicker,             TimePickerHandler>();

            // Phase 2 Slice 4 — value & progress leaves.
            handlers.AddHandler<MauiSlider,                 SliderHandler>();
            handlers.AddHandler<MauiStepper,                StepperHandler>();
            handlers.AddHandler<MauiProgressBar,            ProgressBarHandler>();
            handlers.AddHandler<MauiActivityIndicator,      ActivityIndicatorHandler>();

            // Visual containers — render through Compose Box.
            handlers.AddHandler<MauiBorder,                 BorderHandler>();
            handlers.AddHandler<MauiBoxView,                BoxViewHandler>();
            // ContentView collides with stock MAUI's ContentViewHandler;
            // last AddHandler wins, so register ours last.
            handlers.AddHandler<MauiContentView,            ContentViewHandler>();

            // Phase 2 Slice 12 — pull-to-refresh + carousel-position
            // dot strip. RefreshView wraps a single child through
            // PullToRefreshBox; IndicatorView synthesises a Row of Box
            // dots. CarouselView two-way wiring lands in Phase 3.
            handlers.AddHandler<MauiRefreshView,            RefreshViewHandler>();
            handlers.AddHandler<MauiIndicatorView,          IndicatorViewHandler>();

            // Phase 3 Slice 1 — CollectionView folded into the page
            // composition as LazyColumn / LazyRow / LazyVerticalGrid
            // (dispatched by ItemsLayout) instead of the stock
            // per-cell ComposeView island.
            handlers.AddHandler<MauiCollectionView,         CollectionViewHandler>();
            handlers.AddHandler<MauiSwipeView,              SwipeViewHandler>();
            handlers.AddHandler<MauiSwipeItemView,          SwipeItemViewHandler>();
            handlers.AddHandler<MauiSwipeItem,              SwipeItemMenuItemHandler>();

            // Phase 4 Slice 1 — stack navigation. Replaces stock
            // NavigationViewHandler (which hosts pushed pages in
            // fragments under FragmentContainerView + AppCompat
            // toolbar) with a Scaffold + TopAppBar shell whose body
            // hosts the current page via AndroidView.
            handlers.AddHandler<MauiNavigationPage,         NavigationPageHandler>();
            handlers.AddHandler<MauiTabbedPage,             TabbedViewHandler>();

            // Phase 4 Slice 3 — two-pane FlyoutPage. MAUI resolves
            // FlyoutLayoutBehavior into an effective modal or locked
            // mode; the handler renders that contract with Material 3
            // navigation drawers and stable child-page AndroidView hosts.
            handlers.AddHandler<MauiFlyoutPage,             FlyoutViewHandler>();

            // Phase 5 Slice — embed the platform Android WebView in
            // the page composition via AndroidView interop. Subclasses
            // the stock Microsoft.Maui.Handlers.WebViewHandler so all
            // Source / UserAgent / Settings / WebViewClient /
            // WebChromeClient mappers + navigation commands + cookie
            // sync continue to target the real MauiWebView unchanged.
            // BuildNode adds the Compose-side modifier propagation
            // (Opacity / Translation / Scale / Rotation / Clip /
            // Shadow / Semantics) the fallback ComposeWalker path
            // drops on the floor.
            handlers.AddHandler<MauiWebView,                WebViewHandler>();
        });

        return builder;
    }

    static bool s_remapped;

    /// <summary>
    /// Layer Compose-side recomposition triggers onto
    /// <see cref="ViewHandler.ViewMapper"/> for every cross-cutting
    /// <see cref="IView"/> visual / transform property
    /// (<c>Visibility</c>, <c>Opacity</c>, <c>Translation</c>,
    /// <c>Scale</c>, <c>Rotation</c>, <c>Anchor</c>, <c>Clip</c>,
    /// <c>Shadow</c>). The base mapper entries continue to dispatch
    /// to the platform <c>UpdateXxx</c> extensions on <c>ComposeView</c>
    /// — those are no-ops for our folded leaves, since the
    /// <c>ComposeView</c> is detached when a Compose-aware parent
    /// hosts the handler — and the appended hook bumps the handler's
    /// shared view-properties version slot so the next composition
    /// pass re-reads via <see cref="Platform.ModifierBridge.ApplyViewProperties"/>.
    /// </summary>
    /// <remarks>
    /// <para><b>Why <c>AppendToMapping</c> on the global mapper.</b>
    /// <c>ViewHandler.ViewMapper</c> is the static base mapper that
    /// every handler inherits via the <c>PropertyMapper</c> ctor's
    /// chained-defaults call. Mutating it once here adds the bump
    /// hook to every handler in the app domain at once — including
    /// future handlers we add in later slices. Non-Compose handlers
    /// see the appended hook too; the inner <c>handler is
    /// IComposeHandler</c> guard keeps the cost to a single type
    /// check on those.</para>
    ///
    /// <para><b>Idempotency.</b> The static <see cref="s_remapped"/>
    /// flag prevents double-registration when a host calls
    /// <see cref="UseAndroidXCompose"/> twice (e.g. from a unit-test
    /// fixture that rebuilds the app). The hook always runs after
    /// the original mapper, never replaces it — the platform-side
    /// <c>UpdateOpacity</c> still executes against the (detached)
    /// <c>ComposeView</c>.</para>
    /// </remarks>
    static void RemapForCompose()
    {
        if (s_remapped) return;
        s_remapped = true;

        var mapper = Microsoft.Maui.Handlers.ViewHandler.ViewMapper;

        // Each cross-cutting IView visual / transform property gets a
        // dedicated AppendToMapping call so future per-property logic
        // (e.g. swap Visibility to a measure-policy short-circuit when
        // the layout adapter ships) has a clear single-point edit.
        mapper.AppendToMapping(nameof(IView.Visibility),    BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.Opacity),       BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.TranslationX),  BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.TranslationY),  BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.Scale),         BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.ScaleX),        BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.ScaleY),        BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.Rotation),      BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.RotationX),     BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.RotationY),     BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.AnchorX),       BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.AnchorY),       BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.Clip),          BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.Shadow),        BumpViewProperties);

        // Phase 2 Slice 11 — semantics. SemanticProperties.Hint /
        // Description / HeadingLevel and IView.AutomationId all flow
        // through `SemanticsBridge.ApplySemantics(view)` on the same
        // version slot ApplyViewProperties uses, so a runtime mutation
        // recomposes the leaf and rebuilds the merged-semantics block.
        mapper.AppendToMapping(nameof(IView.Semantics),     BumpViewProperties);
        mapper.AppendToMapping(nameof(IView.AutomationId),  BumpViewProperties);

        // Size requests and solid backgrounds are read in BuildNode by
        // Compose-aware handlers (stacks, Image).
        mapper.AppendToMapping(nameof(IView.Background),    BumpViewProperties);
        // Controls raises the "Width" / "Height" keys both for size
        // requests and for the rendered size set by every arrange; react to
        // request changes only, or each arrange recomposes the view and
        // re-runs its parent's layout.
        mapper.AppendToMapping(nameof(IView.Width),  OnSizeRequestKey);
        mapper.AppendToMapping(nameof(IView.Height), OnSizeRequestKey);

        // Layout-affecting child properties re-run the parent's MAUI layout
        // (MAUI usually raises InvalidateMeasure on the parent as well).
        foreach (var key in new[]
        {
            nameof(IView.HorizontalLayoutAlignment), nameof(IView.VerticalLayoutAlignment),
            nameof(IView.Margin),
            nameof(IView.MinimumWidth), nameof(IView.MinimumHeight),
            nameof(IView.MaximumWidth), nameof(IView.MaximumHeight), nameof(IView.Visibility),
        })
        {
            mapper.AppendToMapping(key, (_, view) => MauiLayoutNode.InvalidateParentLayout(view));
        }


        // A root NavigationPage (or one inside a TabbedPage / FlyoutPage)
        // publishes a window toolbar that the stock ToolbarHandler puts in
        // the activity's app bar. NavigationPageHandler draws its own
        // Material 3 TopAppBar (with status-bar insets), so the stock bar
        // would show a second, inset-less title above it.
        Microsoft.Maui.Handlers.ToolbarHandler.Mapper.AppendToMapping(
            nameof(IToolbar.IsVisible), HideStockNavigationToolbar);

        // Shell draws its toolbar inside an AppBarLayout that also covers
        // the status-bar inset (edge-to-edge). The toolbar gets
        // Shell.BackgroundColor, the AppBarLayout keeps the theme's
        // colorPrimary, so the status-bar strip wouldn't match the bar.
        Microsoft.Maui.Handlers.ToolbarHandler.Mapper.AppendToMapping(
            nameof(Microsoft.Maui.Controls.Toolbar.BarBackground), MatchAppBarBackground);
    }

    static readonly ConditionalWeakTable<global::Android.Views.View, Microsoft.Maui.Handlers.IToolbarHandler> s_appBarWatch = new();

    static void MatchAppBarBackground(Microsoft.Maui.Handlers.IToolbarHandler handler, IToolbar toolbar)
    {
        if (handler.PlatformView is not global::Android.Views.View view)
            return;
        if (!s_appBarWatch.TryGetValue(view, out _))
        {
            s_appBarWatch.Add(view, handler);
            // The toolbar is mapped before Shell adds it to the AppBarLayout.
            view.ViewAttachedToWindow += static (sender, _) =>
            {
                if (sender is global::Android.Views.View attached && s_appBarWatch.TryGetValue(attached, out var owner))
                    ApplyAppBarBackground(attached, owner.VirtualView);
            };
        }
        ApplyAppBarBackground(view, toolbar);
    }

    static void ApplyAppBarBackground(global::Android.Views.View view, IToolbar? toolbar)
    {
        if (view.Parent is Google.Android.Material.AppBar.AppBarLayout appBar
            && toolbar is Microsoft.Maui.Controls.Toolbar { BarBackground: Microsoft.Maui.Controls.SolidColorBrush { Color: { } color } })
        {
            appBar.SetBackgroundColor(Microsoft.Maui.Platform.ColorExtensions.ToPlatform(color));
            SystemBars.MatchStatusBarIcons(appBar.Context, color);
        }
    }

    static void HideStockNavigationToolbar(Microsoft.Maui.Handlers.IToolbarHandler handler, IToolbar toolbar)
    {
        if (ComposeOwnsToolbar(handler, toolbar) && handler.PlatformView is global::Android.Views.View view)
            view.Visibility = global::Android.Views.ViewStates.Gone;
    }

    // Only the toolbar MAUI creates for NavigationPage (internal type
    // NavigationPageToolbar), and only while the NavigationPage itself
    // resolves to the Compose handler. Shell's toolbar is left alone.
    internal static bool ComposeOwnsToolbar(IElementHandler handler, IToolbar toolbar) =>
        toolbar.GetType().Name == "NavigationPageToolbar" &&
        handler.MauiContext?.Handlers.GetHandlerType(typeof(MauiNavigationPage)) == typeof(NavigationPageHandler);

    static void OnSizeRequestKey(IViewHandler handler, IView view)
    {
        if (!SizeRequestTracker.Changed(view))
            return;
        BumpViewProperties(handler, view);
        MauiLayoutNode.InvalidateParentLayout(view);
    }

    static void BumpViewProperties(IViewHandler handler, IView view)
    {
        if (handler is IComposeHandler compose)
            compose.BumpViewPropertiesVersion();
    }
}
