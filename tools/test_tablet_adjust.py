# -*- coding: utf-8 -*-
"""D-E2E-RESOLUCOES: no teste do tablet, os casos 06, 07 e 08 escolhem cada resolução, HDR e limite de quadros pelo valor. As
funções de verdade do teste mexem numa aba Ajustar falsa, que anda como a do app (AdjustModel.cs)."""
import json, re, unittest

from tablet_ps import SHELL, TOOLS, rodar

CINCO = ["1280x720", "1600x900", "1920x1080", "2560x1440", "3840x2160"]
TABLET = "2000x1200"   # a tela do PC não aceita
TELA = ["640x480", "800x600", *CINCO, "1280x1440", "1920x1200", "7680x4320"]
QUADROS = ["", "0", "30", "40", "45", "60", "90", "120", "144"]
PERFIL = ["2560x1440", "False", "90"]
ANTES = ["2560x1440", False, 171]   # o PC antes da transmissão

# $app: o que a aba oferece (lists), o que o Windows diz que a tela aceita (offered), o que o driver aceita mesmo (takes),
# como a sessão começa (start), quando o app avisa (warns: refused, never ou always) e em que resolução o overlay fecha sozinho
# (closes).
ABA = r"""
Get-ToolFunction 'Format-PcState', 'Format-Size', 'Get-Wanted', 'Get-Asked', 'Get-OverlayValues', 'Get-TestValues', 'Test-Change', 'Test-Applied',
    'Test-AdjustOneByOne', 'Test-AdjustTogether', 'Test-SaveToProfile', 'Invoke-QuitByMenu', 'Test-QuitFromInside' |
    ForEach-Object { . ([scriptblock]::Create($_)) }
$app = 'APP' | ConvertFrom-Json
$settings = $app.settings; $baseline = [pscustomobject]@{ Resolution = $app.before[0]; Hdr = $app.before[1]; Fps = $app.before[2] }
$script:now = [string[]]$app.start; $script:pick = $script:now.Clone(); $script:row = 0; $script:asking = $false; $script:saved = "$($script:now)"; $script:open = $false
$script:pc = $baseline; $script:log = ''; $script:changes = @(); $script:checks = @()

function Press([string]$Buttons, [int]$Times = 1) {
    for ($i = 0; $script:open -and $i -lt $Times; $i++) {
        switch ($Buttons) {
            'up' { $script:row = [Math]::Max($script:row - 1, 0) }
            'down' { $script:row = [Math]::Min($script:row + 1, 4) }   # two more rows under the three
            'y' { $script:pick = [string[]]$app.start }
            'x' { $script:asking = $true }
            'a' { if ($script:asking) { $script:asking = $false; $script:saved = "$($script:now)" } else { Send-Picked } }
            { $_ -in 'left', 'right' } {
                if ($script:row -gt 2) { break }
                $list = @($app.lists[$script:row])
                $to = [array]::IndexOf($list, $script:pick[$script:row]) + $(if ($Buttons -eq 'right') { 1 } else { -1 })
                if ($to -ge 0 -and $to -lt $list.Count) { $script:pick[$script:row] = $list[$to] }
            }
        }
    }
}
function Send-Picked {
    if ("$($script:pick)" -eq "$($script:now)") { return }   # nothing picked: A does nothing
    $script:now = $script:pick.Clone()
    $size, $hdr, $fps = $script:now
    if (-not $size) { $size = $baseline.Resolution }
    $refused = $app.takes -notcontains $size
    $script:pc = [pscustomobject]@{
        Resolution = $(if ($refused) { $baseline.Resolution } else { $size })
        Hdr = $(if ($hdr) { $hdr -eq 'True' } else { $baseline.Hdr }); Fps = $(if ($fps) { [int]$fps } else { $baseline.Fps })
    }
    $warns = $app.warns -eq 'always' -or ($refused -and $app.warns -eq 'refused')
    $script:log += "change module 'session-taskbar': Changed`noverlay: change: done$(if ($warns) { ' with warnings' }), profile 'x'$(if ($refused) { ': DISP_CHANGE_BADMODE' })`n"
    if ($size -eq $app.closes) { $script:log += "overlay: closed`n"; $script:open = $false }
    $script:changes += @{ asked = $script:now; pc = @($script:pc.Resolution, $script:pc.Hdr, $script:pc.Fps) }
}
function Get-Session {
    $w, $h = $script:now[0] -split 'x'
    [pscustomobject]@{ client = $app.client; active = [pscustomobject]@{ environment = [pscustomobject]@{
                resolution = $(if ($h) { [pscustomobject]@{ width = [int]$w; height = [int]$h } })
                hdr = $(if ($script:now[1]) { $script:now[1] -eq 'True' }); fpsLimit = $(if ($script:now[2]) { [int]$script:now[2] }) } } }
}
function Get-ScreenModes { $app.offered }
function Get-PcState { $script:pc }
function Get-TabletProfileKey { $script:saved }
function Get-LogMark { $script:log.Length }
function Get-LogSince([int]$Mark) { $script:log.Substring($Mark) }
function Open-Tab { $script:open = $true; $script:row = 0; $script:pick = $script:now.Clone() }
function Wait-Until([scriptblock]$Condition) { [bool](& $Condition) }
function Test-QuitMenu { $true }
function Check([string]$Name, [bool]$Ok, [string]$Detail = '') { $script:checks += "$(if ($Ok) { 'PASS' } else { 'FAIL' }) $Name | $Detail" }
function Note([string]$Text) { $script:checks += "VER $Text" }
foreach ($name in 'Close-Tab', 'Start-Sleep', 'Keep-Shot') { Set-Item "function:$name" { } }
$answer = & { ACTION }
ConvertTo-Json -Depth 5 @{ changes = $script:changes; checks = $script:checks; saved = $script:saved; answer = $answer }
"""


