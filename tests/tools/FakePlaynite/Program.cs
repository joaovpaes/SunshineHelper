namespace SunshineHelper.FakePlaynite;

// "Playnite.FullscreenApp.exe --shutdown" drops a flag next to the program and ends; any other start
// records itself in started.log and waits for the flag (for at most two minutes), then ends.
internal static class Program
{
    private static int Main(string[] args)
    {
        string folder = AppContext.BaseDirectory;
        string flag = Path.Combine(folder, "shutdown.flag");

        if (args.Contains("--shutdown", StringComparer.Ordinal))
        {
            File.WriteAllText(flag, "x");
            return 0;
        }

        File.AppendAllText(Path.Combine(folder, "started.log"), DateTimeOffset.Now.ToString("O") + Environment.NewLine);
        DateTime limit = DateTime.UtcNow.AddMinutes(2);
        while (DateTime.UtcNow < limit)
        {
            if (File.Exists(flag))
            {
                File.Delete(flag);
                return 0;
            }

            Thread.Sleep(100);
        }

        return 0;
    }
}
