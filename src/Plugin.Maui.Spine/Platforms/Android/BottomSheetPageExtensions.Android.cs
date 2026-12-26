using Android.Content.Res;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;
using AndroidX.AppCompat.App;
using AndroidX.Core.View;
using Google.Android.Material.BottomSheet;
using Google.Android.Material.Shape;
using Microsoft.Maui.Controls.Platform;
using Microsoft.Maui.Platform;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;
using Plugin.Maui.Spine.Presentation;
using Plugin.Maui.Spine.Sheets;
using AView = Android.Views.View;
using MauiPage = Microsoft.Maui.Controls.Page;

namespace Plugin.Maui.Spine;

internal static class BottomSheetPageExtensions
{
    /// <summary>Asks the open sheet to close: <see langword="true"/> once it goes, <see langword="false"/> when its guard refuses.</summary>
    internal static Func<Task<bool>>? ActiveBottomSheetDismiss { get; private set; }

    internal static event Action? ActiveBottomSheetChanged;

    /// <summary>The open sheet's window, which <see cref="SpineScreen.ExcludeFromCapture"/> marks secure too.</summary>
    internal static Android.Views.Window? ActiveSheetWindow { get; private set; }

    internal static Task<bool> DismissActiveBottomSheet() => ActiveBottomSheetDismiss?.Invoke() ?? Task.FromResult(false);

