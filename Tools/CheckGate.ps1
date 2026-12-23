param([switch]$Desktop,[string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe')
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$log = Join-Path $project 'Logs\GateCheck.log'
$env:SD_MODE='lan'
$env:SD_BIND='127.0.0.1'
$env:SD_PORT='18785'
$server=Start-Process -FilePath (Join-Path $project 'Server\runtime\php.exe') -WorkingDirectory $project -ArgumentList '-n Server/server.php start' -WindowStyle Hidden -PassThru
try {
    if ($Desktop) {
        $job=Start-Process -FilePath (Join-Path $project 'Build\SD wizard.exe') -WorkingDirectory $project -ArgumentList '--gate-lan' -WindowStyle Hidden -PassThru -Wait
        if ($job.ExitCode -or $server.HasExited) {
            Get-Content (Join-Path $project 'Logs/Failure.txt')
            throw 'Desktop LAN check failed'
        }
        Get-Content (Join-Path $project 'Logs/GatePass.txt')
        return
    }
    $argsLine = '-batchmode -nographics -quit -projectPath "{0}" -buildTarget Win64 -executeMethod Sunspire.Editor.GateCheck.Run -logFile "{1}"' -f $project,$log
    $job=Start-Process -FilePath $Editor -ArgumentList $argsLine -WindowStyle Hidden -PassThru -Wait
    if ($job.ExitCode -or $server.HasExited -or !(Select-String -LiteralPath $log -Pattern 'PASS Outer Gate LAN')) {
        Get-Content $log -Tail 42
        throw 'Gate check failed'
    }
    Select-String -LiteralPath $log -Pattern 'PASS Outer Gate LAN'
} finally {
    if (!$server.HasExited) { Stop-Process -InputObject $server }
}
