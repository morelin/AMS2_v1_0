@echo off
setlocal
set ROOT=%~dp0
set PROJECT=%ROOT%src\AMS.Web\AMS.Web.csproj
set OUT=%ROOT%publish\wwwroot
if exist "%OUT%" rmdir /s /q "%OUT%"
dotnet publish "%PROJECT%" -c Release -o "%OUT%"
echo.
echo Publish completed: %OUT%
echo Copy this folder content to C:\inetpub\wwwroot\ and open http://localhost:7000 or IIS https://localhost/.
pause
