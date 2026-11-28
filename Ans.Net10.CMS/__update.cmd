@echo off
set /p host="Enter host path: "
set /p site="Enter site url: "
if "%host%"=="" goto END
call "%~dp0__deploy-core.cmd"
:END
pause
