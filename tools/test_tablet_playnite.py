# -*- coding: utf-8 -*-
"""D-JOGO-ABRE-SOZINHO no teste do tablet: com um jogo na frente, o Playnite que acorda atrás dele não pode ouvir o controle. As
funções de verdade do tablet_e2e.ps1 mexem num Playnite falso, que anda como o de verdade andou em 2026-12-23 (playnite.log)."""
import json, os, re, unittest

from test_tablet_results import SHELL, TOOLS, rodar

FUNCOES = r"""
foreach ($file in 'tablet_pc_state.ps1', 'tablet_e2e.ps1') {
    $tree = [Management.Automation.Language.Parser]::ParseFile("TOOLS/$file", [ref]$null, [ref]$null)
    $tree.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and @(WANTED) -contains $n.Name }, $true) |
        ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
}
"""

# O Playnite falso está na página do jogo: o B volta à lista, direita e esquerda andam nela, e cada passo vai para o log dele; o
# A inicia o jogo escolhido. Só ouve quando está na frente ou acordado. $app: quem está na frente (front), se o Playnite está
# aberto (running), em quantos ms o app o cala (quiets; 0: nunca), o som dele (sound), se o log conta os passos (tells) e se a
# janela de progresso apareceu com o jogo aberto (window).
FALSO = r"""
$app = 'APP' | ConvertFrom-Json
$script:game = 'probe-game'; $script:awake = $false; $script:page = $true; $script:at = 5; $script:presses = @(); $script:checks = @()
$script:clock = [datetime]::Today.AddHours(12); $script:log = ''
function Write-Playnite([string]$Text) { $script:log += "$($script:clock.ToString('dd-MM HH:mm:ss.fff'))|$Text`n" }
function Write-Step { Write-Playnite ('WARN |Probe:Image not found: C:\ExtraMetadata\Games\{0:x8}-0000-0000-0000-000000000000\Logo.png' -f $script:at) }
function Pass-Time([double]$Ms) { $script:clock = $script:clock.AddMilliseconds($Ms); if ($app.quiets -and $Ms -ge $app.quiets) { $script:awake = $false } }
Write-Playnite 'DEBUG|WindowFactory:Show dialog window Playnite.Windows.ProgressWindowFactory: from before the game'
Write-Playnite 'INFO |GamesEditor:Starting Probe, x'; Write-Step
if ($app.window) { Write-Playnite 'DEBUG|WindowFactory:Show dialog window Playnite.Windows.ProgressWindowFactory: x' }
$script:clock = $script:clock.AddSeconds(30)

function Press([string]$Buttons, [int]$Times = 1) {
    for ($i = 0; $i -lt $Times; $i++) {
        $script:presses += $Buttons
        if ($script:awake -or $app.front -like 'Playnite*') {
            if ($Buttons -eq 'b') { $script:page = $false }
            elseif ($Buttons -eq 'a') { Write-Playnite 'INFO |GamesEditor:Starting Another, x' }
            elseif (-not $script:page) { $script:at += $(if ($Buttons -eq 'right') { 1 } else { -1 }); if ($app.tells) { Write-Step } }
        }
        $script:clock = $script:clock.AddMilliseconds(330)
    }
}
function Send-PlayniteAwake { if ($app.running) { $script:awake = $true }; return [bool]$app.running }
function Get-Date { $script:clock }
function Start-Sleep([double]$Seconds = 0, [int]$Milliseconds = 0) { Pass-Time ($Seconds * 1000 + $Milliseconds) }
function Wait-Until([scriptblock]$Condition, [int]$Seconds = 15) {
    foreach ($i in 0..($Seconds * 2)) { if (& $Condition) { return $true }; Pass-Time 500 }
    return $false
}
function Get-PlayniteLog { $script:log }
function Get-PlayniteSound { $app.sound }
function Get-ForegroundName { $app.front }
function Get-ScreenPrint { , [int[]](@($(if ($script:page) { 0 } else { 40 * $script:at })) * 40) }
function Check([string]$Name, [bool]$Ok, [string]$Detail = '') { $script:checks += "$(if ($Ok) { 'PASS' } else { 'FAIL' }) $Name | $Detail" }
function Note([string]$Text) { $script:checks += "VER $Text" }
ACTION | Out-Null
ConvertTo-Json @{ checks = $script:checks; presses = $script:presses; started = [regex]::Matches($script:log, 'GamesEditor:Starting').Count - 1 }
"""


def codigo(texto, funcoes, **troca):
    texto = FUNCOES + texto
    for de, para in {"TOOLS": str(TOOLS), "WANTED": ", ".join(f"'{f}'" for f in funcoes), **troca}.items():
        texto = texto.replace(de, para)
    return texto


def playnite(acao, **muda):
    app = {"front": "probe-game", "running": True, "quiets": 250, "sound": "muted", "tells": True, "window": False, **muda}
    return json.loads(rodar(codigo(FALSO, ("Get-SelectedGame", "Compare-ScreenPrint", "Test-PlayniteSound", "Test-PlayniteResponds",
                                           "Test-PlayniteBehind", "Test-PlayniteBack"), APP=json.dumps(app), ACTION=acao)))


def atras(**muda):
    return playnite("Test-PlayniteBehind 'JR1' 'now'", **muda)


