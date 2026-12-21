@echo off
cd /d "%~dp0"
cl /std:c++17 /EHsc Parent.cpp || exit /b 1
cl /std:c++17 /EHsc Child.cpp || exit /b 1
Parent.exe
