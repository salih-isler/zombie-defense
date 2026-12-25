@echo off
cd /d "%~dp0"
if not exist "Build\Masaustu\Zombi.exe" (
  echo Oyun bulunamadi: Build\Masaustu\Zombi.exe
  echo Once Unity ile masaustu surumunu uretmek gerekiyor.
  pause
  exit /b 1
)
start "" "Build\Masaustu\Zombi.exe"
