@echo off
chcp 65001 > nul
cd /d "%~dp0"

set "TARGET_PATH="
set /p "TARGET_PATH=Введите или перетащите путь к папке проекта: "

:: Убираем лишние кавычки, если путь ввели в кавычках или перетащили папку мышкой
set "TARGET_PATH=%TARGET_PATH:"=%"

if "%TARGET_PATH%"=="" (
    echo Ошибка: путь не указан!
    pause
    exit /b 1
)

echo.
powershell -NoProfile -ExecutionPolicy Bypass -Command "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; & '%~dp0Normalize-RazorFiles.ps1' -RootPath '%TARGET_PATH%' -WhatIf"

echo.
pause
