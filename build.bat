@echo off
set VOIX=
if exist voix.dat set VOIX=/resource:voix.dat,voix.dat
rem Compile Nameless.exe avec le compilateur C# fourni avec Windows (rien a installer).
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /platform:x64 /win32icon:icone.ico /out:Nameless.exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll /r:System.Core.dll %VOIX% src\*.cs
if errorlevel 1 (echo Echec de la compilation. & exit /b 1)
echo Nameless.exe est pret.
