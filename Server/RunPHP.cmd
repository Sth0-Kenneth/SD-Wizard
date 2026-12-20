@echo off
setlocal
set "engine=%~dp0runtime\php.exe"
if not exist "%engine%" (
  echo Run Tools\InstallRuntime.ps1 from the repository or extract the full server ZIP.
  exit /b 1
)
"%engine%" -n -d display_errors=0 -d log_errors=1 "%~dp0server.php" start
