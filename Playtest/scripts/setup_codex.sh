#!/bin/bash
# 「무지개 수면 아래」 Codex 준비 스크립트 (한 번만 실행)
# 사용: 터미널에서  bash "scripts/setup_codex.sh"
# 하는 일: 도구 확인 → ponytail 설치 → caveman 설치 → 남은 수동 단계 안내
set -u

ok()   { printf "  [OK]   %s\n" "$1"; }
warn() { printf "  [!!]   %s\n" "$1"; }

echo "== 1. 도구 확인"
CODEX="$(command -v codex || true)"
[ -z "$CODEX" ] && [ -x "/Applications/ChatGPT.app/Contents/Resources/codex-cli/bin/codex" ] \
  && CODEX="/Applications/ChatGPT.app/Contents/Resources/codex-cli/bin/codex"
if [ -n "$CODEX" ]; then ok "codex: $CODEX ($("$CODEX" --version 2>/dev/null))"; else warn "codex CLI 없음 → npm i -g @openai/codex 또는 ChatGPT 앱 Codex 설정에서 CLI 설치"; exit 1; fi

if git --version >/dev/null 2>&1; then ok "git: $(git --version)"; else warn "git 없음 → 'xcode-select --install' 실행 후 다시"; fi
if command -v npx >/dev/null 2>&1; then ok "node/npx: $(node -v)"; else warn "node 없음 → https://nodejs.org 에서 LTS 설치 (caveman/ponytail 훅에 필요)"; fi
if command -v unity >/dev/null 2>&1; then ok "Unity CLI: $(unity --version 2>/dev/null | head -1)"; else warn "Unity CLI 없음 → https://docs.unity.com/en-us/unity-cli 설치 안내 따라 설치 후 'unity auth login'"; fi
[ -d "/Applications/Unity/Hub/Editor/6000.6.8f1" ] && ok "Unity 6000.6.8f1 설치됨" || warn "Unity 6000.6.8f1 없음 (Unity Hub에서 설치)"

echo "== 2. ponytail (코드를 짧고 단순하게)"
"$CODEX" plugin marketplace add DietrichGebert/ponytail || warn "marketplace add 실패 (이미 추가됐으면 무시)"
"$CODEX" plugin add ponytail@ponytail || warn "ponytail 설치 실패"

echo "== 3. caveman (말을 짧게)"
if command -v npx >/dev/null 2>&1; then
  npx -y github:JuliusBrussee/caveman -- --only codex || warn "caveman 설치 실패 → Codex에서 /plugins → 'Caveman' 검색 → Install"
else
  warn "npx 없어서 건너뜀 → node 설치 후 다시 실행"
fi

cat <<EOF

== 4. 직접 해야 하는 것 (자동으로 못 함)
  1) 훅 승인: 이 터미널에서 아래 줄 실행 → Codex 화면이 뜨면 /hooks 입력 → ponytail·caveman 훅 확인 후 trust → /quit
       "$CODEX"
     (ChatGPT 앱 Codex 설정에 Hooks/Plugins 화면이 있으면 거기서 승인해도 됨)
  2) ChatGPT 앱 완전히 종료(Cmd+Q) 후 다시 열기 (앱이 플러그인을 새로 읽음)
  3) 새 채팅에서 확인:  "ponytail이랑 caveman 켜져 있어?"  → 둘 다 켜져 있으면 준비 끝
     안 보이면: 앱의 Codex 설정 → Plugins 에서 Ponytail / Caveman 검색 → Install
  4) Unity CLI 연결은 M0에서 Codex가 안내함
EOF
