# -*- coding: utf-8 -*-
"""D-JOGO-ABRE-SOZINHO no teste do tablet: com um jogo na frente, o Playnite que acorda atrás dele não pode ouvir o controle. As
funções de verdade do tablet_e2e.ps1 mexem num Playnite falso, que anda como o de verdade andou em 2026-12-23 (playnite.log)."""
import json, re, unittest

from test_tablet_results import SHELL, TOOLS, rodar

FUNCOES = r"""
foreach ($file in 'tablet_adb.ps1', 'tablet_pc_state.ps1', 'tablet_e2e.ps1') {
    $tree = [Management.Automation.Language.Parser]::ParseFile("TOOLS/$file", [ref]$null, [ref]$null)
    $tree.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and @(WANTED) -contains $n.Name }, $true) |
        ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
}
"""

# O Playnite falso: na página do jogo, o B volta à lista; na lista, direita e esquerda andam, cada passo vai para o log dele, e o B
# troca a vista da pessoa; o A inicia o jogo escolhido. Só ouve acordado. $app: quem está na frente
# (front), se o Playnite está aberto (running), se o aviso o acorda (wakes), em quantos ms o app o cala (quiets; 0: nunca), o som
# dele (sound), se está na página do jogo (page), se a janela de progresso apareceu com o jogo aberto (window), se o aviso o
# põe na frente do jogo (steals), em que botão a pessoa cancela (cancel) e quantos botões se perdem entre o app e o aviso (lost).
FALSO = r"""
$app = 'APP' | ConvertFrom-Json
$script:game = 'probe-game'; $script:awake = $false; $script:held = $false; $script:view = 'row'; $script:page = $app.page; $script:at = 5; $script:presses = @(); $script:checks = @()
$script:clock = [datetime]::Today.AddHours(12); $script:log = ''
function Write-Playnite([string]$Text) { $script:log += "$($script:clock.ToString('dd-MM HH:mm:ss.fff'))|$Text`n" }
function Write-Step { Write-Playnite ('WARN |Probe:Image not found: C:\ExtraMetadata\Games\{0:x8}-0000-0000-0000-000000000000\Logo.png' -f $script:at) }
function Pass-Time([double]$Ms) { $script:clock = $script:clock.AddMilliseconds($Ms); if (-not $script:held -and $app.quiets -and $Ms -ge $app.quiets) { $script:awake = $false } }
Write-Playnite 'DEBUG|WindowFactory:Show dialog window Playnite.Windows.ProgressWindowFactory: from before the game'
Write-Playnite 'INFO |GamesEditor:Starting Probe, x'; Write-Step
if ($app.window) { Write-Playnite 'DEBUG|WindowFactory:Show dialog window Playnite.Windows.ProgressWindowFactory: x' }
$script:clock = $script:clock.AddSeconds(30)

function Press([string]$Buttons, [int]$Times = 1) {
    for ($i = 0; $i -lt $Times; $i++) {
        $script:presses += $Buttons
        if ($script:presses.Count -eq $app.cancel) { throw 'CANCELLED' }
        Pass-Time 330   # the button takes this long to arrive
        if ($script:held -and $app.lost -gt 0) { $app.lost--; continue }
        if ($script:awake) {
            if ($Buttons -eq 'a') { Write-Playnite 'INFO |GamesEditor:Starting Another, x' }
            elseif ($Buttons -eq 'b') { if ($script:page) { $script:page = $false } else { $script:view = 'grid' } }
            elseif (-not $script:page) { $script:at += $(if ($Buttons -eq 'right') { 1 } else { -1 }); Write-Step }
        }
    }
}
function Send-PlayniteAwake([switch]$Hold) {
    if ($app.running -and $app.wakes) { $script:awake = $true; $script:held = [bool]$Hold }
    if ($app.steals) { $app.front = 'Playnite.FullscreenApp' }
}
function Stop-PlayniteAwake { $script:held = $false }
function Get-Date { $script:clock }
function Start-Sleep([double]$Seconds = 0, [int]$Milliseconds = 0) { Pass-Time ($Seconds * 1000 + $Milliseconds) }
function Wait-Until([scriptblock]$Condition, [int]$Seconds = 15) {
    $until = $script:clock.AddSeconds($Seconds)
    do { if (& $Condition) { return $true }; Pass-Time 400 } while ($script:clock -lt $until)
    return $false
}
function Get-PlayniteLog { $script:log }
function Get-PlayniteSound { $app.sound }
function Get-ForegroundName { $app.front }
function Check([string]$Name, [bool]$Ok, [string]$Detail = '') { $script:checks += "$(if ($Ok) { 'PASS' } else { 'FAIL' }) $Name | $Detail" }
function Note([string]$Text) { $script:checks += "VER $Text" }
$said = ''
try { Test-PlayniteBehind 'JR1' 'now' } catch { $said = $_.Exception.Message }
ConvertTo-Json @{ checks = $script:checks; presses = $script:presses; started = [regex]::Matches($script:log, 'GamesEditor:Starting').Count - 1
    held = $script:held; view = $script:view; said = $said }
"""


