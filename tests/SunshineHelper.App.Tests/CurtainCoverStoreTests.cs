using System.Windows.Media;
using System.Windows.Media.Imaging;
using Shouldly;
using SunshineHelper.App.Services;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Transitions;
using SunshineHelper.Domain.Transitions;
using Xunit;

namespace SunshineHelper.App.Tests;

public sealed class CurtainCoverStoreTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("sh-capas-").FullName;
    private readonly string _cache;
    private readonly CurtainCoverStore _store;

    public CurtainCoverStoreTests()
    {
        _cache = Path.Combine(_folder, "cache", "capas");
        _store = new CurtainCoverStore(_cache, new NullDiagnosticLog(), TimeSpan.FromSeconds(30));
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData("mine.jpg", true)]
    [InlineData("gone.jpg", false)]
    [InlineData(@"..\mine.jpg", false)]
    public void A_card_picture_is_found_only_by_its_name_in_the_cards_folder(string name, bool found)
    {
        string cards = Directory.CreateDirectory(Path.Combine(_folder, "cartoes")).FullName;
        File.WriteAllText(Path.Combine(cards, "mine.jpg"), "picture");
        File.WriteAllText(Path.Combine(_folder, "mine.jpg"), "outside");
        var store = new CurtainCoverStore(_cache, new NullDiagnosticLog(), cards: cards);

        store.CardImage(name).ShouldBe(found ? Path.Combine(cards, "mine.jpg") : null);
    }

    [Fact]
    public void A_cover_is_copied_reduced_and_reused()
    {
        string original = Picture("cover.png", 900, 600);

        CurtainCover first = _store.Pick("Delta", original, 0);
        DateTime written = File.GetLastWriteTimeUtc(first.ImagePath!);
        CurtainCover again = _store.Pick("Delta", original, 0);

        first.Source.ShouldBe(CurtainCoverSource.Playnite);
        using (FileStream stream = File.OpenRead(first.ImagePath!))
        {
            BitmapFrame copy = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            (copy.PixelWidth, copy.PixelHeight).ShouldBe((480, 640));
        }

        again.ShouldBe(first);
        File.GetLastWriteTimeUtc(again.ImagePath!).ShouldBe(written);
        Directory.GetFiles(_cache).Length.ShouldBe(1);
    }

    [Theory]
    [InlineData("")]
    [InlineData(@"Z:\nowhere\cover.png")]
    public void Without_a_cover_or_a_running_game_the_card_is_generated(string path) =>
        _store.Pick("Delta", path, 0).ShouldBe(CurtainCover.Generated);

    [Fact]
    public void A_file_that_is_not_a_picture_is_only_a_missing_picture()
    {
        string broken = Path.Combine(_folder, "broken.png");
        File.WriteAllText(broken, "not a picture");

        _store.Pick("Delta", broken, 0).ShouldBe(CurtainCover.Generated);
    }

    [Fact]
    public void A_running_program_gives_its_icon_which_stays_for_next_time()
    {
        // cmd.exe carries an icon and starts anywhere; it waits for input until the test ends it.
        using var program = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"))
        {
            RedirectStandardInput = true,
            CreateNoWindow = true,
        })!;
        try
        {
            CurtainCover running = _store.Pick("Delta", string.Empty, program.Id);
            CurtainCover later = _store.Pick("Delta", string.Empty, 0);

            running.Source.ShouldBe(CurtainCoverSource.Icon);
            later.ShouldBe(running);
        }
        finally
        {
            program.Kill();
        }
    }

    private string Picture(string name, int width, int height)
    {
        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, new byte[width * height * 4], width * 4);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        string path = Path.Combine(_folder, name);
        using FileStream stream = File.Create(path);
        encoder.Save(stream);
        return path;
    }
}
