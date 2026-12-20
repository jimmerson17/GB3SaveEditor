@echo off
REM Publishes the Blazor WASM editor and deploys it to gb3.thatguyfrom.work
REM (served by the gb3-web caddy container on the home-lab Windows box).
setlocal
set ROOT=%~dp0\..\..
set PUB=%TEMP%\gb3webpub
set HOST=plex@192.168.50.138
set REM=E:\GB3WebInstall

echo === publish
dotnet publish "%ROOT%\src\GB3SaveEditor.Web" -c Release -o "%PUB%" || exit /b 1
rmdir /s /q "%PUB%\wwwroot\sample-data" 2>nul

echo === upload
ssh %HOST% "mkdir %REM%" 2>nul
ssh %HOST% "mkdir %REM%\upload" 2>nul
scp -q -r "%PUB%\wwwroot\." %HOST%:"E:/GB3WebInstall/site/" || exit /b 1
scp -q "%ROOT%\build\web-deploy\Caddyfile" %HOST%:"E:/GB3WebInstall/Caddyfile" || exit /b 1
scp -q "%ROOT%\build\web-deploy\docker-compose.yml" %HOST%:"E:/GB3WebInstall/docker-compose.yml" || exit /b 1
scp -q "%ROOT%\build\web-deploy\upload\inbox_server.py" %HOST%:"E:/GB3WebInstall/upload/inbox_server.py" || exit /b 1

echo === restart container
ssh %HOST% "cd /d %REM% && \"C:\Program Files\Docker\Docker\resources\bin\docker.exe\" compose up -d" || exit /b 1

echo === proof of bytes inside pubnet
ssh %HOST% "\"C:\Program Files\Docker\Docker\resources\bin\docker.exe\" exec gb3-web sh -c \"wget -qO- http://localhost:80/ | wc -c\""
echo deployed: https://gb3.thatguyfrom.work
