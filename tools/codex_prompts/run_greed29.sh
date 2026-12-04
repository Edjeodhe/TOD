#!/bin/sh
# 29차: 탐욕 층 몬스터 3종을 보조색으로 구분 (스토커 보라 · 차저 진홍 · 슈터 사파이어/은). sh tools/codex_prompts/run_greed29.sh <stalker|charger|shooter>
# 참고 그림 = 지금 탐욕 파츠 시트(같은 배치). 결과 art_src/raw/greed29_<종류>.png → 확인 뒤 enemy_<종류>_parts_greed.png 로 바꿔 넣고 굽기
cd /c/Project/TOD
CODEX="$LOCALAPPDATA/OpenAI/Codex/bin/5449c1f0f26f1f98/codex.exe"
P=tools/codex_prompts
k=$1
out=art_src/raw/greed29_$k.png
for try in 1 2; do
  if [ -f "$out" ]; then echo "done $k"; exit 0; fi
  "$CODEX" exec -s workspace-write --skip-git-repo-check -i art_src/raw/enemy_${k}_parts_greed.png - < $P/greed29_$k.txt > $P/greed29_$k.log 2>&1
  if [ -f "$out" ]; then echo "done $k"; exit 0; fi
  if grep -qiE "usage limit|rate limit|quota|exceeded" $P/greed29_$k.log; then echo "QUOTA $k"; exit 3; fi
done
echo "FAIL $k"
