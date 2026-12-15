@echo off
setlocal
pushd "%~dp0" || exit /b 1

where docker.exe >nul 2>&1
if errorlevel 1 if exist "%LocalAppData%\Programs\DockerDesktop\resources\bin\docker.exe" set "PATH=%LocalAppData%\Programs\DockerDesktop\resources\bin;%PATH%"
if errorlevel 1 if exist "%ProgramFiles%\Docker\Docker\resources\bin\docker.exe" set "PATH=%ProgramFiles%\Docker\Docker\resources\bin;%PATH%"
docker info --format "{{.ServerVersion}}" >nul 2>&1
if errorlevel 1 (
    echo Abra o Docker Desktop, aguarde a inicializacao e execute este arquivo novamente.
    goto falha
)

echo Preparando a Agenda telefonica. O primeiro build pode levar alguns minutos.
docker compose up --build -d
if errorlevel 1 goto falha

powershell.exe -NoProfile -Command "for ($tentativa = 0; $tentativa -lt 40; $tentativa++) { try { if ((Invoke-WebRequest -UseBasicParsing 'http://localhost:8080/health/ready' -TimeoutSec 3).StatusCode -eq 200) { exit 0 } } catch {}; Start-Sleep -Seconds 2 }; exit 1"
if errorlevel 1 (
    echo A API ainda nao respondeu. Confira docker compose logs agenda.
    goto falha
)

echo Agenda pronta em http://localhost:8080
echo Conta de demonstracao: henrique.n2@example.com
echo Senha ficticia: AgendaDemo!2026
start "" "http://localhost:8080"
popd
exit /b 0

:falha
popd
pause
exit /b 1
