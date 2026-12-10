@echo off
rem Builds DontForgetFreeEpicGames.exe with the C# compiler that ships with Windows (.NET Framework 4.x).
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
cd /d "%~dp0"
if not exist dist mkdir dist
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:icon.ico /out:dist\DontForgetFreeEpicGames.exe /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll DontForgetFreeEpicGames.cs || exit /b 1
rem Console build for testing: DontForgetFreeEpicGames-cli.exe --dry-run
"%CSC%" /nologo /target:exe /optimize+ /out:dist\DontForgetFreeEpicGames-cli.exe /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll DontForgetFreeEpicGames.cs || exit /b 1
echo Built dist\DontForgetFreeEpicGames.exe
