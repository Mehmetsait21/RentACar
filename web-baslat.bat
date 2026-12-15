@echo off
chcp 65001 >nul
title TAYŞİ Rent a Car - Web Sitesi
cd /d "%~dp0"
echo Web sitesi baslatiliyor, tarayici birkac saniye sonra acilacak...
rem 8 saniye sonra tarayicida adresi ac (sunucu o sirada hazir olur)
start "" cmd /c "timeout /t 8 /nobreak >nul & start http://localhost:5287"
echo Kapatmak icin bu pencerede Ctrl+C tusuna basin.
dotnet run --project RentACar.Web --launch-profile http
pause
