#!/usr/bin/env bash
# Gera o pacote de publicação para o MonsterASP.NET: SPA em wwwroot + API em Release.
# Uso: app/scripts/publicar-monsterasp.sh
# Publicação framework-dependent (portável); o runtime é fornecido pela hospedagem.

set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib.sh
source "$SCRIPT_DIR/lib.sh"

require_command dotnet
require_command npm

SAIDA="$BACKEND_DIR/publish"
WWWROOT="$BACKEND_DIR/src/ColetaSeletiva.Api/wwwroot"
PACOTE="$BACKEND_DIR/coleta-seletiva-monsterasp.zip"

echo "== SPA (Angular)"
cd "$FRONTEND_DIR"
npm ci
npm run build

echo "== Copiando a SPA para wwwroot da API"
rm -rf "$WWWROOT"
mkdir -p "$WWWROOT"
cp -R "$FRONTEND_DIR/dist/frontend/browser/." "$WWWROOT/"
touch "$WWWROOT/.gitkeep"

echo "== API (.NET, Release)"
cd "$BACKEND_DIR"

# O publish é recriado do zero, mas o web.config do IIS não é gerado pelo
# publish no Linux; preservar o arquivo versionado evita um pacote sem
# ASP.NET Core Module.
WEB_CONFIG_TMP=""
if [[ -f "$SAIDA/web.config" ]]; then
  WEB_CONFIG_TMP="$(mktemp)"
  cp "$SAIDA/web.config" "$WEB_CONFIG_TMP"
fi

rm -rf "$SAIDA"
dotnet restore ColetaSeletiva.slnx --locked-mode
dotnet publish src/ColetaSeletiva.Api/ColetaSeletiva.Api.csproj \
  --configuration Release \
  --no-restore \
  --self-contained false \
  --output "$SAIDA"

if [[ -n "$WEB_CONFIG_TMP" ]]; then
  cp "$WEB_CONFIG_TMP" "$SAIDA/web.config"
  rm -f "$WEB_CONFIG_TMP"
fi

echo "== Empacotando $PACOTE"
rm -f "$PACOTE"
if command -v zip >/dev/null 2>&1; then
  ( cd "$SAIDA" && zip -qr "$PACOTE" . )
else
  ( cd "$SAIDA" && python3 -m zipfile -c "$PACOTE" ./* )
fi

echo "Pacote pronto: $PACOTE"
ls -lh "$PACOTE"
