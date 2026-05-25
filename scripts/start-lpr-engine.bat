@echo off
title Motor LPR - Puerto 8090
cd /d "%~dp0..\services\lpr-engine"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0start-lpr-engine.ps1"
pause
