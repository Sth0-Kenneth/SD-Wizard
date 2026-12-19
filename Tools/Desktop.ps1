param([switch]$Check)
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    New-Item -ItemType Directory -Force -Path Build,Logs | Out-Null
    $resources = Get-ChildItem Assets/Resources/*.png | ForEach-Object { "/resource:$($_.FullName),$($_.BaseName)" }
    $sources = Get-ChildItem Assets/Scripts/*.cs | Where-Object Name -ne 'SunspireGame.cs' | ForEach-Object FullName
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    & $compiler /nologo /target:winexe /optimize+ /win32icon:Tools\Wizard.ico '/out:Build\SD wizard.exe' /r:System.Drawing.dll /r:System.Windows.Forms.dll @resources @sources Tools\Desktop.cs Tools\Rules.cs
    if ($LASTEXITCODE) { throw "C# compilation failed" }
    if ($Check) {
        $test = Start-Process -FilePath 'Build/SD wizard.exe' -ArgumentList '--check' -WindowStyle Hidden -Wait -PassThru
        if ($test.ExitCode) { Get-Content Logs/Failure.txt; throw "Demo check failed" }
        Write-Output "Passed desktop input, combat, round, menu and rendering checks."
    }
} finally { Pop-Location }
