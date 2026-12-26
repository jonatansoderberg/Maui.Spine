using System.Reflection;
using System.Runtime.CompilerServices;

namespace MauiSpineSampleApp;

/// <summary>
/// Opens and closes the Showcase's pages one after another and tells which of them stay in memory:
/// <c>SPINE_SHOWCASE_LEAKS=all</c>, a part of them (<c>2/3</c>, to run three at once on the Mac), or page types separated
/// by commas (<c>RowsPage,FitSheetPage</c>). Every page that can
/// be opened without a parameter and without asking the user for something is tried, and a lightbox opened from a sheet;
/// then those that stayed once more. Prints <c>[Leaks]</c> lines and quits:
/// <c>open -n --env SPINE_SHOWCASE_LEAKS=all --stdout /tmp/leaks.log "Spine Showcase.app"</c>.
/// </summary>
public static class LeakCheck
{
    // A guard, a permission or a sign-in stands in the way of these.
    private static readonly HashSet<Type> Skipped =
    [
        typeof(Pages.MainPage), typeof(Pages.VoiceLab.VoiceLabPage), typeof(Pages.Assistant.AssistantPage),
        typeof(Pages.Biometrics.StatementPage), typeof(Pages.Biometrics.PinPage), typeof(Pages.Guards.VaultPage),
        typeof(Pages.SignIn.MembersPage), typeof(Pages.Purchases.StatisticsPage), typeof(Pages.Barcodes.BarcodesPage),
    ];

    private static readonly Dictionary<string, List<WeakReference<object>>> Opened = [];

    public static async Task RunAsync(string which)
    {
        try
        {
            await Task.Delay(1000);

            var names = which.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var (part, parts) = names is ["all"] ? (1, 1)
                : which.Split('/') is [var a, var b] && int.TryParse(a, out var p) && int.TryParse(b, out var of) ? (p, of)
                : (0, 0);
            var pages = typeof(LeakCheck).Assembly.GetTypes()
                .Where(type => type.GetCustomAttributes<NavigableAttribute>().Any() && !type.IsAbstract)
                .Where(type => parts > 0 ? !Skipped.Contains(type) && !TakesParameter(type) : names.Contains(type.Name))
                .OrderBy(type => type.Name, StringComparer.Ordinal)
                .Where((_, i) => parts == 0 || i % parts == part - 1)
                .ToList();

            // Twice, the second time only those that stayed: one that is kept until the next one opens is no leak,
            // one that is kept each time it is opened is.
            for (var round = 1; round <= 2 && pages.Count > 0; round++)
            {
                foreach (var page in pages)
                    await VisitAsync(page);

                if (part == 1)
                    await VisitLightboxOverSheetAsync();

                await ReportAsync($"after round {round}, {pages.Count} pages");
                pages.RemoveAll(page => !Opened.TryGetValue(page.Name, out var opened) || !opened.Any(IsAlive));
            }

            foreach (var (name, one) in Opened.SelectMany(o => o.Value.Where(IsAlive).Take(1).Select(one => (o.Key, one))).Take(12))
                Print($"what keeps {name}: {WayTo(one)}");
        }
        catch (Exception exception)
        {
            Print($"stopped: {exception}");
        }

        Print("done");
        Environment.Exit(0);
    }

