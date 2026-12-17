using Microsoft.Extensions.Logging;
using StashMed.Core.Data;
using StashMed.Core.Services;
using StashMed.Services;

namespace StashMed;

/// <summary>The app's single composition point.</summary>
public static class MauiProgram
{
    /// <summary>Builds the app and registers its services.</summary>
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont(@"OpenSans-Regular.ttf", @"OpenSansRegular");
                fonts.AddFont(@"OpenSans-Semibold.ttf", @"OpenSansSemibold");
            });

        builder.Logging.AddDebug();

        RegisterCoreServices(builder.Services);
        RegisterPages(builder.Services);
        return builder.Build();
    }

    private static void RegisterCoreServices(IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IDatabaseKeyProvider, SecureStorageDatabaseKeyProvider>();
        services.AddSingleton<IOwnerProvider, PreferencesOwnerProvider>();
        services.AddSingleton<IAlertSettingsStore, PreferencesAlertSettingsStore>();

        services.AddSingleton(provider =>
            new StashDatabase(AppPaths.UserDatabase, provider.GetRequiredService<IDatabaseKeyProvider>()));
        services.AddSingleton(_ => new CatalogDatabase(AppPaths.CatalogDatabase));

        services.AddSingleton<StashRepository>();
        services.AddSingleton<ItemRepository>();
        services.AddSingleton<StockRepository>();
        services.AddSingleton<AlertService>();
    }

    private static void RegisterPages(IServiceCollection services)
    {
        services.AddSingleton<AppShell>();
        services.AddTransient<Views.StashesPage>();
        services.AddTransient<Views.AlertsPage>();
        services.AddTransient<Views.SettingsPage>();
    }
}
