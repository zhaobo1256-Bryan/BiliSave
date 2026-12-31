@echo off
setlocal
cd /d "%~dp0"
if not exist dist mkdir dist
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:BiliSave.ico /out:dist\BiliSave.exe /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll BiliSave.cs CleanVideo.cs Scan.cs
exit /b %errorlevel%
