F="$(ls -d "$LOCALAPPDATA"/Microsoft/WinGet/Packages/Gyan.FFmpeg*/ffmpeg*/bin)/ffmpeg.exe"; P="$(cygpath -m "$PWD")"; K=../../../Builds/Trailer_proje/klip
e(){ "/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --user-data-dir="$LOCALAPPDATA/Temp/edge_u$1" --allow-file-access-from-files --hide-scrollbars --default-background-color=00000000 --window-size=$2 --virtual-time-budget=2500 --screenshot="$P/$1.png" "file:///$P/$3" 2>/dev/null; }
e tmp/u_tv 960,712 "ust.html#tv" & e tmp/u_alt 960,430 "ust.html#alt" & e tmp/u_fot 960,430 "ust.html#fot" & wait
for i in 0 1; do e tmp/sol$i 320,150 "ust.html#bos,BossBrawler,BossQueen,$i" & e tmp/sag$i 320,150 "ust.html#bos,BossRacer,BossShroom,$i" & done; wait
PAL="split[a][b];[a]palettegen=max_colors=112:reserve_transparent=1[p];[b][p]paletteuse=dither=none:alpha_threshold=128:diff_mode=rectangle"
for y in sol sag; do timeout 30 "$F" -y -v error -framerate 2 -i tmp/$y%d.png -filter_complex "[0:v]$PAL" trailer_$y.gif & done
v(){ echo "[$1:v]fps=10,crop=$3,scale=286:166:flags=area,format=rgba,rotate=$2*PI/180:c=none:ow=rotw($2*PI/180):oh=roth($2*PI/180)[v$1]"; }
timeout 50 "$F" -y -v error -ss 13.4 -t 2.6 -i $K/kargo.mp4 -ss 1.6 -t 2.6 -i $K/gece.mp4 -loop 1 -t 2.6 -i tmp/u_alt.png -loop 1 -t 2.6 -i tmp/u_fot.png -filter_complex "[2:v]fps=10,format=rgba[z];$(v 0 -3 1100:638:480:160);$(v 1 2.5 1340:778:300:130);[z][v0]overlay=167-w/2:184-h/2:format=auto[q];[q][v1]overlay=793-w/2:192-h/2:format=auto[r];[r][3:v]overlay=format=auto,$PAL" -t 2.6 trailer_alt.gif & wait
S="fps=8,scale=526:296:flags=area,setsar=1"
timeout 50 "$F" -y -v error -ss 10 -t 1 -i $K/arenaB.mp4 -ss 12.2 -t 1 -i $K/boss0.mp4 -ss 11 -t 1 -i $K/arenaD.mp4 -ss 6 -t 1 -i $K/boss2.mp4 -loop 1 -t 4 -i tmp/u_tv.png -filter_complex "[0:v]$S[a0];[1:v]$S[a1];[2:v]$S[a2];[3:v]$S[a3];[a0][a1][a2][a3]concat=n=4:v=1[v];[4:v]fps=8[f];[f][v]overlay=152:177:shortest=1:format=auto,$PAL" trailer_tv.gif
ls -la trailer_*
