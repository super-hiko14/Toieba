@echo off
set "TRY=%~dp0."
powershell -NoProfile -ExecutionPolicy Bypass -Command "& (Get-ChildItem -LiteralPath $env:TRY -Filter *.ps1 | Select-Object -First 1).FullName"
