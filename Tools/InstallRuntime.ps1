$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$archive=Join-Path $root 'Logs/php-8.4.29.zip'
$destination=Join-Path $root 'Server/runtime'
New-Item -ItemType Directory -Force -Path (Join-Path $root 'Logs'),$destination | Out-Null
if (!(Test-Path $archive)) {
    Invoke-WebRequest 'https://windows.php.net/downloads/releases/php-8.4.29-Win32-vs17-x64.zip' -OutFile $archive
}
if((Get-FileHash $archive).Hash -ne 'd330ec78316846eb34635bd4f84f0faac78245127e07fab78448478a7ee2b1d6'){throw 'PHP checksum mismatch'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead($archive)
try {
    foreach($file in 'php.exe','php8ts.dll','libcrypto-3-x64.dll','libssl-3-x64.dll','license.txt','readme-redist-bins.txt') {
        [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry($file),(Join-Path $destination $file),$true)
    }
} finally { $zip.Dispose() }
& (Join-Path $destination 'php.exe') -n -v
