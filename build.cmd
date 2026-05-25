@echo off
cd /d "%~dp0"
dotnet restore
dotnet build
pause
