@echo off
if "%host%"=="" (
    echo [ERROR] Variable 'host' is not defined!
    exit /b 1
)

echo.
echo !!! Warning!
echo !!! The core of the site '%host%' will be updated!
echo.
pause

echo Stopping the site application.
if exist "%host%\_app_offline.htm" rename "%host%\_app_offline.htm" app_offline.htm
echo.
pause

echo Removing the old core of the site.
timeout /T 10
if exist "%host%\Areas" rd /s "%host%\Areas"
if exist "%host%\en" rd /s "%host%\en"
if exist "%host%\refs" rd /s "%host%\refs"
if exist "%host%\runtimes" rd /s "%host%\runtimes"
if exist "%host%\wwwroot\_assets\Ans.Net10.Web" rd /s "%host%\wwwroot\_assets\Ans.Net10.Web"
erase /q "%host%\Ans.Net10*.xml" 2>nul
erase /q "%host%\__sample_*.*" 2>nul
erase /q "%host%\*.endpoints.json" 2>nul
erase /q "%host%\*.staticwebassets.*.json" 2>nul
erase /q "%host%\*.runtimeconfig.json" 2>nul
erase /q "%host%\*.deps.json" 2>nul
erase /q "%host%\*.dll" 2>nul
erase /q "%host%\*.pdb" 2>nul
erase /q "%host%\*.exe" 2>nul
echo [OK] The old core of the site has been removed.
echo.
pause

echo Copying a new site core.
rem if exist "Areas" xcopy "Areas" "%host%\Areas" /s /e /i
if exist "en" xcopy "en" "%host%\en" /s /e /i
if exist "refs" xcopy "refs" "%host%\refs" /s /e /i
if exist "runtimes" xcopy "runtimes" "%host%\runtimes" /s /e /i
if exist "wwwroot\_assets\Ans.Net10.Web" xcopy "wwwroot\_assets\Ans.Net10.Web" "%host%\wwwroot\_assets\Ans.Net10.Web" /s /e /i
xcopy  "Ans.Net10*.xml" "%host%\" /i /y
xcopy "__sample_*.*" "%host%\" /i /y
xcopy "*.endpoints.json" "%host%\" /i /y
xcopy "*.staticwebassets.*.json" "%host%\" /i /y
xcopy "*.runtimeconfig.json" "%host%\" /i /y
xcopy "*.deps.json" "%host%\" /i /y
xcopy "*.dll" "%host%\" /i /y
xcopy "*.pdb" "%host%\" /i /y
xcopy "*.exe" "%host%\" /i /y
echo [OK] The new core has been copied.
echo.

echo Launching the site application.
if exist "%host%\app_offline.htm" rename "%host%\app_offline.htm" _app_offline.htm
echo.

echo [END] The core of the site has been updated.
echo.
if not "%site%"=="" start "" "%site%"
