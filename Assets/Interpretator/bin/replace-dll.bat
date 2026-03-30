@echo off
echo Waiting for Unity to release the DLL...
timeout /t 3 /nobreak >nul

:loop
copy /Y "C:\Users\qFioofa\Desktop\EduBot\Assets\Interpretator\bin\tree-sitter-plunt-new.dll" "C:\Users\qFioofa\Desktop\EduBot\Assets\Interpretator\bin\tree-sitter-plunt.dll" >nul 2>&1
if errorlevel 1 (
    echo DLL is still in use. Waiting 2 seconds...
    timeout /t 2 /nobreak >nul
    goto loop
)

echo DLL successfully replaced!
echo Please restart Unity Editor.
pause
