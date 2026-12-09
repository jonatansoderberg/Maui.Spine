using System.Runtime.CompilerServices;
using Plugin.Maui.Spine.Core;

// These types moved to Plugin.Maui.Spine.Core, so the controls that need nothing else come without
// the main package. An assembly compiled against their old home resolves them through these.
[assembly: TypeForwardedTo(typeof(SpineTheme))]
[assembly: TypeForwardedTo(typeof(SpineAccent))]
[assembly: TypeForwardedTo(typeof(SpineStyleOptions<>))]
[assembly: TypeForwardedTo(typeof(ReducedMotion))]
[assembly: TypeForwardedTo(typeof(PlatformValue))]
[assembly: TypeForwardedTo(typeof(OsPlatformBuilder<>))]
[assembly: TypeForwardedTo(typeof(IdiomPlatformBuilder<>))]

// Internal, but the Charts and DataGrid assemblies of an earlier release reach it through InternalsVisibleTo.
#if IOS || MACCATALYST
[assembly: TypeForwardedTo(typeof(NativeViews))]
#endif
