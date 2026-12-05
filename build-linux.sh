#!/bin/bash
# Teste do Última Zona na VM (sem iPhone): build Linux Standalone +
# roda o player com -autotest e gera as screenshots em Tests/screenshots/.
# Pré-requisito: sessão do Unity CLI válida (unity auth status = Signed in)
# e licença Personal ativa. Editor:
# /home/hatch/Unity/Hub/Editor/2022.3.50f1/Editor/Unity
# Uso: ./build-linux.sh
set -euo pipefail
cd "$(dirname "$0")"

pgrep -af "Xvfb :99" >/dev/null || nohup Xvfb :99 -screen 0 1280x1024x24 >/tmp/xvfb99.log 2>&1 &
sleep 1
# Window manager: sem ele o player Linux CONGELA após o 1º frame (threads
# dormindo em futex, screenshots do X idênticas, AutoTest sem avançar).
pgrep -af "openbox" >/dev/null || (DISPLAY=:99 nohup openbox >/tmp/openbox.log 2>&1 &)
sleep 1

echo "== auth status =="
~/.local/bin/unity auth status

echo "== build Linux (Standalone) =="
DISPLAY=:99 /home/hatch/Unity/Hub/Editor/2022.3.50f1/Editor/Unity \
  -projectPath "$PWD" -buildTarget StandaloneLinux64 \
  -executeMethod BuildScript.BuildLinux -quit -batchmode \
  -logFile "$PWD/Logs/build-linux.log"
echo "EDITOR_EXIT=$?"

echo "== player Linux + -autotest =="
# -force-gfx-st: sem ele o player congela sem window manager (ver acima).
# vblank_mode=0: sem vsync no Xvfb. Resolução 640x360 (mesma do teste).
DISPLAY=:99 vblank_mode=0 "$PWD/build/linux/UltimaZona.x86_64" \
  -autotest -shotdir "$PWD/Tests/screenshots" \
  -screen-width 640 -screen-height 360 -force-gfx-st \
  -logFile "$PWD/build/linux/player-autotest.log" &
PLAYER_PID=$!
# O AutoTest chama Application.Quit() no fim (~20-30 s). Aguarda até 120 s.
for i in $(seq 1 24); do
  if ! kill -0 $PLAYER_PID 2>/dev/null; then
    echo "player encerrou após ~$((i * 5))s"
    break
  fi
  sleep 5
done
if kill -0 $PLAYER_PID 2>/dev/null; then
  echo "player ainda rodando após 120s — encerrando"
  kill $PLAYER_PID || true
fi
wait $PLAYER_PID || true

echo "== screenshots =="
ls -la Tests/screenshots/
echo "== erros no Player.log =="
grep -i -E "error|exception|magenta|NullReference" build/linux/player-autotest.log | head -20 || true
