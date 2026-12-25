using System.Windows;
using WpfApplication = System.Windows.Application;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>
/// WPF draws only on a single-threaded apartment thread, and a process holds one <see cref="WpfApplication"/>.
/// Each call runs on its own STA thread; the application (the real theme and control dictionaries of the app)
/// is made once and kept, so every test sees the same resources.
/// </summary>
internal static class Sta
{
    /// <summary>Name of the xunit collection every drawing test joins: they share one <see cref="WpfApplication"/> (and its
    /// theme, which some of them swap), so they must not run at the same time.</summary>
    public const string Collection = "wpf-drawing";

    private static readonly Lock _gate = new();
    private static WpfApplication? _app;
    private static bool _otherTexts;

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
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/SunshineHelper;component/Localization/Strings.en.xaml") });
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(root + "Colors.Dark.xaml") });
            _app = app;
            return app;
        }
    }

    /// <summary>Puts the dark or the light colors in place (the last dictionary of the application).</summary>
    public static void UseTheme(string theme) =>
        EnsureApplication().Resources.MergedDictionaries[^1] = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/SunshineHelper;component/Themes/Colors.{theme}.xaml"),
        };

    /// <summary>The texts of a language (English by default), or the same texts 40% longer (a stand-in for the longest
    /// language: the screens must not cut it). <see cref="Run"/> puts the usual ones back: the next test must not get these.</summary>
    public static void UseTexts(bool longer, string language = "en")
    {
        var app = EnsureApplication();
        var texts = new ResourceDictionary { Source = new Uri($"pack://application:,,,/SunshineHelper;component/Localization/Strings.{language}.xaml") };
        if (longer)
        {
            var stretched = new ResourceDictionary();
            foreach (System.Collections.DictionaryEntry entry in texts)
            {
                stretched[entry.Key] = entry.Value is string { Length: > 0 } text ? text + " " + text[..(int)Math.Ceiling(text.Length * 0.4)] : entry.Value;
            }

            texts = stretched;
        }

        app.Resources.MergedDictionaries[2] = texts;
        _otherTexts = longer || language != "en";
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
            finally
            {
                if (_otherTexts)
                {
                    UseTexts(longer: false);
                }

                // A window makes a Dispatcher for this thread; shutting it down leaves no thread behind for the test run.
                System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.IsBackground = true;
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
