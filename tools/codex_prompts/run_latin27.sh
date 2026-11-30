#!/bin/sh
# 27차: 결박 당기기 라틴어 글자 그림 글꼴 시안 (sh tools/codex_prompts/run_latin27.sh [a b c d]). 이미 있는 그림은 건너뜀, 한도면 QUOTA.
cd /c/Project/TOD
CODEX="$LOCALAPPDATA/OpenAI/Codex/bin/5449c1f0f26f1f98/codex.exe"
P=tools/codex_prompts
run() {
  out=art_src/raw/latin27_$1.png
  for try in 1 2; do
    if [ -f "$out" ]; then echo "done $1"; return 0; fi
    "$CODEX" exec -s workspace-write --skip-git-repo-check - < $P/latin27_$1.txt > $P/latin27_$1.log 2>&1
    if [ -f "$out" ]; then echo "done $1"; return 0; fi
    if grep -qiE "usage limit|rate limit|quota|exceeded" $P/latin27_$1.log; then echo "QUOTA $1"; return 3; fi
  done
  echo "FAIL $1"
}
LIST="$*"; [ -z "$LIST" ] && LIST="a b c d"
for s in $LIST; do run $s & done
wait
echo ALLDONE
