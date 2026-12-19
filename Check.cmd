@echo off
cd /d "%~dp0bin\Debug" || exit /b 1
start "" /wait Shoes.exe --test
type docs\Checks.txt
pause
