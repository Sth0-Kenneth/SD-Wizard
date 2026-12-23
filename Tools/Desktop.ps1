param([switch]$Check,[string]$OutputDirectory='Build')
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    New-Item -ItemType Directory -Force -Path $OutputDirectory,Logs | Out-Null
    $player = Join-Path $OutputDirectory 'SD wizard.exe'
    $resources = Get-ChildItem Assets/Resources/*.png | ForEach-Object { "/resource:$($_.FullName),$($_.BaseName)" }
    $resources += "/resource:Assets/Resources/BattleSounds.bytes,BattleSounds"
    $sources = Get-ChildItem Assets/Scripts/*.cs | Where-Object Name -ne 'SunspireGame.cs' | ForEach-Object FullName
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    $sources += Get-ChildItem Assets/Network/*.cs | ForEach-Object FullName
    & $compiler /codepage:65001 /define:DESKTOP /r:System.Web.Extensions.dll /nologo /target:winexe /optimize+ /win32icon:Tools\Wizard.ico "/out:$player" /r:System.Drawing.dll /r:System.Windows.Forms.dll @resources @sources Tools\Desktop.cs Tools\Rules.cs Assets\Editor\GateCheck.cs
    if ($LASTEXITCODE) { throw "C# compilation failed" }
    if ($Check) {
        $test = Start-Process -FilePath $player -ArgumentList '--check' -WindowStyle Hidden -Wait -PassThru
        if ($test.ExitCode) { Get-Content Logs/Failure.txt; throw "Demo check failed" }
        Write-Output "Passed desktop input, combat, round, menu and rendering checks."
    }
} finally { Pop-Location }
