@echo off
setlocal
set "engine="
for %%I in (php.exe) do set "engine=%%~$PATH:I"
if not defined engine if exist "C:\xampp\php\php.exe" set "engine=C:\xampp\php\php.exe"
if not defined engine (
  echo Install PHP 8.2 or newer CLI in PATH or C:\xampp\php.
  exit /b 1
)
"%engine%" -n "%~dp0server.php" start
