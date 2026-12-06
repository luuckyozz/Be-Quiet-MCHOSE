@echo off
rem Compila AvisosMchose.exe com o compilador do .NET Framework 4 que ja vem no Windows.
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
"%CSC%" /nologo /target:exe /out:gerar_icone.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll gerar_icone.cs Visual.cs EqJanela.cs EqCMedia.cs || exit /b 1
"%~dp0gerar_icone.exe" "%~dp0icone.ico" || exit /b 1
"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /win32icon:icone.ico ^
  /out:AvisosMchose.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /resource:fontes\NunitoSans-Regular.ttf,NunitoSans-Regular.ttf ^
  /resource:fontes\NunitoSans-Bold.ttf,NunitoSans-Bold.ttf ^
  /resource:fontes\NunitoSans-Black.ttf,NunitoSans-Black.ttf ^
  AvisosMchose.cs EqCMedia.cs EqJanela.cs Visual.cs Painel.cs
