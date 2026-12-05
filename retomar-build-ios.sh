#!/bin/bash
# Gerar o projeto Xcode (build/ios) do Última Zona na VM.
# Pré-requisito: sessão do Unity CLI válida (unity auth status = Signed in)
# e licença Personal ativa. Editor com módulo iOS:
# /home/hatch/Unity/Hub/Editor/2022.3.50f1/Editor/Unity
# O script usa o Xvfb :99 (o editor Linux exige X mesmo em batchmode).
set -euo pipefail
cd "$(dirname "$0")"

pgrep -af "Xvfb :99" >/dev/null || nohup Xvfb :99 -screen 0 1280x1024x24 >/tmp/xvfb99.log 2>&1 &
sleep 1

echo "== auth status =="
~/.local/bin/unity auth status

echo "== build iOS (pode levar vários minutos — IL2CPP) =="
DISPLAY=:99 /home/hatch/Unity/Hub/Editor/2022.3.50f1/Editor/Unity \
  -projectPath "$PWD" -buildTarget iOS \
  -executeMethod BuildScript.BuildIOS -quit -batchmode \
  -logFile "$PWD/Logs/build-ios.log"
echo "EDITOR_EXIT=$?"

echo "== resultado =="
ls -la build/ios/ | head
du -sh build/ios
find build/ios -maxdepth 2 -name "*.xcodeproj" -o -maxdepth 2 -name "UnityFramework" | head
