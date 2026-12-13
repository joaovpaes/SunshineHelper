@echo off
rem Teste completo no tablet. Pede autorizacao numa janela. Cancelar: Ctrl+Shift+Q por 1 segundo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tablet_e2e.ps1"
pause
