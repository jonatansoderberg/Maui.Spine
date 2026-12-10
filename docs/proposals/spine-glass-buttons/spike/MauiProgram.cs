using Microsoft.Extensions.Logging;
using Plugin.Maui.Spine.Svg;

namespace GlassSpike;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			})
			.UseSpineEmbeddedSvgImages(typeof(SvgImageSource).Assembly);

		Glass.Register();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
