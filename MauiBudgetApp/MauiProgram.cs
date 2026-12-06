using BudgetApp.Shared.Services;
using MauiBudgetApp.Data;
using MauiBudgetApp.Services;
using Microsoft.Extensions.Logging;

namespace MauiBudgetApp;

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
            });

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        builder.Services.AddSingleton<IPayItemRepository, SqlitePayItemRepository>();
        builder.Services.AddSingleton<ISnapshotRepository, SqliteSnapshotRepository>();
        builder.Services.AddSingleton<ISettingsService, MauiSettingsService>();
        builder.Services.AddSingleton<PayItemService>();

        return builder.Build();
    }
}
