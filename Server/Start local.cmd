@echo off
setlocal
title SD wizard - Local server for testing or HTTPS proxy
cd /d "%~dp0"
echo SD wizard - This PC only. An online match needs a separate secure proxy.
echo Keep this window open while playing. Ctrl+C stops the server.
set "SD_BIND=127.0.0.1"
set "SD_PORT=8787"
call "%~dp0RunPHP.cmd"
pause
