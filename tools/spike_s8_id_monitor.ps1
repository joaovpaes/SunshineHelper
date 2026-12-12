<#
Spike S8 (descartável): o ID estável do monitor que o Sunshine usa no `output_name`. Não faz parte do app.
Recalcula, só com dados do Windows, o `device_id` que o Sunshine (libdisplaydevice) escreve no log ao iniciar e
compara com o log. Regra (libdisplaydevice, src/windows/win_api_layer.cpp, getDeviceId):
 - UUID versão 5 (SHA-1) com espaço de nomes nulo (16 bytes zero);
 - nome = bytes do EDID + o ID de instância do monitor em UTF-16LE sem o 4º trecho (o contador entre o 2º e o 3º '&'),
   com o NUL final do texto incluído;
 - sem EDID ou sem os '&', o Sunshine usa o caminho do monitor (aqui só avisa).
Uso: powershell -File tools\spike_s8_id_monitor.ps1 [-SunshineConfig "C:\Program Files\Sunshine\config"]
Só leitura (registro, Plug and Play e logs do Sunshine); não altera nada.
#>
param([string]$SunshineConfig = (Join-Path $env:ProgramFiles 'Sunshine\config'))
$ErrorActionPreference = 'Stop'

function New-UuidV5([byte[]]$Name) {
    $sha = [System.Security.Cryptography.SHA1]::Create()
    $hash = $sha.ComputeHash([byte[]](@(0) * 16) + $Name)
    $b = $hash[0..15]
    $b[6] = ($b[6] -band 0x0F) -bor 0x50
    $b[8] = ($b[8] -band 0x3F) -bor 0x80
    $hex = ($b | ForEach-Object { $_.ToString('x2') }) -join ''
    '{' + $hex.Substring(0, 8) + '-' + $hex.Substring(8, 4) + '-' + $hex.Substring(12, 4) + '-' +
        $hex.Substring(16, 4) + '-' + $hex.Substring(20) + '}'
}

$fromSunshine = @()
if (Test-Path $SunshineConfig) {
    $fromSunshine = Select-String -Path (Join-Path $SunshineConfig 'sunshine.log*') -Pattern '"device_id": "(\{[0-9a-f-]+\})"' |
        ForEach-Object { $_.Matches[0].Groups[1].Value } | Sort-Object -Unique
}
"IDs no log do Sunshine: " + ($(if ($fromSunshine) { $fromSunshine -join ', ' } else { '(nenhum)' }))

foreach ($dev in Get-PnpDevice -Class Monitor) {
    $instance = $dev.InstanceId
    $key = "HKLM:\SYSTEM\CurrentControlSet\Enum\$instance\Device Parameters"
    $edid = (Get-ItemProperty -Path $key -Name EDID -ErrorAction SilentlyContinue).EDID
    $a1 = $instance.IndexOf('&')
    $a2 = if ($a1 -ge 0) { $instance.IndexOf('&', $a1 + 1) } else { -1 }
    $a3 = if ($a2 -ge 0) { $instance.IndexOf('&', $a2 + 1) } else { -1 }
    if (-not $edid -or $a3 -lt 0) {
        "{0} | presente={1} | sem EDID ou formato inesperado: o Sunshine usaria o caminho do monitor" -f $instance, $dev.Present
        continue
    }
    $name = $instance.Substring(0, $a2) + $instance.Substring($a3) + [char]0
    $id = New-UuidV5 ([byte[]]$edid + [System.Text.Encoding]::Unicode.GetBytes($name))
    "{0} | presente={1} | id={2} | igual ao Sunshine={3}" -f $instance, $dev.Present, $id, ($fromSunshine -contains $id)
}
