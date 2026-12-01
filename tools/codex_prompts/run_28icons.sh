#!/bin/sh
# 28차 아이콘: sh tools/codex_prompts/run_28icons.sh <죄종|aug>...
# 이미 있는 그림은 건너뜀. 한도에 걸리면 QUOTA 를 찍고 멈춤. 실패하면 한 번 다시 시도.
cd /c/Project/TOD
CODEX="$LOCALAPPDATA/OpenAI/Codex/bin/5449c1f0f26f1f98/codex.exe"
P=tools/codex_prompts

run() { # name ref
  out=art_src/raw/$1.png
  for try in 1 2; do
    if [ -f "$out" ]; then echo "done $1"; return 0; fi
    "$CODEX" exec -s workspace-write --skip-git-repo-check -i "$2" - < $P/$1.txt > $P/$1.log 2>&1
    if [ -f "$out" ]; then echo "done $1"; return 0; fi
    if grep -qiE "usage limit|rate limit|quota|exceeded" $P/$1.log; then echo "QUOTA $1"; exit 3; fi
  done
  echo "FAIL $1"
}

for k in "$@"; do
  case "$k" in
    aug) run icons28_aug art_src/raw/stat_icons.png ;;
    wrath|sloth) run icons28_$k art_src/raw/sin_icons_a.png ;;
    greed|gluttony) run icons28_$k art_src/raw/sin_icons_b.png ;;
    lust|pride) run icons28_$k art_src/raw/sin_icons_c.png ;;
    envy) run icons28_$k art_src/raw/sin_icons_d.png ;;
  esac
done
echo ALLDONE "$@"
