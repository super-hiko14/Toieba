# 本物の Mac で、作って、さわって、写す
O=$PWD/out/mac3; rm -rf out/mac3; mkdir -p $O; exec > $O/log.txt 2>&1
bash pack/mac.sh arm64 $PWD/macout || { echo PACKFAIL; exit 0; }
sw_vers; mkdir -p $HOME/Applications; ditto -x -k macout/toieba-app-mac-arm64.zip $HOME/Applications/
APP="$HOME/Applications/Toieba app.app"; BIN="$APP/Contents/MacOS/toieba-app"; "$BIN" --version
defaults write -g AppleLanguages -array ja en; defaults write -g AppleLocale ja_JP
(cd .test/page && python3 -m http.server 8099 --bind 127.0.0.1 >/dev/null 2>&1 &)
C="$HOME/Library/Application Support/Toieba"; mkdir -p "$C" $HOME/Documents/カメラ; echo a > $HOME/Documents/カメラ保証書.txt; echo '{"url":"http://127.0.0.1:8099/monooki/toieba/"}' > "$C/settings.json"
s(){ screencapture -x $O/$1.png; sips -Z 1400 $O/$1.png >/dev/null; }
k(){ osascript -e "tell application \"System Events\" to $1"; }
open "$APP"; sleep 10; s 1open
k 'keystroke "12*34"'; sleep 1; s 2calc; k 'keystroke return'; sleep 1; pbpaste; echo " <- clip"; s 3copied
k 'keystroke space using option down'; sleep 1; s 4hotkey
k 'keystroke "calc"'; sleep 1.5; s 5app; k 'keystroke "a" using command down'; k 'keystroke "path=~/Documents/"'; sleep 1.5; s 6path
k 'keystroke "a" using command down'; k 'keystroke "wifi"'; sleep 1.5; s 7wifi
k 'key code 53'; sleep .5; k 'key code 53'; sleep 1; "$BIN" --settings; sleep 3; s 8settings
"$BIN" --show; sleep 1; k 'keystroke "timer 2s"'; sleep .7; k 'keystroke return'; sleep 4; s 9timer
cat "$C/settings.json"; ls "$C"; ls -d $HOME/Library/WebKit/*; pgrep -fl toieba-app
ls -t $HOME/Library/Logs/DiagnosticReports | head; cat $HOME/Library/Logs/DiagnosticReports/toieba* 2>/dev/null | head -c 6000
"$BIN" --quit; sleep 2; pgrep -fl toieba-app
true
