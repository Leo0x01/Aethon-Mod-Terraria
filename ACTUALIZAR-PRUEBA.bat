@echo off
setlocal
REM ================================================================
REM  AethonModPrueba - ACTUALIZADOR DE FUENTES DE LA VERSION DE
REM  PRUEBA (Windows)
REM
REM  Gemelo de ACTUALIZAR-FUENTE.bat, pero para LA VERSION DE PRUEBA.
REM
REM  El repo trae DOS mods independientes, cada uno en su carpeta:
REM    AethonMod        = la version real      (su script es
REM                        ACTUALIZAR-FUENTE.bat)
REM    AethonModPrueba  = la version de prueba (su script es ESTE)
REM  Este script solo lee la carpeta AethonModPrueba y solo escribe
REM  en ModSources\AethonModPrueba: NUNCA toca ModSources\AethonMod
REM  ni el AethonMod.tmod instalado.
REM
REM  Que hace: git pull del repo + BORRADO de la version anterior +
REM  copia de la subcarpeta AethonModPrueba hacia
REM  ModSources\AethonModPrueba, que es la carpeta que tModLoader
REM  compila (Develop Mods, elegir AethonModPrueba, Build + Reload).
REM
REM  Mismas curas que su gemelo: finales CRLF y CERO bloques entre
REM  parentesis (todo if de una sola linea + etiquetas goto).
REM ================================================================
cd /d "%~dp0"

where git >nul 2>nul
if not %errorlevel%==0 goto nogit
echo [git] actualizando el repo...
git pull --ff-only
goto destino

:nogit
echo [aviso] git no esta instalado: solo se copiara lo ya descargado.

:destino
set "DEST=%USERPROFILE%\Documents\My Games\Terraria\tModLoader\ModSources\AethonModPrueba"

echo [borrando] la version anterior de ModSources\AethonModPrueba...
if not exist "%DEST%" goto copiar
rmdir /s /q "%DEST%"
if not exist "%DEST%" goto copiar
echo [aviso] no se pudo borrar del todo ^(algo abierto^?) - la copia /MIR completara la limpieza.

:copiar
echo [copiando] AethonModPrueba -^> "%DEST%"
robocopy "AethonModPrueba" "%DEST%" /MIR /NFL /NDL /NJH /NJS >nul
if not %errorlevel% LSS 8 goto fallo

set COPIADOS=0
for /f %%C in ('dir /s /b /a-d "%DEST%" 2^>nul ^| find /c /v ""') do set COPIADOS=%%C
echo.
echo [OK] Fuente de la VERSION DE PRUEBA actualizada: %COPIADOS% archivos copiados en:
echo      %DEST%
echo Ahora en el juego:  Mods -^> Develop Mods -^> AethonModPrueba -^> Build + Reload
echo Comprueba en la lista de Mods que aparece "Aethon, el Grimorio Eterno - Prueba"
echo con el numero de version de la prueba (0.6.253, ...).
echo.
pause
exit /b 0

:fallo
echo.
echo [ERROR] robocopy fallo (codigo %errorlevel%).
echo Si tus Documentos estan redirigidos ^(OneDrive u otra ruta^), edita
echo este .bat y ajusta la linea "set DEST=..." con tu ruta real de
echo ModSources ^(el juego te la dice: Mods -^> Develop Mods -^>^
echo Open Mod Sources Folder^).
pause
exit /b 1
