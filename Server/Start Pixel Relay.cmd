@echo off
setlocal
cd /d "%~dp0"
set "SD_SERVER_DIR=%CD%"
set "relay="
if exist "..\Integration\php-multiplayer\compose.yaml" set "relay=..\Integration\php-multiplayer"
if exist "..\..\php-multiplayer\compose.yaml" set "relay=..\..\php-multiplayer"
if exist "..\php-multiplayer\compose.yaml" set "relay=..\php-multiplayer"
if not defined relay goto missing
cd /d "%relay%" || goto missing
if not exist ".env" (
  "%SD_SERVER_DIR%\runtime\php.exe" -n -r "file_put_contents('.env',str_replace(['replace_with_a_local_app_password','replace_with_a_different_local_root_password'],[bin2hex(random_bytes(24)),bin2hex(random_bytes(24))],file_get_contents('.env.example')),LOCK_EX);"
  if errorlevel 1 goto failed
)
docker desktop start
docker compose --profile wizard build api
if errorlevel 1 goto failed
docker compose --profile wizard up -d --wait
if errorlevel 1 goto failed
echo Pixel Relay is ready. Get a pass at http://127.0.0.1:8080/wizard.html
echo Use your configured WEB_PORT instead if changed.
echo In SD wizard use 127.0.0.1:8787 or your configured SD_HOST_PORT.
pause
exit /b 0
:missing
echo Extract the PHP server package with its php-multiplayer folder.
pause
exit /b 1
:failed
echo Startup failed. Check Docker Desktop and confirm both ports are free.
pause
exit /b 1