    internal static async Task<bool> DisplayBottomSheet(
        this MauiPage page,
        Func<IView> bottomSheetFactory,
        Action<BottomSheetBuilder>? builder = null)
    {
        var bottomSheetContent = bottomSheetFactory();
        var tcs = new TaskCompletionSource<bool>();

        var mauiContext = page.Handler?.MauiContext
            ?? throw new InvalidOperationException("MauiContext is null");

        var activity = mauiContext.Context as AppCompatActivity
            ?? throw new InvalidOperationException("Activity is null");

        var bottomSheetBuilder = new BottomSheetBuilder();
        builder?.Invoke(bottomSheetBuilder);

        // ── Dismiss guard ────────────────────────────────────────────────────────
        async Task<bool> CanDismissAsync()
        {
            if (bottomSheetContent is NavigationRegion region
                && region.BindingContext is NavigationRegionViewModel regionVm
                && regionVm.CurrentRegionViewModel is ViewModelBase currentVm)
            {
                return await AskAsync(currentVm);
            }

            if (bottomSheetContent is BindableObject bo && bo.BindingContext is ViewModelBase vm)
                return await AskAsync(vm);

            return true;
        }

        // A guard that answers at once gets the refusal haptic; one that awaits (a "discard changes?"
        // prompt) has already given the user its answer.
        static async Task<bool> AskAsync(ViewModelBase vm)
        {
            var request = vm.OnCloseRequestedAsync();
            var immediate = request.IsCompleted;
            var allowed = await request;

            if (!allowed && immediate)
                Haptics.Play(Haptics.Options.Haptics.DismissBlocked);

            return allowed;
        }

        // ── Back guard ────────────────────────────────────────────────────────────
        // Returns true if the back press was consumed by in-sheet navigation.
        async Task<bool> HandleBackAsync()
        {
            if (bottomSheetContent is not NavigationRegion { BindingContext: NavigationRegionViewModel regionVm })
                return false;

            // A search that has taken the header bar's place ends before the sheet goes back.
            if (regionVm.TryEndSearch())
                return true;

            if (regionVm.BackEnabled())
            {
                await regionVm.BackAsync();
                return true;
            }

            return false;
        }

        // ── Detent resolution ────────────────────────────────────────────────────
        var displayMetrics = activity.Resources!.DisplayMetrics!;
        var screenHeightPx = displayMetrics.HeightPixels;
        var density        = (double)displayMetrics.Density;

        // The fitted height of the sheet in pixels: the region's, plus what the sheet has around it (the handle).
        double? fitHeightPx = null;

        double ResolveDetentHeightPx(SheetDetent detent)
        {
            if (detent.IsFitContent && fitHeightPx is { } fitted) return Math.Min(fitted, screenHeightPx);
            if (detent.AbsoluteHeight.HasValue) return detent.AbsoluteHeight.Value * density;
            if (detent.Percentage.HasValue)     return screenHeightPx * detent.Percentage.Value;
            return screenHeightPx * 0.5;
        }

        var allowedDetents = bottomSheetBuilder.AllowedDetents.Count > 0
            ? bottomSheetBuilder.AllowedDetents
            : new List<SheetDetent> { SheetDetent.MediumDetent };
        var selectedDetent   = bottomSheetBuilder.SelectedDetent ?? allowedDetents[0];
        var sortedDetents    = allowedDetents.OrderBy(d => ResolveDetentHeightPx(d)).ToList();
        var selectedHeightPx = ResolveDetentHeightPx(selectedDetent);

        SpineBottomSheetDialog? dialog = null;
        SheetBlurOverlay? blurOverlay = null;

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            dialog = new SpineBottomSheetDialog(activity, CanDismissAsync, HandleBackAsync, tcs);
            Extensions.KeyFocus.Attach(dialog.Window);

            // ── Overlay ──────────────────────────────────────────────────────────
            // The blur is drawn in the page's own window: the sheet's dialog is a window of its own,
            // and a material can only record what is behind it in its window.
            if (bottomSheetBuilder.BackgroundPageOverlay != BackgroundPageOverlay.Dimmed)
                dialog.Window?.ClearFlags(WindowManagerFlags.DimBehind);
            if (bottomSheetBuilder.BackgroundPageOverlay == BackgroundPageOverlay.Blurred)
                blurOverlay = SheetBlurOverlay.Add(activity);

            // ── Drag handle + content wrapper ────────────────────────────────────
            // Detach the MAUI native view from any previous dialog's wrapper so it
            // can be safely re-parented on every open (fixes "can't reopen" bug).
            var nativeContent = bottomSheetContent.ToPlatform(mauiContext);
            (nativeContent.Parent as ViewGroup)?.RemoveView(nativeContent);


            nativeContent.SetBackgroundColor(Android.Graphics.Color.Transparent);

            var region = bottomSheetContent as NavigationRegion;
            var outerWrapper = BuildSheetWrapper(activity, nativeContent, density, () => region?.PadsSheetBottom ?? true);
            if (region is not null)
            {
                // The region is the same for every sheet and outlives this one.
                void ApplyInsets() => outerWrapper.Post(outerWrapper.RequestApplyInsets);
                region.CurrentPageChanged += ApplyInsets;
                dialog.DismissEvent += (_, _) => region.CurrentPageChanged -= ApplyInsets;
            }

            // Pass MATCH_PARENT params so Material's wrapInBottomSheet adds the
            // wrapper to design_bottom_sheet with full dimensions.
            dialog.SetContentView(outerWrapper,
                new FrameLayout.LayoutParams(
                    ViewGroup.LayoutParams.MatchParent,
                    ViewGroup.LayoutParams.MatchParent));

            // Force design_bottom_sheet to MATCH_PARENT height so the
            // BottomSheetBehavior can position the full-height frame at any detent
            // offset. Without this the frame stays at WRAP_CONTENT (~content height)
            // and leaves an empty dark gap below the content.
            // Accessed via outerWrapper.Parent to avoid a resource-ID dependency.
            if (outerWrapper.Parent is ViewGroup sheetView
                && sheetView.LayoutParameters is { } sheetLp)
            {
                sheetLp.Height = ViewGroup.LayoutParams.MatchParent;
                sheetView.LayoutParameters = sheetLp;
            }

            dialog.SetCancelable(true);
            dialog.Window?.SetSoftInputMode(SoftInput.AdjustResize);
            if (dialog.Window?.DecorView is { } decor)
                SystemInsetsProvider.FollowKeyboard(decor);

            // ── Behavior ─────────────────────────────────────────────────────────
            var behavior = dialog.Behavior;
            behavior.Draggable     = true;
            behavior.FitToContents = false;
            behavior.Hideable      = true;

            var lastSettledState = BottomSheetBehavior.StateHalfExpanded;
            var dragged = false;

            if (sortedDetents.Count == 1)
            {
                // Single detent: anchor at halfExpandedRatio, skip collapsed.
                var heightPx = (int)ResolveDetentHeightPx(sortedDetents[0]);
                behavior.SkipCollapsed     = true;
                behavior.PeekHeight        = heightPx;
                behavior.HalfExpandedRatio = Math.Clamp(
                    (float)(heightPx / (double)screenHeightPx), 0.01f, 0.99f);
                behavior.ExpandedOffset    = Math.Max(0, screenHeightPx - heightPx);
                lastSettledState           = BottomSheetBehavior.StateHalfExpanded;
                behavior.State             = BottomSheetBehavior.StateHalfExpanded;
            }
            else if (sortedDetents.Count == 2)
            {
                // Two detents: collapsed ↔ half-expanded.
                var smallPx = (int)ResolveDetentHeightPx(sortedDetents[0]);
                var largePx = (int)ResolveDetentHeightPx(sortedDetents[1]);
                behavior.SkipCollapsed     = false;
                behavior.PeekHeight        = smallPx;
                behavior.HalfExpandedRatio = Math.Clamp(
                    (float)(largePx / (double)screenHeightPx), 0.01f, 0.99f);
                behavior.ExpandedOffset    = Math.Max(0, screenHeightPx - largePx);
                lastSettledState = selectedHeightPx <= smallPx
                    ? BottomSheetBehavior.StateCollapsed
                    : BottomSheetBehavior.StateHalfExpanded;
                behavior.State = lastSettledState;
            }
            else
            {
                // Three+ detents: smallest → collapsed, middle → half-expanded,
                // largest → expanded.
                var smallPx = (int)ResolveDetentHeightPx(sortedDetents[0]);
                var midPx   = (int)ResolveDetentHeightPx(sortedDetents[sortedDetents.Count / 2]);
                var largePx = (int)ResolveDetentHeightPx(sortedDetents[^1]);
                behavior.SkipCollapsed     = false;
                behavior.PeekHeight        = smallPx;
                behavior.HalfExpandedRatio = Math.Clamp(
                    (float)(midPx / (double)screenHeightPx), 0.01f, 0.99f);
                behavior.ExpandedOffset    = Math.Max(0, screenHeightPx - largePx);
                lastSettledState = GetClosestState(selectedHeightPx, smallPx, midPx, largePx);
                behavior.State   = lastSettledState;
            }

            dialog.SetBehaviorAndStateProvider(behavior, () => lastSettledState);

            if (sortedDetents.Any(d => d.IsFitContent))
            {
                // The same mapping as above, with the fitted height in place of the first guess; the state stays.
                void ApplyFit()
                {
                    if (bottomSheetBuilder.FitHeight?.Invoke() is not { } fit || nativeContent.Height == 0)
                        return;

                    var fitted = fit * density + Math.Max(0, outerWrapper.Height - nativeContent.Height);
                    if (fitHeightPx is { } last && Math.Abs(fitted - last) < 1)
                        return;

                    fitHeightPx = fitted;
                    var heights = sortedDetents.Select(d => (int)ResolveDetentHeightPx(d)).ToArray();
                    behavior.PeekHeight        = heights[0];
                    behavior.HalfExpandedRatio = Math.Clamp(
                        (float)(heights[heights.Length == 2 ? 1 : heights.Length / 2] / (double)screenHeightPx), 0.01f, 0.99f);
                    behavior.ExpandedOffset    = Math.Max(0, screenHeightPx - heights[^1]);
                }

                bottomSheetBuilder.FitHeightChanged += ApplyFit;
                outerWrapper.LayoutChange += (_, _) => outerWrapper.Post(() => bottomSheetBuilder.RefreshFit?.Invoke());
            }

            // The sheet is laid out at full height and slid down to each detent, so the part of it
            // below the screen is the overhang a page footer is lifted by. A drag moves the sheet
            // with offsetTopAndBottom — no layout — and onSlide is the only callback that sees it.
            double SmallestDetentPx() => ResolveDetentHeightPx(sortedDetents[0]);

            void ReportOverhang(AView sheet)
            {
                if (region is null || sheet.Parent is not AView parent || parent.Height == 0)
                    return;

                // Below the smallest detent the sheet is on its way out; the footer goes with it.
                var overhangPx = Math.Clamp(sheet.Top + sheet.Height - parent.Height, 0, Math.Max(0, parent.Height - SmallestDetentPx()));
                region.SetSheetOverhang(overhangPx / density);
            }

            // The blur shows as much of itself as the sheet shows of its smallest detent: all of it at
            // every detent, less as the sheet is dragged away.
            void FollowSheet(AView sheet)
            {
                ReportOverhang(sheet);
                if (blurOverlay is not null && sheet.Parent is AView parent && parent.Height > 0)
                    blurOverlay.Slide = (float)((parent.Height - sheet.Top) / SmallestDetentPx());
            }

            // Track the last stable state so a rejected cancel can snap back to it.
            behavior.AddBottomSheetCallback(new SheetStateCallback(
                onStateChanged: (_, state) =>
                {
                    if (state == BottomSheetBehavior.StateDragging)
                    {
                        dragged = true;
                    }
                    else if (state == BottomSheetBehavior.StateExpanded
                        || state == BottomSheetBehavior.StateHalfExpanded
                        || state == BottomSheetBehavior.StateCollapsed)
                    {
                        // Only a drag the user let go of; a programmatic snap-back plays nothing.
                        if (dragged && state != lastSettledState)
                            Haptics.Play(Haptics.Options.Haptics.SheetDetent);

                        dragged = false;
                        lastSettledState = state;
                    }
                },
                onSlide: (sheet, _) => FollowSheet(sheet)
            ));

            // The first position comes from a layout pass, not from a slide. BottomSheetBehavior
            // offsets the sheet to its detent after the layout that raises LayoutChange, hence the post.
            if (outerWrapper.Parent is AView sheetForLayout)
                sheetForLayout.LayoutChange += (_, _) => sheetForLayout.Post(() => FollowSheet(sheetForLayout));

            dialog.DismissEvent += (_, _) =>
            {
                region?.SetSheetOverhang(0);
                blurOverlay?.Remove();
                ActiveSheetWindow = null;
            };

            ActiveSheetWindow = dialog.Window;
            SpineScreen.Secure(dialog.Window);

            // A field on the page underneath keeps its keyboard over the sheet otherwise (a chat's composer).
            if (activity.CurrentFocus is { } focused)
            {
                WindowCompat.GetInsetsController(activity.Window!, focused).Hide(WindowInsetsCompat.Type.Ime());
                focused.ClearFocus();
            }

            dialog.Show();
            SpineOverlay.OnSheetShown(dialog.Window);

            // ── Material container shape ─────────────────────────────────────────
            // Apply rounded top corners directly to the design_bottom_sheet container
            // so the shape is authoritative and cannot be overridden by any child view.
            var sheetId     = activity.Resources?.GetIdentifier("design_bottom_sheet", "id", activity.PackageName) ?? 0;
            var bottomSheet = sheetId != 0 ? dialog.FindViewById<FrameLayout>(sheetId) : null;
            if (bottomSheet != null)
            {
                var radius = (float)(28 * density);

                var shape = new ShapeAppearanceModel.Builder()
                    .SetTopLeftCorner(CornerFamily.Rounded, radius)
                    .SetTopRightCorner(CornerFamily.Rounded, radius)
                    .Build();

                var shapeDrawable = new MaterialShapeDrawable(shape);
                shapeDrawable.FillColor = ColorStateList.ValueOf(ResolveSurfaceColor(activity));

                bottomSheet.SetBackground(shapeDrawable);

                // The surface is painted once, so an open sheet is painted again when the theme changes: after
                // the activity's theme has taken the new mode. The sheet's behaviour may have put a drawable of
                // its own in place of the one above.
                if (Application.Current is { } app)
                {
                    void Repaint(object? sender, AppThemeChangedEventArgs e) => MainThread.BeginInvokeOnMainThread(() =>
                    {
                        var surface = ColorStateList.ValueOf(ResolveSurfaceColor(activity));
                        shapeDrawable.FillColor = surface;
                        if (bottomSheet.Background is MaterialShapeDrawable current)
                            current.FillColor = surface;
                    });

                    app.RequestedThemeChanged += Repaint;
                    dialog.DismissEvent += (_, _) => app.RequestedThemeChanged -= Repaint;
                }

                bottomSheet.ClipToOutline = true;
                bottomSheet.SetClipChildren(true);
                bottomSheet.SetClipToPadding(true);
            }
        });

        // ── Programmatic dismiss hook ─────────────────────────────────────────────
        ActiveBottomSheetDismiss = () => MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (!await CanDismissAsync()) return false;
            dialog?.Dismiss();
            return true;
        });
        ActiveBottomSheetChanged?.Invoke();

        var result = await tcs.Task;

        ActiveBottomSheetDismiss = null;
        ActiveBottomSheetChanged?.Invoke();
        return result;
    }

    // ── Blur overlay ─────────────────────────────────────────────────────────────

    /// <summary>
    /// The <see cref="MaterialPreset.BlurThin"/> material over the page behind a sheet, in the page's
    /// window. It fades in as the dialog slides up and out as it slides away (window animations no
    /// callback reports), and in between shows as much of itself as <see cref="Slide"/> says.
    /// </summary>
    private sealed class SheetBlurOverlay
    {
        // The sheet dialog's window slides in and out in about this long.
        private const long FadeMs = 250;

        // The drawable reads its values from a MAUI view, as every material does; this one is never shown.
        private readonly Microsoft.Maui.Controls.ContentView _owner = new();
        private readonly FrameLayout _view;
        private readonly MaterialDrawable _material;
        private readonly Android.Animation.ValueAnimator _fade = Android.Animation.ValueAnimator.OfFloat(0, 1)!;
        private float _slide = 1;

        private SheetBlurOverlay(Android.Content.Context context)
        {
            Material.SetPreset(_owner, MaterialPreset.BlurThin);

            _view = new FrameLayout(context) { Clickable = false, Focusable = false, ImportantForAccessibility = ImportantForAccessibility.No };
            _material = new MaterialDrawable(_view, context.Resources?.DisplayMetrics?.Density ?? 1);
            _material.Update(_owner);
            _view.Background = _material;

            _fade.SetDuration(FadeMs);
            _fade.Update += (_, _) => Apply();
            Apply();
        }

        public static SheetBlurOverlay Add(Android.App.Activity activity)
        {
            var overlay = new SheetBlurOverlay(activity);
            (activity.Window?.DecorView as ViewGroup)?.AddView(overlay._view,
                new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
            overlay._fade.Start();
            return overlay;
        }

        /// <summary>How much of the sheet's smallest detent shows, from 0 up; 1 and more is all of the blur.</summary>
        public float Slide
        {
            set
            {
                _slide = Math.Clamp(value, 0, 1);
                Apply();
            }
        }

        // A blur that grows, not a sharp page fading over a blurred one.
        private void Apply() => _material.Presence = _fade.AnimatedFraction * _slide;

        public void Remove()
        {
            var shown = _material.Presence;
            _fade.Cancel();

            var fadeOut = Android.Animation.ValueAnimator.OfFloat(0, 1)!;
            fadeOut.SetDuration((long)(FadeMs * shown));
            fadeOut.Update += (_, _) => _material.Presence = shown * (1 - fadeOut.AnimatedFraction);
            fadeOut.AnimationEnd += (_, _) => (_view.Parent as ViewGroup)?.RemoveView(_view);
            fadeOut.Start();
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds the sheet's content: the MAUI content view filling the sheet, and a drag-handle pill
    /// drawn over its top edge. The region keeps an ordinary page's content below the handle
    /// (<see cref="HeaderBarConstants.SheetTopPadding"/>); a page that runs to the edge, such as a
    /// camera, goes under it.
    /// </summary>
    private static FrameLayout BuildSheetWrapper(
        Android.Content.Context context,
        AView nativeContent,
        double density,
        Func<bool> padsBottom)
    {
        var handleHeightPx = (int)(4  * density);
        var handleWidthPx  = (int)(32 * density);
        var handleCornerPx = (int)(2  * density);
        var handleVPadPx   = (int)(8  * density);

        var handleBaseColor = ResolveMaterialColor(
            context,
            "colorOnSurfaceVariant",
            Android.Graphics.Color.Gray);
        var handleAlpha     = (int)(0.4f * 255);
        var handleColorInt  = (handleAlpha << 24) | ((int)handleBaseColor & 0x00FFFFFF);

        var handleDrawable = new GradientDrawable();
        handleDrawable.SetShape(ShapeType.Rectangle);
        handleDrawable.SetColor(new Android.Graphics.Color(handleColorInt));
        handleDrawable.SetCornerRadius(handleCornerPx);

        var handlePill = new AView(context) { Background = handleDrawable };

        var handleContainer = new FrameLayout(context);
        handleContainer.SetPadding(0, handleVPadPx, 0, 0 /*handleVPadPx*/);
        handleContainer.AddView(handlePill,
            new FrameLayout.LayoutParams(handleWidthPx, handleHeightPx, GravityFlags.Center));

        var wrapper = new FrameLayout(context);

        wrapper.AddView(nativeContent,
            new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MatchParent,
                ViewGroup.LayoutParams.MatchParent));

        // Not clickable, so touches on the handle reach the content below it.
        wrapper.AddView(handleContainer,
            new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MatchParent,
                ViewGroup.LayoutParams.WrapContent,
                GravityFlags.Top));

        // Respect the system navigation bar for edge-to-edge layouts: apply bottom
        // padding equal to the nav-bar height, unless the keyboard is visible (in
        // which case AdjustResize already handled the offset).
        ViewCompat.SetOnApplyWindowInsetsListener(wrapper, new BottomPaddingInsetsListener(padsBottom));

        return wrapper;
    }

    private static Android.Graphics.Color ResolveSurfaceColor(Android.Content.Context context)
        => ResolveMaterialColor(
            context,
            "colorSurface",
            Android.Graphics.Color.White);

    /// <summary>
    /// Resolves a Material / AppCompat theme color attribute by name, falling back to
    /// <paramref name="fallback"/> if the attribute is not present or resolution fails.
    /// Attribute IDs are looked up at runtime so no generated Resource class is needed.
    /// </summary>
    internal static Android.Graphics.Color ResolveMaterialColor(
        Android.Content.Context context,
        string attrName,
        Android.Graphics.Color fallback)
    {
        try
        {
            // Merged app resources contain all library attrs (including Material).
            var attrId = context.Resources?.GetIdentifier(attrName, "attr", context.PackageName) ?? 0;
            if (attrId == 0) return fallback;

            var tv = new Android.Util.TypedValue();
            if (context.Theme?.ResolveAttribute(attrId, tv, true) == true)
                return new Android.Graphics.Color(tv.Data);
        }
        catch { }
        return fallback;
    }

    private static int GetClosestState(double targetPx, int smallPx, int midPx, int largePx)
    {
        (double dist, int state)[] candidates =
        [
            (Math.Abs(targetPx - smallPx), BottomSheetBehavior.StateCollapsed),
            (Math.Abs(targetPx - midPx),   BottomSheetBehavior.StateHalfExpanded),
            (Math.Abs(targetPx - largePx), BottomSheetBehavior.StateExpanded),
        ];
        return candidates.MinBy(c => c.dist).state;
    }

    // ── SpineBottomSheetDialog ────────────────────────────────────────────────────

    /// <summary>
    /// Extends <see cref="BottomSheetDialog"/> to intercept <c>Cancel()</c> and run the
    /// dismiss guard before allowing the sheet to close.
    /// </summary>
    private sealed class SpineBottomSheetDialog : BottomSheetDialog
    {
        private readonly Func<Task<bool>> _canDismiss;
        private readonly Func<Task<bool>> _handleBack;
        private BottomSheetBehavior? _behavior;
        private Func<int>? _getLastSettledState;
        // Set to true once the dismiss guard has passed so that re-entry from the
        // STATE_HIDDEN → cancel() callback path doesn't re-run the guard.
        private bool _dismissGranted;

        public SpineBottomSheetDialog(
            Android.Content.Context context,
            Func<Task<bool>> canDismiss,
            Func<Task<bool>> handleBack,
            TaskCompletionSource<bool> tcs)
            : base(context)
        {
            _canDismiss = canDismiss;
            _handleBack = handleBack;
            // Resolve the TCS when the dialog window is actually removed (any path).
            DismissEvent += (_, _) => tcs.TrySetResult(false);
        }

        public void SetBehaviorAndStateProvider(
            BottomSheetBehavior behavior,
            Func<int> getLastSettledState)
        {
            _behavior            = behavior;
            _getLastSettledState = getLastSettledState;
        }

        // ── Physical / system back key ────────────────────────────────────────────
        // Overriding OnBackPressed intercepts the key BEFORE BottomSheetDialog's
        // own handler sets behavior.State = STATE_HIDDEN, which would slide the
        // sheet away and leave the dim overlay stranded (issue #2).
        public override void OnBackPressed()
        {
            _ = HandleBackKeyAsync();
        }

        private async Task HandleBackKeyAsync()
        {
            // In-sheet navigation takes priority.
            if (await _handleBack())
                return;

            // Nothing left to navigate back to — fall through to dismiss.
            await ExecuteDismissAsync(animateToHidden: true);
        }

        // ── Swipe-to-dismiss / outside-tap ────────────────────────────────────────
        // Cancel() is reached when the behavior has already moved to STATE_HIDDEN
        // (swipe) or the user tapped the backdrop.  No in-sheet navigation here.
        public override void Cancel()
        {
            _ = ExecuteDismissAsync(animateToHidden: false);
        }

        // ── Shared dismiss path ───────────────────────────────────────────────────
        private async Task ExecuteDismissAsync(bool animateToHidden)
        {
            // Skip the guard if it already passed (re-entry from STATE_HIDDEN callback).
            if (!_dismissGranted && !await _canDismiss())
            {
                // Guard rejected — snap the sheet back to the last stable detent.
                if (_behavior != null && _getLastSettledState != null)
                {
                    var restoreState = _getLastSettledState();
                    MainThread.BeginInvokeOnMainThread(() => _behavior.State = restoreState);
                }
                return;
            }

            _dismissGranted = true;

            if (animateToHidden
                && _behavior != null
                && _behavior.Hideable
                && _behavior.State != BottomSheetBehavior.StateHidden)
            {
                // Slide the sheet down; the behavior's internal STATE_HIDDEN callback
                // will call cancel() / dismiss() to complete the teardown.
                MainThread.BeginInvokeOnMainThread(
                    () => _behavior.State = BottomSheetBehavior.StateHidden);
            }
            else
            {
                MainThread.BeginInvokeOnMainThread(() => base.Cancel());
            }
        }
    }

    // ── SheetStateCallback ────────────────────────────────────────────────────────

    private sealed class SheetStateCallback : BottomSheetBehavior.BottomSheetCallback
    {
        private readonly Action<AView, int>?   _onStateChanged;
        private readonly Action<AView, float>? _onSlide;

        public SheetStateCallback(
            Action<AView, int>?   onStateChanged = null,
            Action<AView, float>? onSlide        = null)
        {
            _onStateChanged = onStateChanged;
            _onSlide        = onSlide;
        }

        public override void OnSlide(AView bottomSheet, float slideOffset)
            => _onSlide?.Invoke(bottomSheet, slideOffset);

        public override void OnStateChanged(AView bottomSheet, int newState)
            => _onStateChanged?.Invoke(bottomSheet, newState);
    }

    // ── BottomPaddingInsetsListener ───────────────────────────────────────────────

    /// <summary>
    /// Applies bottom padding equal to the system navigation-bar height so that
    /// sheet content is never hidden behind gesture handles or the nav bar.
    /// Padding is suppressed when the IME is visible because <c>AdjustResize</c>
    /// already repositions the content.
    /// </summary>
    private sealed class BottomPaddingInsetsListener(Func<bool> padsBottom) : Java.Lang.Object, IOnApplyWindowInsetsListener
    {
        public WindowInsetsCompat? OnApplyWindowInsets(AView? v, WindowInsetsCompat? insets)
        {
            if (v is null || insets is null)
                return insets;

            // Material's BottomSheetBehavior pads the sheet for the navigation bar as well; with this
            // padding on top, every sheet ended two navigation bars above the screen's edge, and a
            // page that excludes Bottom could not reach it. The sheet gets its insets before this
            // view does, so clearing its padding here wins.
            if (v.Parent is AView sheet && sheet.PaddingBottom != 0)
                sheet.SetPadding(sheet.PaddingLeft, sheet.PaddingTop, sheet.PaddingRight, 0);

            var sysBarInsets  = insets.GetInsets(WindowInsetsCompat.Type.SystemBars()) ?? AndroidX.Core.Graphics.Insets.None;
            var imeInsets     = insets.GetInsets(WindowInsetsCompat.Type.Ime()) ?? AndroidX.Core.Graphics.Insets.None;
            var bottomPadding = imeInsets!.Bottom > 0 || !padsBottom() ? 0 : sysBarInsets!.Bottom;
            v.SetPadding(v.PaddingLeft, v.PaddingTop, v.PaddingRight, bottomPadding);
            SystemInsetsProvider.ReportKeyboard(v, insets);
            return insets;
        }
    }
}