def codigo(texto, funcoes, **troca):
    texto = FUNCOES + texto
    for de, para in {"TOOLS": str(TOOLS), "WANTED": ", ".join(f"'{f}'" for f in funcoes), **troca}.items():
        texto = texto.replace(de, para)
    return texto


def atras(**muda):
    app = {"front": "probe-game", "running": True, "wakes": True, "quiets": 250, "sound": "muted", "page": True, "window": False,
           "steals": False, "cancel": 0, "lost": 0, **muda}
    return json.loads(rodar(codigo(FALSO, ("Get-SelectedGame", "Test-PlayniteSound", "Test-PlayniteHears", "Test-PlayniteBehind"), APP=json.dumps(app))))


def com(veredito, dados):
    return [c[len(veredito) + 1:] for c in dados["checks"] if c.startswith(veredito + " ")]


@unittest.skipUnless(SHELL, "sem PowerShell")
class AtrasDoJogo(unittest.TestCase):
    def test_calado_pelo_app_nao_ouve_e_seguro_acordado_ouve(self):
        d = atras()
        self.assertEqual((com("FAIL", d), com("VER", d), d["started"], d["held"]), ([], [], 0, False))

    def test_app_que_nao_cala_reprova_sem_abrir_nenhum_jogo(self):
        """Como em 2026-12-23, antes da correção."""
        d = atras(quiets=0)
        self.assertEqual((len(com("FAIL", d)), d["started"]), (1, 0), d["checks"])
        self.assertIn("ignores the controller", com("FAIL", d)[0])

    def test_app_que_demora_a_calar_reprova(self):
        self.assertIn("ignores the controller", com("FAIL", atras(quiets=900))[0])

    def test_as_duas_partes_apertam_os_mesmos_botoes(self):
        """A única diferença entre o silêncio e a prova dele é a proteção do app."""
        self.assertEqual(atras()["presses"], ["right", "left", "b", "right", "left"] * 2)

    def test_aviso_que_nao_acorda_reprova(self):
        """A primeira versão do caso: o Playnite estava surdo de qualquer jeito, e o silêncio passava por acerto."""
        d = atras(wakes=False)
        self.assertEqual(len(com("FAIL", d)), 1, d["checks"])
        self.assertIn("does hear", com("FAIL", d)[0])

    def test_sem_playnite_aberto_reprova(self):
        self.assertIn("does hear", com("FAIL", atras(running=False))[0])

    def test_nunca_aperta_o_a(self):
        """No Playnite, ele abriria um jogo que não é do teste; no jogo, poderia carregar o que a pessoa salvou."""
        self.assertEqual(set(atras()["presses"]), {"b", "right", "left"})

    def test_nao_troca_a_vista_da_pessoa(self):
        """Nem com o defeito de volta, quando o Playnite ouve tudo."""
        for page in True, False:
            for quiets in 250, 0:
                self.assertEqual(atras(page=page, quiets=quiets)["view"], "row", (page, quiets))

    def test_botao_perdido_enquanto_seguro_acordado_pergunta_de_novo(self):
        """Entre o app calar e o aviso acordar de novo, um botão se perde: 124 de 150 chegaram no ensaio de 2026-12-23."""
        for perdidos in 3, 7:
            d = atras(lost=perdidos)
            self.assertEqual((com("FAIL", d), d["view"]), ([], "row"), perdidos)

    def test_cancelado_com_o_playnite_seguro_acordado_solta(self):
        d = atras(cancel=7)
        self.assertEqual((d["said"], d["held"]), ("CANCELLED", False))

    def test_jogo_fora_da_frente_reprova_e_nao_aperta_nada(self):
        d = atras(front="Playnite.FullscreenApp")
        self.assertEqual((len(com("FAIL", d)), d["presses"]), (1, []))

    def test_aviso_que_poe_o_playnite_na_frente_do_jogo_reprova(self):
        self.assertIn("still in front", com("FAIL", atras(steals=True))[0])

    def test_som_do_playnite_de_volta_no_meio_do_jogo_reprova(self):
        self.assertIn("music muted", com("FAIL", atras(sound="audible"))[0])

    def test_diz_se_a_janela_de_verdade_apareceu_com_o_jogo_aberto(self):
        for apareceu, vezes in (False, "0"), (True, "1"):
            linha = [c for c in com("PASS", atras(window=apareceu)) if "ignores the controller" in c][0]
            self.assertIn(f"progress window opened {vezes} time(s)", linha)


class Plano(unittest.TestCase):
    def test_todo_caso_do_bloco_de_jogo_tem_tempo_previsto(self):
        """O tempo previsto é também a lista do que faltou rodar (results.json, notRun)."""
        texto = (TOOLS / "tablet_e2e.ps1").read_text(encoding="utf-8-sig")
        previstos = re.search(r"foreach \(\$step in @\((.*?)\)\) \{ \$plan", texto).group(1)
        bloco = texto[texto.index("function Invoke-GameBlock"):texto.index("function Test-NoWindows")]
        self.assertEqual(re.findall(r"@\('(\w+)'", previstos), re.findall(r'Test-Case "(\w+)-\$Jr"', bloco))


if __name__ == "__main__":
    unittest.main()