def maior_primeiro(tamanhos):
    return sorted(set(tamanhos), key=lambda t: [int(n) for n in t.split("x")], reverse=True)


def aba(acao, **muda):
    """Roda $acao na aba falsa; $muda troca partes dela (veja ABA)."""
    app = {"lists": [["", *maior_primeiro([t for t in TELA if t != "640x480"] + [TABLET])], ["", "True", "False"], QUADROS],
           "offered": TELA, "takes": TELA, "start": PERFIL, "before": ANTES, "warns": "refused",
           "client": {"width": 2000, "height": 1200, "fps": 120}, "settings": {"profiles": []}, **muda}
    codigo = ABA
    for de, para in (("APP", json.dumps(app)), ("ACTION", acao)):
        codigo = codigo.replace(de, para)
    return json.loads(rodar(codigo))


def pedidos(mudancas, linha, comeco=PERFIL):
    """Os valores que uma linha (0 resolução, 1 HDR, 2 quadros) recebeu, na ordem; só as trocas."""
    todos = [comeco[linha]] + [m["asked"][linha] for m in mudancas]
    return [novo for velho, novo in zip(todos, todos[1:]) if novo != velho]


def com(veredito, dados):
    return [c[len(veredito) + 1:] for c in dados["checks"] if c.startswith(veredito + " ")]


@unittest.skipUnless(SHELL, "sem PowerShell")
class UmDeCadaVez(unittest.TestCase):
    def test_cinco_resolucoes_a_do_tablet_e_quatro_limites(self):
        d = aba("Test-AdjustOneByOne")
        *trocas, volta = d["changes"]
        self.assertEqual(com("FAIL", d), [])
        self.assertEqual(pedidos(trocas, 0), CINCO + [TABLET])
        self.assertEqual(pedidos(trocas, 1), ["True", "False"])
        self.assertEqual(pedidos(trocas, 2), ["30", "60", "90", "120"])
        antes = PERFIL
        for troca in trocas:
            self.assertEqual(sum(a != b for a, b in zip(antes, troca["asked"])), 1, f"uma linha por vez: {troca}")
            antes = troca["asked"]
        self.assertEqual(volta["asked"], PERFIL)

    def test_o_pc_passa_de_verdade_por_cada_resolucao(self):
        """A 2560x1440 é a do PC: só é uma troca se a anterior for outra. Recusada a do tablet, a tela volta a ela."""
        telas = [ANTES[0]] + [m["pc"][0] for m in aba("Test-AdjustOneByOne")["changes"]]
        self.assertEqual([b for a, b in zip(telas, telas[1:]) if a != b], CINCO + ["2560x1440"])

    def test_perfil_que_ja_comeca_nos_primeiros_valores(self):
        d = aba("Test-AdjustOneByOne", start=["1280x720", "True", "30"])
        self.assertEqual(com("FAIL", d), [])
        self.assertEqual(sorted(pedidos(d["changes"][:-1], 0, ["1280x720"])), sorted(CINCO + [TABLET]))
        self.assertEqual(sorted(pedidos(d["changes"][:-1], 2, [0, 0, "30"])), ["120", "30", "60", "90"])

    def test_tela_que_aceita_a_do_tablet_diz_que_o_aviso_nao_foi_provado(self):
        d = aba("Test-AdjustOneByOne", offered=TELA + [TABLET], takes=TELA + [TABLET])
        self.assertEqual((com("FAIL", d), len(com("VER", d))), ([], 1))

    def test_tela_sem_4k_anota_e_segue(self):
        sem = [t for t in TELA if t != "3840x2160"]
        d = aba("Test-AdjustOneByOne", offered=sem, takes=sem, lists=[["", *maior_primeiro(sem[1:] + [TABLET])], ["", "True", "False"], QUADROS])
        self.assertEqual((com("FAIL", d), len(com("VER", d))), ([], 1))
        self.assertEqual(pedidos(d["changes"][:-1], 0), CINCO[:4] + [TABLET])


