using CommunityToolkit.Maui;
using MauiIcons.SegoeFluent;

namespace MelonLoader.Installer.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseSegoeFluentMauiIcons()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("Inter-Regular.ttf", "InterRegular");
                fonts.AddFont("Inter-SemiBold.ttf", "InterSemiBold");
            });

#if ANDROID
        // MAUI casts an unset (NaN) minimum size to int. Some CPUs turn that into int.MaxValue, which makes every view huge
        Microsoft.Maui.Handlers.ViewHandler.ViewMapper.AppendToMapping(nameof(IView.MinimumHeight), (handler, view) =>
        {
            if (double.IsNaN(view.MinimumHeight))
                (handler.PlatformView as Android.Views.View)?.SetMinimumHeight(0);
        });
        Microsoft.Maui.Handlers.ViewHandler.ViewMapper.AppendToMapping(nameof(IView.MinimumWidth), (handler, view) =>
        {
            if (double.IsNaN(view.MinimumWidth))
                (handler.PlatformView as Android.Views.View)?.SetMinimumWidth(0);
        });
#endif

#if WINDOWS
        // WinUI reserves 120px for a CheckBox label MAUI never shows
        Microsoft.Maui.Handlers.CheckBoxHandler.Mapper.AppendToMapping("NoLabelSpace", (handler, _) =>
        {
            handler.PlatformView.MinWidth = 0;
            handler.PlatformView.Padding = new Microsoft.UI.Xaml.Thickness(0);
        });
#endif

        // Tabs are declared in AppShell.xaml; the patching console is pushed directly by PatchCoordinator.
        return builder.Build();
    }
}
