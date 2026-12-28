@echo off
setlocal
set "TARGET=%LocalAppData%\Programs\Tesselware\PathPilot"
if not exist "%TARGET%" mkdir "%TARGET%"
xcopy "%~dp0*" "%TARGET%\" /E /I /Y >nul
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$ws=New-Object -ComObject WScript.Shell; $shortcut=$ws.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Programs')) 'Tesselware\PathPilot.lnk')); $shortcut.TargetPath=(Join-Path $env:LocalAppData 'Programs\Tesselware\PathPilot\PathPilot.exe'); $shortcut.WorkingDirectory=(Join-Path $env:LocalAppData 'Programs\Tesselware\PathPilot'); $shortcut.Save()"
start "" "%TARGET%\PathPilot.exe"
exit /b 0
