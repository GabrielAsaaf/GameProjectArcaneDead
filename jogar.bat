@echo off
rem ============================================================================
rem  Arcane Dead - launcher
rem  Abre o jogo dentro do Windows Terminal (necessario para TrueColor e para
rem  a moldura de 100x30 minima que o jogo exige). Se o Windows Terminal nao
rem  estiver instalado, roda no console padrao mesmo assim (cores mais simples).
rem ============================================================================
setlocal

if defined WT_SESSION goto :run

where wt.exe >nul 2>nul
if errorlevel 1 (
    echo [aviso] Windows Terminal ^(wt.exe^) nao foi encontrado neste PC.
    echo          O jogo vai abrir no console padrao do Windows - as cores
    echo          ficam mais limitadas sem o Windows Terminal.
    echo          Para a melhor experiencia, instale pela Microsoft Store:
    echo          https://aka.ms/terminal
    echo.
    goto :run
)

rem Reabre este mesmo script dentro de uma aba nova do Windows Terminal.
start "" wt.exe -w 0 new-tab --title "Arcane Dead" cmd /k call "%~f0"
exit /b 0

:run
title Arcane Dead
chcp 65001 >nul
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [erro] .NET SDK nao encontrado.
    echo Instale o .NET 8 SDK em: https://dotnet.microsoft.com/download/dotnet/8.0
    echo.
    pause
    exit /b 1
)

echo Compilando Arcane Dead...
dotnet build "src\ArcaneDead.Console\ArcaneDead.Console.csproj" -c Release -v quiet
if errorlevel 1 (
    echo.
    echo [erro] A compilacao falhou. Veja as mensagens acima.
    echo.
    pause
    exit /b 1
)

echo.
dotnet run --project "src\ArcaneDead.Console\ArcaneDead.Console.csproj" -c Release --no-build

echo.
echo O jogo foi encerrado.
pause
