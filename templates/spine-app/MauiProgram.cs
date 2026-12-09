using MyApp.Services;
using Plugin.Maui.Spine.Extensions;

namespace MyApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        // UseSpine finds the pages by their attributes and registers every Spine package the app references.
        builder
            .UseMauiApp<App>()
            .UseSpine();

        builder.Services.AddSingleton<NoteStore>();

        return builder.Build();
    }
}
