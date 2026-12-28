#!/bin/bash
# Assina no lugar: assinar.sh arquivo...  Sem chave.pem, os programas saem sem assinatura.
cd "$(dirname "$0")"; A=$PWD; cd - >/dev/null
[ -f "$A/chave.pem" ] || { echo "sem chave.pem: não assinado" >&2; exit 0; }
for f in "$@"; do osslsigncode sign -certs $A/cert.pem -key $A/chave.pem -h sha256 -n "KShell UI" -in "$f" -out "$f.s" >/dev/null && mv "$f.s" "$f" && chmod +x "$f"; done
