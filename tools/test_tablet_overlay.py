# -*- coding: utf-8 -*-
"""O overlay no teste do tablet: as linhas da aba Atalhos e a fluidez da animação (FL1)."""
import json, re, unittest

from tablet_ps import SHELL, TOOLS, rodar


@unittest.skipUnless(SHELL, "sem PowerShell")
class LinhasDosAtalhos(unittest.TestCase):
    """D-E2E-ATALHO-LINHA: a linha apertada na aba Atalhos é a da ordem de fábrica do app."""

    def test_as_linhas_do_caso_10b_sao_as_do_app(self):
        app = (TOOLS.parent / "src/SunshineHelper.Domain/Settings/ShortcutsSettings.cs").read_text(encoding="utf-8-sig")
        ordem = re.findall(r'new KeyShortcut \{ Id = "(\w+)"', app)
        d = json.loads(rodar(ATALHOS))
        self.assertEqual(d, [ordem.index("desktop"), ordem.index("switchWindow")])


@unittest.skipUnless(SHELL, "sem PowerShell")
class InterruptorComoOAppLe(unittest.TestCase):
    """PV0: o arquivo só tem as chaves que a pessoa mudou. A que ele não menciona vale ligada, e o teste não pode pular o caso dela."""

    def test_so_a_chave_desligada_no_arquivo_vale_desligada(self):
        for arquivo, linha in (('{}', 2), ('{"features":{"flags":{}}}', 2), ('{"features":{"flags":{"overlay.desktopMode":true}}}', 2),
                               ('{"features":{"flags":{"overlay.desktopMode":false}}}', 1)):
            with self.subTest(arquivo):
                self.assertEqual(rodar(INTERRUPTOR.replace("ARQUIVO", arquivo)), f"{linha == 2} {linha}")


INTERRUPTOR = r"""
Get-ToolFunction 'Test-FeatureOn', 'Get-ProblemRow' | ForEach-Object { . ([scriptblock]::Create($_)) }
$settings = 'ARQUIVO' | ConvertFrom-Json
"$(Test-FeatureOn 'overlay.desktopMode') $(Get-ProblemRow 1)"
"""


# Test-Shortcuts de verdade, com o RTSS aberto: quantos "para baixo" antes de cada A.
ATALHOS = r"""
Get-ToolFunction 'Test-Shortcuts' |
    ForEach-Object { . ([scriptblock]::Create($_)) }
$script:down = 0; $script:rows = @()
function Get-Process { 'RTSS' }
function Open-Tab { $script:down = 0 }
function Press([string]$Buttons, [int]$Times = 1) { if ($Buttons -eq 'down') { $script:down += $Times } else { $script:rows += $script:down } }
function Wait-Until { $true }
function Check { }
function Get-LogMark { 0 }
function Get-ForegroundName { 'probe' }
function Start-Sleep { }
Test-Shortcuts
ConvertTo-Json $script:rows
"""


FLUIDEZ = r"""
Get-ToolFunction 'Get-SlideRates', 'Test-OverlayUncapped' |
    ForEach-Object { . ([scriptblock]::Create($_)) }
$rates = @(RATES); $script:at = 0; $script:log = ''; $script:fps = 'START'; $script:checks = @(); $script:back = $false
function Write-Slide([string]$Way) {
    if ($script:at -lt $rates.Count) {
        $script:log += "2026-01-02 10:00:00.000 [INFO] overlay#2006: slide ${Way}: 49 frames in 589 ms ($($rates[$script:at]) per second), longest gap 27 ms; asked for 180 per second`n"
        $script:at++
    }
}
function Get-LogMark { $script:log.Length }
function Get-LogSince([int]$Mark) { $script:log.Substring($Mark) }
function Get-Asked { @{ Fps = $script:fps } }
function Test-Change([hashtable]$Want) { $script:fps = $Want.Fps }
function Open-Tab([int]$Index) { }
function Close-Tab { }
function Open-Overlay { Write-Slide 'in' }
function Close-Overlay { Write-Slide 'out' }
function Press([string]$Buttons) { if ($Buttons -eq 'y') { $script:back = $true } }
function Start-Sleep { }
function Wait-Until([scriptblock]$Condition, [int]$Seconds) { & $Condition }
function Check([string]$Name, [bool]$Ok, [string]$Detail) { $script:checks += $Ok }
Test-OverlayUncapped
"$($script:checks -join ' ') back=$($script:back)"
"""


@unittest.skipUnless(SHELL, "sem PowerShell")
class OverlaySemFreio(unittest.TestCase):
    """FL1: com o limite do jogo em 60, o overlay anima acima de 100 quadros por segundo."""
    def julgar(self, quadros, comeco="90"):
        return rodar(FLUIDEZ.replace("RATES", ", ".join(map(str, quadros))).replace("START", comeco))

    def test_solto_passa_mesmo_com_um_tranco_do_playnite(self):
        self.assertEqual(self.julgar([158, 160, 40, 171, 150, 162, 139, 155, 160, 149]), "True True True back=True")

    def test_preso_pelo_rtss_reprova(self):
        self.assertEqual(self.julgar([60, 62, 61, 65, 60, 59, 62, 60, 61, 64], "60"), "True True False back=True")

    def test_sem_medida_no_log_reprova(self):
        self.assertEqual(self.julgar([]), "True False False back=True")
        self.assertEqual(self.julgar([160]), "True False True back=True")


if __name__ == "__main__":
    unittest.main()
