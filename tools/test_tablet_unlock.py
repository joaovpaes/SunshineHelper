# -*- coding: utf-8 -*-
"""O desbloqueio do tablet (Invoke-Unlock) e o começo da transmissão (Start-Stream), com um tablet falso. Em 2026-12-25, depois de uma noite
dormindo, o PIN se perdeu, a transmissão não abriu e os outros casos do bloco rodaram sem ela."""
import json, unittest

from tablet_ps import SHELL, rodar

# O tablet falso: aceita o PIN na digitação de número "takes" (0: nunca) e só diz que abriu "slow" segundos depois.
TABLET = r"""
Get-ToolFunction 'Invoke-Unlock' |
    ForEach-Object { . ([scriptblock]::Create($_)) }
$fake = 'APP' | ConvertFrom-Json
$script:now = [datetime]'2026-01-01'; $script:opensAt = $(if ($fake.open) { $script:now } else { $null }); $script:typed = 0; $script:typedOpen = 0
$said = 'open'; $CredentialTarget = 'test'
function Get-Date { $script:now }
function Start-Sleep([double]$Seconds, [int]$Milliseconds) { $script:now = $script:now.AddSeconds($Seconds).AddMilliseconds($Milliseconds) }
function Test-Awake { $true }
function Test-Locked { $script:now = $script:now.AddMilliseconds(50); -not ($script:opensAt -and $script:now -ge $script:opensAt) }
function Read-Pin { '0000' }
function Get-ScreenSize { @{ W = 100; H = 100 } }
function Invoke-Shell([string]$Line) { }
function Invoke-Adb([string[]]$Arguments) {
    if ($Arguments[1] -notlike 'input text*') { return }
    $script:typed++
    if ($script:opensAt -and $script:now -ge $script:opensAt) { $script:typedOpen++ }
    if ($fake.takes -and $script:typed -ge $fake.takes -and -not $script:opensAt) { $script:opensAt = $script:now.AddSeconds($fake.slow) }
}
try { Invoke-Unlock 6>$null } catch { $said = $_.Exception.Message }
ConvertTo-Json @{ said = $said; typed = $script:typed; typedOpen = $script:typedOpen }
"""

# Uma transmissão que não abre no tablet, com o motivo que o Moonlight falso der.
TRANSMISSAO = r"""
Get-ToolFunction 'Start-Stream' |
    ForEach-Object { . ([scriptblock]::Create($_)) }
$said = 'started'; $script:checks = @()
function Get-LogMark { 0 }
function Get-LogSince { '' }
function Get-Session { }
function Hide-Private([string]$Text) { $Text }
function Check([string]$Name, [bool]$Ok, [string]$Detail) { $script:checks += "$Ok $Name $Detail" }
function Wait-Until { $false }
function Invoke-Stream { throw 'WHY' }
try { Start-Stream } catch { $said = $_.Exception.Message }
ConvertTo-Json @{ said = $said; checks = @($script:checks) }
"""


def desbloquear(**muda):
    return json.loads(rodar(TABLET.replace("APP", json.dumps({"open": False, "takes": 1, "slow": 0.5, **muda}))))


@unittest.skipUnless(SHELL, "sem PowerShell")
class Desbloqueio(unittest.TestCase):
    def test_o_pin_aceito_de_primeira_e_digitado_uma_vez(self):
        self.assertEqual(desbloquear(), {"said": "open", "typed": 1, "typedOpen": 0})

    def test_o_pin_perdido_e_digitado_de_novo(self):
        self.assertEqual(desbloquear(takes=2), {"said": "open", "typed": 2, "typedOpen": 0})

    def test_o_tablet_que_demora_a_abrir_nao_recebe_o_pin_de_novo(self):
        """Digitado com o tablet já aberto, o PIN iria parar na tela de algum app."""
        self.assertEqual(desbloquear(slow=4), {"said": "open", "typed": 1, "typedOpen": 0})

    def test_o_pin_errado_para_na_segunda_vez(self):
        """O Android trava a tela depois de cinco PINs errados."""
        d = desbloquear(takes=0)
        self.assertIn("still locked", d["said"])
        self.assertEqual(d["typed"], 2)

    def test_o_tablet_aberto_nao_recebe_o_pin(self):
        self.assertEqual(desbloquear(open=True)["typed"], 0)


@unittest.skipUnless(SHELL, "sem PowerShell")
class TransmissaoQueNaoAbre(unittest.TestCase):
    def test_o_motivo_fica_no_relatorio_e_o_bloco_para(self):
        """Sem transmissão, o caso da loja abriria a Steam na tela da pessoa, e os botões não chegariam a lugar nenhum."""
        d = json.loads(rodar(TRANSMISSAO.replace("WHY", "unlock: still locked")))
        self.assertEqual(d["said"], "BLOCK")
        self.assertEqual(d["checks"], ["False the stream opened on the tablet unlock: still locked"])

    def test_o_cancelamento_continua_cancelando(self):
        self.assertEqual(json.loads(rodar(TRANSMISSAO.replace("WHY", "CANCELLED"))), {"said": "CANCELLED", "checks": []})


if __name__ == "__main__":
    unittest.main()
