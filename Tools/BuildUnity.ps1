param([string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe')
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$log = Join-Path $project 'Logs\Windows.log'
New-Item -ItemType Directory -Force -Path (Join-Path $project 'Logs'),(Join-Path $project 'Build\Unity') | Out-Null
$arguments = '-batchmode -nographics -quit -projectPath "{0}" -executeMethod Sunspire.Editor.BuildDemo.Windows -logFile "{1}"' -f $project,$log
$job = Start-Process -FilePath $Editor -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
if ($job.ExitCode -or !(Test-Path (Join-Path $project 'Build\Unity\SD wizard.exe'))) {
    Get-Content -LiteralPath $log -Tail 24
    throw "Unity build failed. See $log"
}
Write-Output (Join-Path $project 'Build\Unity\SD wizard.exe')
