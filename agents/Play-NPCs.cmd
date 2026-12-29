@echo off
cd /d "%~dp0.."
echo Starting Pixelive town NPCs (default ws://127.0.0.1:2567)...
node agents/npcs.mjs %*
pause
