using AnythingLLM_RAG.Core;
using AnythingLLM_RAG_MAUI.Services;
using AnythingLLM_RAG_MAUI.ViewModels;
using AnythingLLM_RAG_MAUI.Views;
using Microsoft.Extensions.Logging;

namespace AnythingLLM_RAG_MAUI
{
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

            // REGISTRAR SERVICIOS
            // La dirección y la clave de AnythingLLM no van en el código: se escriben en la app
            // (apartado Conexión) y se guardan en el equipo, la clave cifrada.
            builder.Services.AddSingleton<ConexionAjustes>();
            builder.Services.AddSingleton(_ => new AnythingLlmClient());

            // REGISTRAR VIEWMODELS
            builder.Services.AddSingleton<MainViewModel>();

            // REGISTRAR VIEWS
            builder.Services.AddSingleton<MainPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
