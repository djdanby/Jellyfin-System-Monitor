@echo off
REM Baut das Plugin mit dem .NET 10 SDK gegen die installierte Jellyfin-Version.
REM Vorher die DLLs aus C:\Jellyfin\Server nach refs kopieren (passiert automatisch, wenn vorhanden).
REM Ergebnis: Ordner "Jellyfin System Monitor_1.0.0.11" mit DLL, meta.json und logo.png
cd /d "%~dp0"
if exist "C:\Jellyfin\Server\MediaBrowser.Controller.dll" (
  if not exist refs mkdir refs
  for %%f in (MediaBrowser.Controller MediaBrowser.Common MediaBrowser.Model Jellyfin.Data Jellyfin.Database.Implementations Jellyfin.Extensions) do copy /y "C:\Jellyfin\Server\%%f.dll" refs\ >nul
)
dotnet publish Jellyfin.Plugin.SystemMonitor -c Release -o out > build.log 2>&1
if errorlevel 1 ( type build.log & echo BUILD FEHLGESCHLAGEN & pause & exit /b 1 )
set OUT=Jellyfin System Monitor_1.0.0.11
if exist "%OUT%" rmdir /s /q "%OUT%"
mkdir "%OUT%"
copy out\Jellyfin.Plugin.SystemMonitor.dll "%OUT%\" >nul
copy meta.json "%OUT%\" >nul
copy logo.png "%OUT%\" >nul
echo Fertig: Ordner "%OUT%" in den Jellyfin-Plugin-Ordner kopieren und Jellyfin neu starten.
timeout /t 5 >nul