@unittest.skipUnless(SHELL, "sem PowerShell")
class OsTresDeUmaVez(unittest.TestCase):
    def test_cada_a_muda_as_tres_linhas(self):
        d = aba("Test-AdjustTogether")
        *trocas, volta = d["changes"]
        self.assertEqual((com("FAIL", d), len(trocas), volta["asked"]), ([], 6, PERFIL))
        self.assertEqual(pedidos(trocas, 0), CINCO + [TABLET])
        self.assertEqual(set(pedidos(trocas, 1)), {"", "True", "False"})
        self.assertEqual(pedidos(trocas, 2), ["30", "60", "90", "120", "30", "60"])
        # Recusada a resolução, o HDR e os quadros da mesma troca valem.
        self.assertEqual(trocas[-1]["pc"], ["2560x1440", False, 60])


@unittest.skipUnless(SHELL, "sem PowerShell")
class OQueReprova(unittest.TestCase):
    def test_recusa_sem_aviso(self):
        d = aba("Test-AdjustOneByOne", warns="never")
        self.assertTrue(com("FAIL", d))
        self.assertTrue(all(TABLET in f or "FPS 120" in f for f in com("FAIL", d)), com("FAIL", d))

    def test_aviso_sem_recusa(self):
        self.assertTrue(any(f.startswith("1280x720") for f in com("FAIL", aba("Test-AdjustOneByOne", warns="always"))))

    def test_recusa_de_uma_que_o_windows_diz_que_a_tela_aceita(self):
        falhas = com("FAIL", aba("Test-AdjustOneByOne", takes=[t for t in TELA if t != "1600x900"]))
        self.assertTrue(any(f.startswith("1600x900") for f in falhas), falhas)

    def test_overlay_que_fecha_sozinho_e_os_outros_valores_seguem(self):
        d = aba("Test-AdjustOneByOne", closes="1600x900")
        # As duas trocas feitas nessa resolução: ela mesma e o HDR logo depois.
        self.assertEqual([f.split(":")[0] for f in com("FAIL", d)], ["1600x900", "HDR True"])
        self.assertEqual(pedidos(d["changes"][:-1], 0), CINCO + [TABLET])

    def test_lista_do_overlay_diferente_da_que_o_roteiro_monta(self):
        """Uma linha a mais no overlay: o roteiro para no valor errado, e diz isso em vez de aprovar."""
        listas = [["", *maior_primeiro(TELA[1:] + [TABLET, "2048x1152"])], ["", "True", "False"], QUADROS]
        d = aba("Test-AdjustOneByOne", lists=listas)
        self.assertTrue(any(f.startswith("1280x720 | the session asks for 1280x1440") for f in com("FAIL", d)), d["checks"])
        self.assertFalse(any(p.startswith("1280x720 |") for p in com("PASS", d)))


