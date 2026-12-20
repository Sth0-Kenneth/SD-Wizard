@echo off
setlocal
title SD wizard - LAN server
cd /d "%~dp0"
echo SD wizard - LAN mode. Use only on a trusted private network.
echo Keep this window open while playing. Ctrl+C stops the server.
set "SD_MODE=lan"
set "SD_BIND=0.0.0.0"
set "SD_PORT=8787"
call "%~dp0RunPHP.cmd"
pause
