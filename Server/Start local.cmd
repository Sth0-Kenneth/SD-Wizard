@echo off
setlocal
title SD wizard - Local server for testing or HTTPS proxy
cd /d "%~dp0"
echo SD wizard - Local guests only. For online play use the Pixel Relay profile.
set "SD_MODE=local"
echo Keep this window open while playing. Ctrl+C stops the server.
set "SD_BIND=127.0.0.1"
set "SD_PORT=8787"
call "%~dp0RunPHP.cmd"
pause