    private static bool TakesParameter(Type page) => page.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(INavigableWithParameter<>));

    private static INavigationService Navigation => IPlatformApplication.Current!.Services.GetRequiredService<INavigationService>();

    private static async Task VisitAsync(Type page)
    {
        // Printed before the page opens, so a page that takes the app down is the last line.
        Print($"opens {page.Name}");

        // For a sheet the task ends once the sheet has gone.
        var open = (Task)typeof(INavigationService).GetMethods()
            .Single(m => m is { Name: nameof(INavigationService.NavigateToAsync), IsGenericMethodDefinition: true } && m.GetGenericArguments().Length == 1 && m.GetParameters().Length == 0)
            .MakeGenericMethod(page)
            .Invoke(Navigation, null)!;

        await Task.WhenAny(open, Task.Delay(900));
        await Task.Delay(100);
        await LeaveAsync(Remember(page.Name));
    }

    private static async Task VisitLightboxOverSheetAsync()
    {
        Print("opens a lightbox over a sheet");

        _ = Navigation.NavigateToAsync<Pages.Photos.PhotoSheetPage>();
        await Task.Delay(1500);
        Remember("PhotoSheetPage");
        _ = Navigation.NavigateToAsync<Pages.Photos.PhotoViewerPage, Pages.Photos.PhotoSet>(new(Pages.Photos.Photo.Images(), 0));
        await Task.Delay(1200);
        RememberLightbox();
        await Navigation.BackAsync();
        await Task.Delay(600);
        await LeaveAsync(inSheet: true);
    }

    private static async Task LeaveAsync(bool inSheet)
    {
        var close = inSheet ? Navigation.CloseSheetAsync() : Navigation.BackAsync();
        await Task.WhenAny(close, Task.Delay(2000));
        await Task.Delay(100);
    }

    // In methods of their own, so nothing on the stack of the ones that wait keeps the page.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool Remember(string name)
    {
        if (SpineScreen.ShownPages is not [.., var top] || top.Page is Pages.MainPage)
        {
            Print($"  {name} did not open");
            return false;
        }

        Add(top.Page.GetType().Name, top.Page);
        AddRegion(top.Page);
        return top.InSheet;
    }

    // The lightbox over a sheet is in a region of its own, which SpineScreen does not list.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RememberLightbox()
    {
        var overlay = typeof(SpineScreen).Assembly.GetType("Plugin.Maui.Spine.Presentation.LightboxOverlay")!;
        if (overlay.GetProperty("Current")!.GetValue(null) is not { } current)
        {
            Print("  the lightbox did not open");
            return;
        }

        var region = overlay.GetField("_region", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(current)!;
        Add("the lightbox's region", region);
        if (((IVisualTreeElement)region).GetVisualTreeDescendants().OfType<Pages.Photos.PhotoViewerPage>().FirstOrDefault() is { } page)
            Add(nameof(Pages.Photos.PhotoViewerPage), page);
    }

    private static void AddRegion(Element page)
    {
        for (var element = page.Parent; element is not null; element = element.Parent)
            if (element.GetType().Name == "NavigationRegion")
                Add("regions", element);
    }

    private static void Add(string name, object one)
    {
        if (!Opened.TryGetValue(name, out var list))
            Opened[name] = list = [];

        if (!list.Any(known => known.TryGetTarget(out var target) && ReferenceEquals(target, one)))
            list.Add(new(one));
    }

    private static bool IsAlive(WeakReference<object> one) => one.TryGetTarget(out _);

    private static async Task ReportAsync(string when)
    {
        for (var i = 0; i < 5; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(150);
        }

        var alive = Opened.Select(o => (o.Key, Alive: o.Value.Count(IsAlive), o.Value.Count)).Where(o => o.Alive > 0).ToList();
        Print($"{when}: {GC.GetTotalMemory(true) / 1e6:0.0} MB managed, {alive.Sum(a => a.Alive)} of {Opened.Values.Sum(o => o.Count)} still in memory"
            + string.Concat(alive.Select(a => $"\n[Leaks]    {a.Key} {a.Alive} of {a.Count}")));
    }

    // The shortest way from a static field to the object or, on Apple, from an object native code keeps alive.
    private static string WayTo(WeakReference<object> one) =>
        WayTo(one, fromNative: false) ?? WayTo(one, fromNative: true) ?? "nothing managed: a GC handle";

    private static string? WayTo(WeakReference<object> one, bool fromNative)
    {
        if (!one.TryGetTarget(out var target))
            return "nothing, it has gone";

        const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var from = new Dictionary<object, (object? Before, string Field)>(ReferenceEqualityComparer.Instance);
        var queue = new Queue<object>();
        var fieldsOf = new Dictionary<Type, FieldInfo[]>();

        void Reach(object? next, object? before, string field)
        {
            if (next is not (null or string or MemberInfo or Assembly or Pointer or WeakReference<object>) && !next.GetType().IsPrimitive && from.TryAdd(next, (before, field)))
                queue.Enqueue(next);
        }

        static bool CanHold(FieldInfo field) =>
            field.FieldType is { IsPrimitive: false, IsPointer: false, IsByRefLike: false, IsEnum: false };

        if (fromNative)
        {
            foreach (var native in NativePeers().Where(native => !ReferenceEquals(native, target)))
                Reach(native, null, "kept by native code");
        }
        else foreach (var type in AppDomain.CurrentDomain.GetAssemblies().SelectMany(TypesOf).Where(type => !type.ContainsGenericParameters && type != typeof(LeakCheck)))
            foreach (var field in type.GetFields(Declared).Where(field => field.IsStatic && !field.IsLiteral && CanHold(field)))
                try { Reach(field.GetValue(null), null, $"static {type.Name}.{field.Name}"); } catch { }

        while (queue.TryDequeue(out var at))
        {
            if (ReferenceEquals(at, target))
            {
                var way = new Stack<string>();
                for (object? step = at; step is not null; step = from[step].Before)
                    way.Push($"{step.GetType().Name} ({from[step].Field})");

                return string.Join("\n[Leaks]      -> ", way);
            }

            if (at is Array array)
            {
                if (at.GetType().GetElementType() is { IsPrimitive: false, IsPointer: false })
                    foreach (var item in array)
                        Reach(item, at, "[]");

                continue;
            }

            if (!fieldsOf.TryGetValue(at.GetType(), out var fields))
            {
                var found = new List<FieldInfo>();
                for (var type = at.GetType(); type is not null; type = type.BaseType)
                    found.AddRange(type.GetFields(Declared).Where(field => !field.IsStatic && CanHold(field)));

                fieldsOf[at.GetType()] = fields = [.. found];
            }

            foreach (var field in fields)
                try { Reach(field.GetValue(at), at, field.Name); } catch { }
        }

        return null;
    }

    private static IEnumerable<object> NativePeers()
    {
#if IOS || MACCATALYST
        var map = typeof(ObjCRuntime.Runtime).GetField("object_map", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
        if (map is not Dictionary<IntPtr, System.Runtime.InteropServices.GCHandle> peers)
            return [];

        System.Runtime.InteropServices.GCHandle[] handles;
        lock (peers)
            handles = [.. peers.Values];

        return handles.Where(handle => handle.IsAllocated).Select(handle => handle.Target).OfType<object>();
#else
        return [];
#endif
    }

    private static Type[] TypesOf(Assembly assembly)
    {
        try { return assembly.GetTypes(); }
        catch (ReflectionTypeLoadException) { return []; }
    }

    private static void Print(string line) => Console.WriteLine($"[Leaks] {line}");
}
