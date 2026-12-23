param([string]$Compiler = "$PSScriptRoot\..\Build\InnoPortable\ISCC.exe")
$ErrorActionPreference = 'Stop'
$build = (Resolve-Path "$PSScriptRoot\..\Build").Path
$payload = Join-Path $build ("SetupPayload-" + [guid]::NewGuid().ToString('N'))
Expand-Archive -LiteralPath (Join-Path $build 'SD-Wizard-Emberwing-Windows.zip') -DestinationPath $payload
foreach ($item in 'SD wizard.exe','SD wizard_Data\resources.assets','UnityPlayer.dll','Server\Start LAN.cmd','Server\runtime\php.exe','How to play.txt') {
    if (!(Test-Path -LiteralPath (Join-Path $payload $item))) { throw "Missing $item" }
}
& $Compiler /Qp "/DPayload=$payload" "$PSScriptRoot\OuterGate.iss"
if ($LASTEXITCODE) { throw 'Installer build failed' }
Get-Item (Join-Path $build 'SD-Wizard-Emberwing-Setup.exe') | Select-Object FullName,Length
