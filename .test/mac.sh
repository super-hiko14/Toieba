# 設定画面と、ページを出す窓を本物の Mac で
set -x; macpub/Preview light >/dev/null 2>&1 & sleep 14; kill %1; mkdir -p out/mac; L=out/mac/log.txt; sw_vers > $L; cd out/mac
APP=$PWD/../../macpub/Preview
shoot(){ "$APP" "${@:2}" >> log-app.txt 2>&1 & P=$!; sleep 5; screencapture -x $1.png; kill $P; sleep .5; }
for m in light dark; do for i in 0 1 2 3; do shoot $m-$i $m tab=$i; done; done; shoot found dark tab=3 found accent=#7b8fd4
/usr/bin/time -l "$APP" light > mem.txt 2>&1 & sleep 5; ps -axo rss,command | grep "[m]acpub/Preview" >> log.txt
osascript -e 'tell application "System Events" to tell (first process whose name is "Preview") to get {role, name, value} of entire contents of window 1' >> log.txt 2>&1
pkill -x Preview
du -sh ../../macpub >> log.txt
../../macprobe/webprobe "https://super-hiko14.com/monooki/toieba/?app=1" > probe.txt 2>&1 & sleep 10; screencapture -x probe.png; kill %%
true
