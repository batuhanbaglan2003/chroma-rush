F="$(ls -d "$LOCALAPPDATA"/Microsoft/WinGet/Packages/Gyan.FFmpeg*/ffmpeg*/bin)/ffmpeg.exe"; K=../../../Builds/Trailer_proje/klip; P="$(cygpath -m "$PWD")"
e(){ "/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --user-data-dir="$LOCALAPPDATA/Temp/edge_c$1" --allow-file-access-from-files --hide-scrollbars --default-background-color=00000000 --window-size=$2 --virtual-time-budget=3000 --screenshot="$P/tmp/c_$1.png" "file:///$P/cerceve.html#$1" 2>/dev/null; }
e boss 960,700 & e arena 960,350 & wait
PAL="split[a][b];[a]palettegen=max_colors=96:reserve_transparent=1:stats_mode=full[p];[b][p]paletteuse=dither=none:alpha_threshold=128:diff_mode=rectangle"
C="crop=1280:680:320:220"
# video ici: 402x240 (cerceve ici), dondurulup ortalanir
v(){ echo "[$1:v]fps=10,$C,scale=406:216:flags=area,pad=406:244:0:14:0x0b0c14,format=rgba,rotate=$2*PI/180:c=none:ow=rotw($2*PI/180):oh=roth($2*PI/180)[v$1]"; }
v2(){ echo "[$1:v]fps=10,crop=1280:764:${3:-320}:80,scale=408:244:flags=area,format=rgba,rotate=$2*PI/180:c=none:ow=rotw($2*PI/180):oh=roth($2*PI/180)[v$1]"; }
B="color=c=black@0:s=960x700:r=10:d=2.4,format=rgba[z]"
o(){ echo "[$1][v$2]overlay=$3-w/2:$4-h/2:format=auto[$5]"; }
timeout 50 "$F" -y -v error -ss 11.4 -t 2.4 -i $K/boss0.mp4 -ss 8 -t 2.4 -i $K/boss1.mp4 -ss 5.7 -t 2.4 -i $K/boss2.mp4 -ss 11 -t 2.4 -i $K/boss3.mp4 -i tmp/c_boss.png -filter_complex "$B;$(v2 0 -1.6 560);$(v2 1 1.4 500);$(v2 2 1.3);$(v2 3 -1.5);$(o z 0 235 154 q);$(o q 1 723 162 w);$(o w 2 239 500 r);$(o r 3 721 494 t);[t][4:v]overlay=format=auto:eof_action=repeat,$PAL" -t 2.4 bosslar.gif &
timeout 50 "$F" -y -v error -ss 11.4 -t 3 -i $K/arenaB.mp4 -ss 6 -t 3 -i $K/arenaE.mp4 -i tmp/c_arena.png -filter_complex "color=c=black@0:s=960x350:r=10:d=3,format=rgba[z];$(v2 0 1.4);$(v2 1 -1.5);$(o z 0 235 154 q);$(o q 1 723 158 t);[t][2:v]overlay=format=auto:eof_action=repeat,$PAL" -t 3 arena.gif &
S="fps=8,scale=656:369:flags=area,setsar=1"
timeout 50 "$F" -y -v error -ss 10 -t 0.9 -i $K/arenaB.mp4 -ss 12.2 -t 0.8 -i $K/boss0.mp4 -ss 11 -t 0.8 -i $K/arenaD.mp4 -ss 6 -t 0.8 -i $K/boss2.mp4 -loop 1 -t 3.3 -i trailer.png -loop 1 -t 3.3 -i k/dugme.png -filter_complex "[0:v]$S[a0];[1:v]$S[a1];[2:v]$S[a2];[3:v]$S[a3];[a0][a1][a2][a3]concat=n=4:v=1[v];[4:v]fps=8[f];[f][v]overlay=70:208:shortest=1:format=auto[g];[5:v]fps=8[d];[g][d]overlay=328:345:shortest=1:format=auto,$PAL" trailer.gif & wait
ls -la *.gif
