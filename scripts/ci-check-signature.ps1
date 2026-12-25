# E6 (SS3, ADR 0047): the signature of the project's own programs, when there is one. Without a certificate every file is unsigned, and that
# is fine. What may never be published is a signature that Windows refuses (a file changed after it was signed, a certificate it does not
# trust) or a package with only some of the files signed. Run on every pull request (ci.yml) and on every package (build-package.yml).
param([Parameter(Mandatory)][string[]]$Path)

$ErrorActionPreference = 'Stop'
$files = @(foreach ($one in $Path) {
    $found = Get-AuthenticodeSignature -LiteralPath $one
    [pscustomobject]@{ Name = Split-Path $one -Leaf; Status = "$($found.Status)"; Signer = $found.SignerCertificate.Subject }
})
foreach ($file in $files) { Write-Host "$($file.Name): $($file.Status) $($file.Signer)" }

$refused = @($files | Where-Object { $_.Status -notin 'Valid', 'NotSigned' })
if ($refused) { throw "Windows refuses the signature of: $($refused.Name -join ', ')" }
$unsigned = @($files | Where-Object { $_.Status -eq 'NotSigned' })
if ($unsigned -and $unsigned.Count -lt $files.Count) { throw "Signed only in part; without a signature: $($unsigned.Name -join ', ')" }
Write-Host $(if ($unsigned) { 'ok: no file is signed; the notes must say so (Code signing policy)' } else { 'ok: every file is signed and Windows accepts it' })
