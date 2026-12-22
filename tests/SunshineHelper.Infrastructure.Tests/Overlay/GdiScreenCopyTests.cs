using System.Runtime.InteropServices;
using Shouldly;
using SunshineHelper.Infrastructure.Overlay;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Overlay;

/// <summary>PV2 (D-OVERLAY-PAUSA-QUADROS): a cópia da tela chega inteira a quem a usa, uma vez, e a exceção de quem usa
/// não deixa nada preso (o finally libera tudo).</summary>
public class GdiScreenCopyTests
{
    [Fact]
    public void Copia_a_tela_num_bitmap_do_tamanho_dela()
    {
        int calls = 0;
        nint seen = 0;

        string? size = GdiScreenCopy.Copy((bitmap, width, height) =>
        {
            calls++;
            seen = bitmap;
            return width + "x" + height;
        });

        size.ShouldNotBeNull();
        calls.ShouldBe(1);
        seen.ShouldNotBe(0);
        size.ShouldNotStartWith("0x");
    }

    [Fact]
    public void Copia_em_pixels_reais_e_devolve_a_escala_da_thread()
    {
        // D-OVERLAY-FOTO-ZOOM: during the copy the thread sees the real pixels; after it, the scale of before.
        nint before = GetThreadDpiAwarenessContext();

        int? inside = GdiScreenCopy.Copy<object>((_, _, _) => GetAwarenessFromDpiAwarenessContext(GetThreadDpiAwarenessContext())) as int?;

        inside.ShouldBe(PerMonitorAware);
        AreDpiAwarenessContextsEqual(before, GetThreadDpiAwarenessContext()).ShouldBeTrue();
    }

    private const int PerMonitorAware = 2;

    [DllImport("user32.dll")]
    private static extern nint GetThreadDpiAwarenessContext();

    [DllImport("user32.dll")]
    private static extern int GetAwarenessFromDpiAwarenessContext(nint context);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AreDpiAwarenessContextsEqual(nint first, nint second);

    [Fact]
    public void Erro_de_quem_usa_a_copia_sobe_e_a_proxima_copia_funciona()
    {
        Should.Throw<InvalidOperationException>(() => GdiScreenCopy.Copy<string>((_, _, _) => throw new InvalidOperationException("teste")));

        GdiScreenCopy.Copy((_, width, _) => width.ToString(System.Globalization.CultureInfo.InvariantCulture)).ShouldNotBeNull();
    }

    [Fact]
    public void Sem_quem_use_a_copia_recusa_na_hora() =>
        // null! de propósito: o teste confere a recusa de um nulo que o compilador não deixaria passar.
        Should.Throw<ArgumentNullException>(() => GdiScreenCopy.Copy<string>(null!));
}
