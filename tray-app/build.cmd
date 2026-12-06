@echo off
rem Builds bin\Release\AvisosMchose.exe with the MSBuild that ships with Windows (.NET Framework 4).
rem No SDK or Visual Studio needed.
setlocal
cd /d "%~dp0"
set "MSBUILD=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
if not exist "%MSBUILD%" set "MSBUILD=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe"
if not exist "%MSBUILD%" (
  echo .NET Framework 4 MSBuild not found.
  exit /b 1
)
"%MSBUILD%" BeQuiet.Tray.csproj /nologo /verbosity:minimal /p:Configuration=Release %*
