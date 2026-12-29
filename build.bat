@echo off
setlocal
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /warn:4 /codepage:65001 /win32manifest:app.manifest /resource:config.ini,config.ini /out:ControlePC.exe src\*.cs
if errorlevel 1 (
  echo Falhou. Se o programa estiver aberto, feche pelo icone e tente de novo.
  exit /b 1
)
echo Pronto: ControlePC.exe