def com(veredito, dados):
    return [c[len(veredito) + 1:] for c in dados["checks"] if c.startswith(veredito + " ")]


@unittest.skipUnless(SHELL, "sem PowerShell")
class AtrasDoJogo(unittest.TestCase):
    def test_calado_pelo_app_nao_ouve_nada(self):
        d = atras()
        self.assertEqual((com("FAIL", d), com("VER", d), d["started"]), ([], [], 0))

    def test_acordado_ouve_e_o_caso_reprova_sem_abrir_nenhum_jogo(self):
        """Como em 2026-12-23, antes da correção: ninguém cala o Playnite."""
        d = atras(quiets=0)
        self.assertEqual(len(com("FAIL", d)), 1, d["checks"])
        self.assertIn("ignores the controller", com("FAIL", d)[0])
        self.assertEqual(d["started"], 0)

    def test_app_que_demora_a_calar_reprova(self):
        self.assertIn("ignores the controller", com("FAIL", atras(quiets=900))[0])

    def test_nunca_aperta_o_a(self):
        """No Playnite, ele abriria um jogo que não é do teste; no jogo, poderia carregar o que a pessoa salvou."""
        self.assertEqual(set(atras()["presses"]), {"b", "right", "left"})

    def test_sem_ter_acordado_o_playnite_o_silencio_nao_vale(self):
        self.assertIn("woken up", com("FAIL", atras(running=False))[0])

    def test_jogo_fora_da_frente_reprova_e_nao_aperta_nada(self):
        d = atras(front="Playnite.FullscreenApp")
        self.assertEqual((len(com("FAIL", d)), d["presses"]), (1, []))

    def test_som_do_playnite_de_volta_no_meio_do_jogo_reprova(self):
        self.assertIn("music muted", com("FAIL", atras(sound="audible"))[0])

    def test_diz_se_a_janela_de_verdade_apareceu_com_o_jogo_aberto(self):
        for apareceu, vezes in (False, "0"), (True, "1"):
            linha = [c for c in com("PASS", atras(window=apareceu)) if "ignores the controller" in c][0]
            self.assertIn(f"progress window opened {vezes} time(s)", linha)


@unittest.skipUnless(SHELL, "sem PowerShell")
class DeVoltaAFrente(unittest.TestCase):
    """A contraprova: com o Playnite na frente, os mesmos botões aparecem no log. Sem isso, o silêncio do caso 19 nada prova."""

    def test_os_mesmos_botoes_aparecem_no_log(self):
        d = playnite("Test-PlayniteBack", front="Playnite.FullscreenApp")
        self.assertEqual(com("FAIL", d), [])
        self.assertEqual(set(d["presses"]), set(atras()["presses"]))

    def test_log_que_nao_conta_os_passos_reprova(self):
        falhas = com("FAIL", playnite("Test-PlayniteBack", front="Playnite.FullscreenApp", tells=False))
        self.assertEqual(len(falhas), 1, falhas)
        self.assertIn("log tells", falhas[0])


# Um programa WPF de verdade, como o Playnite, com a janela fora da tela e sem o foco: conta as vezes em que se julgou ativo.
WPF = r"""
Add-Type -AssemblyName PresentationFramework
$program = New-Object System.Windows.Application -Property @{ ShutdownMode = 'OnExplicitShutdown' }
$window = New-Object System.Windows.Window -Property @{ ShowActivated = $false; ShowInTaskbar = $false; WindowStyle = 'None'; Left = -32000; Top = -32000; Width = 10; Height = 10 }
$script:woke = 0; $script:running = $true; $script:said = @()
$program.add_Activated({ $script:woke++ })
function Get-Process { if ($script:running) { [pscustomobject]@{ MainWindowHandle = (New-Object System.Windows.Interop.WindowInteropHelper $window).Handle } } }
$program.add_Startup({
        $window.Show()
        $script:said += $script:woke; $script:said += Send-PlayniteAwake; $script:said += $script:woke
        $script:running = $false; $script:said += Send-PlayniteAwake; $script:said += $script:woke
        $program.Shutdown()
    })
$program.Run() | Out-Null
ConvertTo-Json $script:said
"""


@unittest.skipUnless(SHELL and os.name == "nt", "só no Windows")
class AcordarComoOWindows(unittest.TestCase):
    def test_acorda_um_programa_wpf_atras_de_outro_e_diz_quando_nao_ha_playnite(self):
        self.assertEqual(json.loads(rodar(codigo(WPF, ["Send-PlayniteAwake"]))), [0, True, 1, False, 1])


class Plano(unittest.TestCase):
    def test_todo_caso_do_bloco_de_jogo_tem_tempo_previsto(self):
        """O tempo previsto é também a lista do que faltou rodar (results.json, notRun)."""
        texto = (TOOLS / "tablet_e2e.ps1").read_text(encoding="utf-8-sig")
        previstos = re.search(r"foreach \(\$step in @\((.*?)\)\) \{ \$plan", texto).group(1)
        bloco = texto[texto.index("function Invoke-GameBlock"):texto.index("function Test-NoWindows")]
        self.assertEqual(re.findall(r"@\('(\w+)'", previstos), re.findall(r'Test-Case "(\w+)-\$Jr"', bloco))


if __name__ == "__main__":
    unittest.main()
