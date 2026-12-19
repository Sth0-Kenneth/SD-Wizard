param([string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe',[switch]$Web)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$method = if ($Web) { 'Web' } else { 'Windows' }
$target = if ($Web) { 'WebGL' } else { 'Win64' }
$output = if ($Web) { 'Build\Web\index.html' } else { 'Build\Multiplayer\SD wizard.exe' }
$log = Join-Path $project "Logs\$method.log"
New-Item -ItemType Directory -Force -Path (Join-Path $project 'Logs') | Out-Null
$arguments = '-batchmode -nographics -quit -projectPath "{0}" -buildTarget {2} -executeMethod Sunspire.Editor.BuildDemo.{3} -logFile "{1}"' -f $project,$log,$target,$method
$job = Start-Process -FilePath $Editor -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
if ($job.ExitCode -or !(Test-Path (Join-Path $project $output))) {
    Get-Content -LiteralPath $log -Tail 24
    throw "Unity build failed. See $log"
}
if ($Web) {
    $page = Join-Path $project $output
    $html = Get-Content -LiteralPath $page -Raw
    $html = $html.Replace('</body>', '<script>document.getElementById("unity-canvas").addEventListener("contextmenu",function(e){e.preventDefault()})</script></body>')
    $html = $html.Replace('</head>', '<link rel="icon" href="data:,"><style>body{background:#101126}#unity-canvas{display:block;margin:auto;width:min(100vw,177.77778vh)!important;height:auto!important;aspect-ratio:16/9;image-rendering:pixelated}</style></head>')
    [IO.File]::WriteAllText($page,$html)
}
Write-Output (Join-Path $project $output)
