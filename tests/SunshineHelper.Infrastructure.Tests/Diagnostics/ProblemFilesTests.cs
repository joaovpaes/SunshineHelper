using System.IO.Compression;
using Shouldly;
using SunshineHelper.Infrastructure.Diagnostics;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Diagnostics;

public class ProblemFilesTests
{
    [Fact]
    public void PngEncoder_faz_um_png_que_volta_com_as_mesmas_cores()
    {
        // 2x2: red, green / blue, white (BGRA).
        byte[] bgra =
        [
            0, 0, 255, 255, 0, 255, 0, 255,
            255, 0, 0, 255, 255, 255, 255, 255,
        ];

        byte[] png = PngEncoder.Encode(2, 2, bgra);

        png[..8].ShouldBe(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4)).ShouldBe(2);
        System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4)).ShouldBe(2);

        int dataLength = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(33, 4));
        using var zlib = new ZLibStream(new MemoryStream(png, 41, dataLength), CompressionMode.Decompress);
        using var rows = new MemoryStream();
        zlib.CopyTo(rows);
        rows.ToArray().ShouldBe(new byte[] { 0, 255, 0, 0, 0, 255, 0, 0, 0, 0, 255, 255, 255, 255 });
    }

    [Fact]
    public void PngEncoder_recusa_tamanho_que_nao_bate_com_os_pixels()
    {
        Should.Throw<ArgumentException>(() => PngEncoder.Encode(2, 2, new byte[4]));
    }

    [Fact]
    public void Store_guarda_log_tela_e_linha_e_mantem_so_as_ultimas_pastas()
    {
        string root = Directory.CreateTempSubdirectory("sh-t3-").FullName;
        try
        {
            string appLog = Path.Combine(root, "app.log");
            File.WriteAllText(appLog, "linha 1\nlinha 2\n");
            var store = new FileProblemStore(Path.Combine(root, "problemas"), appLog, () => [1, 2, 3]);

            store.ReadAppLogLines().ShouldBe(["linha 1", "linha 2"]);

            for (int i = 0; i < FileProblemStore.MaxFolders + 3; i++)
            {
                string name = $"problema-20261207-1200{i:00}";
                store.SaveLog(name, "texto").ShouldBeTrue();
                store.SaveScreenshot(name).ShouldBeTrue();
                store.AppendLine("linha " + i);
            }

            string folder = Path.Combine(root, "problemas");
            Directory.GetDirectories(folder, "problema-*").Length.ShouldBe(FileProblemStore.MaxFolders);
            File.Exists(Path.Combine(folder, $"problema-20261207-1200{FileProblemStore.MaxFolders + 2:00}", "screen.png")).ShouldBeTrue();
            Directory.Exists(Path.Combine(folder, "problema-20261207-120000")).ShouldBeFalse();
            File.ReadAllLines(Path.Combine(folder, "problemas.log")).Length.ShouldBe(FileProblemStore.MaxFolders + 3);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Store_sem_captura_diz_que_nao_guardou_a_tela()
    {
        string root = Directory.CreateTempSubdirectory("sh-t3-").FullName;
        try
        {
            var store = new FileProblemStore(Path.Combine(root, "problemas"), Path.Combine(root, "app.log"), () => null);

            store.SaveLog("problema-1", "x").ShouldBeTrue();
            store.SaveScreenshot("problema-1").ShouldBeFalse();
            store.ReadAppLogLines().ShouldBeNull();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
