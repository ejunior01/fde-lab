#!/usr/bin/env bash
# Gera os áudios de teste (16 kHz, mono). Precisa de: pip install piper-tts, ffmpeg e a voz pt_BR-faber-medium.
set -euo pipefail
VOZ="${VOZ_MODELOS:-$HOME/.cache/fde-lab/voz}/pt_BR-faber-medium.onnx"
cd "$(dirname "$0")/audios"
falar() { echo "$2" | python3 -m piper -m "$VOZ" -f /tmp/fala.wav 2>/dev/null; ffmpeg -loglevel error -y -i /tmp/fala.wav -ar 16000 -ac 1 -c:a pcm_s16le "$1"; }
falar pedido.wav "Oi, quero saber do meu pedido um zero zero um."
falar devolucao.wav "Qual é o prazo para devolver um produto?"
# Três segundos de ruído: o Whisper costuma "ouvir" frases que ninguém disse.
ffmpeg -loglevel error -y -f lavfi -i "anoisesrc=color=pink:amplitude=0.05:duration=3:seed=42" -ar 16000 -ac 1 -c:a pcm_s16le ruido.wav
ls -la
