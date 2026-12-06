@echo off
rem Regenerates ..\assets\AvisosMchose.ico from the logo drawing code (src\UI\Logo.cs).
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /target:exe /out:"%TEMP%\IconGenerator.exe" /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  IconGenerator.cs ..\src\UI\Logo.cs ..\src\UI\Theme.cs ..\src\UI\AppFonts.cs ..\src\UI\RoundedButton.cs || exit /b 1
"%TEMP%\IconGenerator.exe" ..\assets\AvisosMchose.ico
