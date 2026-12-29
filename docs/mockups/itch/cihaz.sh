# telefon.html (ekranı boş çerçeve) ve kol.html → tmp/telefon.png, tmp/kol.png
P="$(cygpath -m "$PWD")"
c(){ "/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --user-data-dir="$LOCALAPPDATA/Temp/edge_$1" --allow-file-access-from-files --hide-scrollbars --default-background-color=00000000 --window-size=960,$2 --virtual-time-budget=2500 --screenshot="$P/tmp/$1.png" "file:///$P/$1.html" 2>/dev/null; }
c telefon 566 & c kol 580 & wait
# bash cihaz.sh <kare klasörü (k_000.png...)> <ilk kare> <kare sayısı>: telefonun ekranına oynanışı koyar
[ -n "$1" ] || exit 0
F="$(ls -d "$LOCALAPPDATA"/Microsoft/WinGet/Packages/Gyan.FFmpeg*/ffmpeg*/bin)/ffmpeg.exe"
"$F" -y -v error -framerate 10 -start_number $2 -i "$1/k_%03d.png" -loop 1 -framerate 10 -i tmp/telefon.png -filter_complex "[0]trim=end_frame=$3,scale=760:342:flags=area,setsar=1[v];[1]format=rgba[f];[f][v]overlay=100:114:shortest=1:format=auto,split[a][b];[a]palettegen=max_colors=${4:-96}:reserve_transparent=1[p];[b][p]paletteuse=dither=none:alpha_threshold=128:diff_mode=rectangle" telefon.gif
ls -la telefon.gif
