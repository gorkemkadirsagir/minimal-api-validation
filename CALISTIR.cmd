@echo off
chcp 65001 >nul
title Etkinlik Kayit API - Minimal API Dogrulama
cd /d "%~dp0src\EtkinlikApi"

dotnet --list-sdks | findstr /b "10." >nul
if errorlevel 1 (
  echo [!] .NET 10 SDK bulunamadi. Kuruluyor...
  winget install --id Microsoft.DotNet.SDK.10 -e --accept-source-agreements
  echo Kurulum bitti. Bu pencereyi kapatip CALISTIR.cmd dosyasini tekrar calistirin.
  pause
  exit /b
)

echo.
echo  Uygulama baslatiliyor...
echo    Arayuz   : http://localhost:5080
echo    API Doku : http://localhost:5080/scalar
echo    Durdurmak icin: Ctrl+C
echo.
dotnet run --launch-profile EtkinlikApi
pause
