@echo off
rem Undo Applecadabra test setup: test-signing off, remove test certificate.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Setup-Applecadabra.ps1" -Undo
