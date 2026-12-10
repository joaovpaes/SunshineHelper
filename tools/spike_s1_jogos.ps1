<#
Spike S1 (descartável): roda a sonda da cortina com cada jogo de referência, sozinho, pelo tablet (AP4) e pelo controle,
imitando o uso real (tools\tablet_adb.ps1). Os nomes dos jogos NUNCA entram no repositório: o mapa JRx -> quantas vezes
apertar "direita" na lista do Playnite fica em %TEMP%\sunshinehelper-tablet\jr-map.json (ex.: {"JR1":{"right":2}}).
Por jogo: desbloqueia, abre a transmissão, A (tela de bloqueio do Playnite), direita xN, A (detalhes), liga a sonda com a
cortina, A (Jogar), espera, print do PC, "Sair do Jogo" (stop), fecha o que sobrou do jogo, cleanup, log do Moonlight.
Uso: powershell -File tools\spike_s1_jogos.ps1 -Jogos JR1,JR2,JR3,JR4 -Segundos 100 -CortinaSegundos 50 -OutDir <pasta>
#>
param([string[]]$Jogos = @('JR1', 'JR2', 'JR3', 'JR4'), [int]$Segundos = 100, [int]$CortinaSegundos = 50, [string]$OutDir = '.')
$ErrorActionPreference = 'Continue'; $Jogos = @($Jogos | ForEach-Object { $_ -split ',' })
$tab = Join-Path $PSScriptRoot 'tablet_adb.ps1'; $sonda = Join-Path $PSScriptRoot 'spike_s1_cortina.ps1'
$mapa = Get-Content (Join-Path ([IO.Path]::GetTempPath()) 'sunshinehelper-tablet\jr-map.json') -Raw | ConvertFrom-Json
New-Item -ItemType Directory -Force $OutDir | Out-Null; $OutDir = (Resolve-Path $OutDir).Path
function T { & powershell -NoProfile -File $tab @args 2>&1 | ForEach-Object { "$_" } }
$ignorar = 'Playnite.FullscreenApp', 'Playnite.DesktopApp', 'sunshine', 'sunshinehelper', 'Code', 'powershell', 'pwsh', 'explorer', 'steam', 'steamwebhelper', 'dwm', 'ApplicationFrameHost', 'Moonlight', 'conhost', 'WindowsTerminal', 'claude', 'node'
foreach ($jr in $Jogos) {
  "=== $jr ==="
  $n = [int]$mapa.$jr.right
  T cleanup | Out-Null
  T unlock | Out-Null
  $antes = @(Get-Process | ForEach-Object { $_.Id })
  T stream | Select-Object -Last 2
  T press -Buttons a | Select-Object -Last 1           # tela de bloqueio do Playnite
  Start-Sleep 3
  for ($i = 0; $i -lt $n; $i++) { T press -Buttons right | Out-Null }
  Start-Sleep 1
  T pcshot -Out (Join-Path $OutDir "$jr-0-lista.png") | Select-Object -Last 1
  T press -Buttons a | Out-Null                         # detalhes
  Start-Sleep 2
  $p = Start-Process powershell -PassThru -WindowStyle Hidden -WorkingDirectory $OutDir -ArgumentList @('-NoProfile', '-File', $sonda, '-Rotulo', $jr, '-Segundos', $Segundos, '-CortinaSegundos', $CortinaSegundos)
  Start-Sleep 4
  T pcshot -Out (Join-Path $OutDir "$jr-1-cortina.png") | Select-Object -Last 1
  T press -Buttons a | Select-Object -Last 1           # Jogar (a cortina já está na frente)
  Start-Sleep ($CortinaSegundos + 15)
  T pcshot -Out (Join-Path $OutDir "$jr-2-jogo.png") | Select-Object -Last 1
  $p | Wait-Process -Timeout ($Segundos + 20) -ErrorAction SilentlyContinue
  T stop | Select-Object -Last 2
  Start-Sleep 5
  # o que sobrou do jogo (D-SAIR-JOGO-ABERTO): fecha com gentileza, só processos novos com janela
  $sobrou = Get-Process | Where-Object { $antes -notcontains $_.Id -and $_.MainWindowHandle -ne 0 -and $ignorar -notcontains $_.ProcessName }
  foreach ($x in $sobrou) { "fechando $($x.ProcessName)"; [void]$x.CloseMainWindow(); if (-not $x.WaitForExit(8000)) { try { Stop-Process -Id $x.Id -Force } catch { "sem acesso a $($x.ProcessName)" } } }
  T cleanup | Select-Object -Last 2
  T logcat -Out (Join-Path $OutDir "$jr-moonlight.log") | Select-Object -Last 1
  if (Test-Path (Join-Path $OutDir "spike-s1-$jr.log")) { "--- resumo $jr ---"; Get-Content (Join-Path $OutDir "spike-s1-$jr.log") -Tail 6 }
}
