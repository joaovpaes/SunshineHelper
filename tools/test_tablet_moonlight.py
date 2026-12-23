# -*- coding: utf-8 -*-
"""A lista de apps do PC no Moonlight (Open-AppList do tablet_adb.ps1), com um Moonlight falso. Enquanto ele ainda procura o PC, um
toque abre o menu de um PC desligado, por cima da lista, em vez dos apps: uma rodada acabou aí em 2026-12-23."""
import json, unittest

from test_tablet_results import SHELL, TOOLS, rodar

# O Moonlight falso: abre os apps a partir do toque de número "found" (0: nunca); até lá, abre o menu ou nada ("menu").
FALSO = r"""
$tree = [Management.Automation.Language.Parser]::ParseFile("TOOLS/tablet_adb.ps1", [ref]$null, [ref]$null)
$tree.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Open-AppList' }, $true) |
    ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
$fake = 'APP' | ConvertFrom-Json
$script:screen = $fake.screen; $script:over = $false; $script:taps = 0; $script:backs = 0; $said = 'opened'
function Get-MoonlightScreen { $script:screen }
function Wait-MoonlightScreen([string]$Pattern) { $script:screen -match $Pattern }
function Invoke-Shell([string]$Command) {
    if ($Command -like 'monkey*') { $script:screen = 'PcView' }
    if ($Command -like '*KEYCODE_BACK') { $script:backs++; if ($script:over) { $script:over = $false } else { $script:screen = '' } }
}
function Find-UiNode([string]$Pattern) {
    $node = @{ PcView = "$env:COMPUTERNAME|com.limelight:id/grid_text"; AppView = '|com.limelight:id/grid_image' }[$script:screen]
    if (-not $script:over -and $node -match $Pattern) { @{ Text = $node } }
}
function Invoke-TapNode($Node) {
    $script:taps++
    if ($fake.found -and $script:taps -ge $fake.found) { $script:screen = 'AppView' } else { $script:over = $fake.menu }
}
function Start-Sleep { }
$moonlight = 'com.limelight'
try { Open-AppList } catch { $said = $_.Exception.Message }
ConvertTo-Json @{ said = $said; taps = $script:taps; backs = $script:backs; screen = $script:screen; menu = [bool]$script:over }
"""


def abrir(**muda):
    fake = {"screen": "", "found": 1, "menu": True, **muda}
    return json.loads(rodar(FALSO.replace("TOOLS", str(TOOLS)).replace("APP", json.dumps(fake))))


@unittest.skipUnless(SHELL, "sem PowerShell")
class ListaDeApps(unittest.TestCase):
    def test_pc_ja_achado_abre_com_um_toque(self):
        self.assertEqual(abrir(), {"said": "opened", "taps": 1, "backs": 0, "screen": "AppView", "menu": False})

    def test_pc_ainda_procurado_fecha_o_menu_e_toca_de_novo(self):
        d = abrir(found=2)
        self.assertEqual((d["said"], d["taps"], d["backs"]), ("opened", 2, 1))

    def test_toque_perdido_sem_menu_nao_aperta_voltar(self):
        """Sem menu, o Voltar sairia do Moonlight."""
        d = abrir(found=3, menu=False)
        self.assertEqual((d["said"], d["taps"], d["backs"]), ("opened", 3, 0))

    def test_pc_que_nunca_responde_reprova_e_nao_deixa_menu_aberto(self):
        d = abrir(found=0)
        self.assertIn("did not open the PC's app list", d["said"])
        self.assertEqual((d["taps"], d["screen"], d["menu"]), (3, "PcView", False))

    def test_lista_ja_aberta_nao_toca_em_nada(self):
        self.assertEqual(abrir(screen="AppView")["taps"], 0)

    def test_com_a_transmissao_na_tela_nao_mexe(self):
        self.assertIn("pause it first", abrir(screen="Game")["said"])


if __name__ == "__main__":
    unittest.main()
