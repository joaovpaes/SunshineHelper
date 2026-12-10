using WpfApplication = System.Windows.Application;
using System.Windows;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>
/// WPF draws only on a single-threaded apartment thread, and a process holds one <see cref="WpfApplication"/>.
/// Each call runs on its own STA thread; the application (the real theme and control dictionaries of the app)
/// is made once and kept, so every test sees the same resources.
/// </summary>
internal static class Sta
{
    private static readonly Lock _gate = new();
    private static WpfApplication? _app;

    /// <summary>The app's own dictionaries, loaded the way App.xaml does it, with the dark theme last (swapped by the tests).</summary>
    public static WpfApplication EnsureApplication()
    {
        lock (_gate)
        {
            if (_app is not null)
            {
                return _app;
            }

            var app = WpfApplication.Current ?? new WpfApplication { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            string root = "pack://application:,,,/SunshineHelper;component/Themes/";
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(root + "Metrics.xaml") });
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(root + "Controls.xaml") });
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(root + "Colors.Dark.xaml") });
            _app = app;
            return app;
        }
    }

    public static T Run<T>(Func<T> work)
    {
        T result = default!;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = work();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result;
    }
}
