@echo off
cd /d "%~dp0.."
if not exist bin\Debug mkdir bin\Debug
cl /std:c++17 /EHsc /W4 /Fo:bin\Debug\ShoeWatch.obj /Fe:bin\Debug\ShoeWatch.exe Service\ShoeWatch.cpp
if errorlevel 1 exit /b 1
bin\Debug\ShoeWatch.exe --once