@unittest.skipUnless(SHELL, "sem PowerShell")
class ListaDoOverlay(unittest.TestCase):
    def test_como_no_codigo_do_app(self):
        fonte = TOOLS.parent / "src"
        modelo = (fonte / "SunshineHelper.Application/Overlay/AdjustModel.cs").read_text(encoding="utf-8-sig")
        tela = (fonte / "SunshineHelper.Infrastructure/Display/WindowsScreenResolutions.cs").read_text(encoding="utf-8-sig")
        passos = [int(n) for n in re.search(r"_fpsSteps = \[([\d, ]+)\]", modelo).group(1).split(",")]
        largura, altura = (int(re.search(rf"{nome} = (\d+)", tela).group(1)) for nome in ("MinWidth", "MinHeight"))
        menor = f"{largura}x{altura}"
        perfis = {"profiles": [
            {"display": {"resolution": {"mode": "fixed", "fixedValue": {"width": 3000, "height": 1500}}, "fpsLimit": {"mode": "fixed", "fixedValue": 75}}},
            {"display": {"resolution": {"mode": "leave", "fixedValue": {"width": 1111, "height": 999}}, "fpsLimit": {"mode": "followClient", "fixedValue": 33}}}]}
        d = aba("Get-OverlayValues", settings=perfis, client={"width": 2000, "height": 1200, "fps": 100}, start=["1920x1080", "", "0"],
                offered=[f"{largura - 1}x{altura}", f"{largura}x{altura - 1}", menor, "3840x2160", "1920x1200", "1920x1080"])["answer"]
        self.assertEqual(d["Resolution"], ["", "3840x2160", "3000x1500", TABLET, "1920x1200", "1920x1080", menor])
        self.assertEqual(d["Hdr"], ["", "True", "False"])
        self.assertEqual(d["Fps"], ["", "0", *(str(n) for n in sorted([*passos, 75, 100]))])


@unittest.skipUnless(SHELL, "sem PowerShell")
class OutrosCasosQueUsamAAba(unittest.TestCase):
    def test_salvar_no_perfil_devolve_o_que_havia(self):
        d = aba("Test-SaveToProfile")
        self.assertEqual((com("FAIL", d), len(d["changes"]), d["saved"]), ([], 2, " ".join(PERFIL)))

    def test_hdr_mexido_antes_de_sair_do_jogo_volta(self):
        d = aba("""Invoke-QuitByMenu 'JR6' ('{"bar":[],"press":[],"confirm":[]}' | ConvertFrom-Json)""")
        self.assertEqual((com("FAIL", d), pedidos(d["changes"], 1)), ([], ["True", "False"]))

    def test_jogo_que_nao_obedece_o_fechar_so_vira_nota_se_nao_for_o_de_administrador(self):
        """O João conferiu à mão a saída por dentro do JR2, o jogo de administrador (2026-12-22)."""
        d = aba("""$jrMap = '{"JR2":{},"JR4":{}}' | ConvertFrom-Json
            function Watch-Screen([string]$Name, [scriptblock]$Body) { & $Body | Out-Null }
            function Get-Process { [pscustomobject]@{ MainWindowHandle = 1 } | Add-Member ScriptMethod CloseMainWindow { } -PassThru }
            function Wait-Until { $false }
            Test-QuitFromInside 'JR2' 'probe'; Test-QuitFromInside 'JR4' 'probe'""")
        self.assertEqual([n[:4] for n in com("VER", d)], ["JR4:"])
        self.assertEqual(com("FAIL", d), [])


FOTO = "overlay: the resolution changed with the game frozen: the picture of the game stays"
PRETO = "overlay: the resolution changed with the game frozen: covering what is behind the overlay"


@unittest.skipUnless(SHELL, "sem PowerShell")
class FotoDoJogo(unittest.TestCase):
    """FL2: o que o app.log diz sobre a imagem do jogo congelado, numa troca de resolução."""

    def conferir(self, *linhas):
        log = "`n".join(["antes: " + PRETO, *linhas])   # a primeira linha é de antes do caso
        return rodar("""
Get-ToolFunction 'Test-PictureStays' | ForEach-Object { . ([scriptblock]::Create($_)) }
$log = "LOG"
function Get-LogSince([int]$Mark) { $log.Substring($Mark) }
function Check([string]$Name, [bool]$Ok, [string]$Detail = '') { $Ok }
Test-PictureStays $log.IndexOf("`n")
""".replace("LOG", log + "`n"))

    def test_a_foto_fica_em_todas_as_trocas(self):
        self.assertEqual(self.conferir(FOTO, FOTO), "True")

    def test_uma_troca_com_fundo_preto_reprova(self):
        self.assertEqual(self.conferir(FOTO, PRETO), "False")

    def test_nenhuma_troca_com_o_jogo_congelado_reprova(self):
        self.assertEqual(self.conferir("overlay: change: done, profile 'x'"), "False")


if __name__ == "__main__":
    unittest.main()
