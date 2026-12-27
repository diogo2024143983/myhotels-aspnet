using Microsoft.Extensions.Logging;
using MyHotels.Maui.Sessao;
using MyHotels.RCLAPI;
using MyHotels.RCLAPI.Services;

namespace MyHotels.Maui;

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
            });

        builder.Services.AddMauiBlazorWebView();

        // Mesmos serviços do frontend Web (registo comum em MyHotels.RCLAPI).
        builder.Services.AddMyHotelsFrontend(AppConfig.ApiBaseUrl);

        // Sessão do Cliente no MAUI: tokens no SecureStorage do sistema operativo.
        builder.Services.AddScoped<ISessaoArmazenamento, SessaoMauiArmazenamento>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
