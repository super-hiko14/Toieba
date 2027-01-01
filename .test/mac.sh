# 本物の Mac で、作って、さわって、写す:  mac.sh arm64|x64
K=$1; O=$PWD/out/mac-$K; rm -rf out/mac-$K; mkdir -p $O; exec > $O/log.txt 2>&1
perl -pi -e 's/(OnAllowed\(nint block, byte yes, nint error\)) => Dispatcher.UIThread.Post\(\(\) =>/$1 { var why = "allowed " + yes + " " + (error == 0 ? "" : ObjC.Str(Send(error, "description"))) + "\\n"; File.AppendAllText("\/tmp\/note.log", why); Dispatcher.UIThread.Post(() =>/; s/(static void OnShow.*?) => Call\((.*?)\);/$1 { Call($2); File.AppendAllText("\/tmp\/note.log", "shown\\n"); }/' desktop/Mac/MacDesk.cs
python3 - <<'P'
p='desktop/Mac/MacDesk.cs';s=open(p).read();i=s.index('OnAllowed(nint block');j=s.index('\n    });',i);s=s[:j]+'\n    }); }'+s[j+len('\n    });'):];open(p,'w').write(s)
P
git diff desktop/Mac | head -40
bash pack/mac.sh $K $PWD/macout 2>&1 | grep -v replacing || { echo PACKFAIL; exit 0; }
# 更新を試すための、1 つ先の版
sed -i '' 's:<Version>1.0.0<:<Version>1.0.1<:' desktop/Toieba.Desktop.csproj; bash pack/mac.sh $K $PWD/macout2 >/dev/null 2>&1; cp macout2/*.zip .test/page/new.zip
echo "{\"version\":\"1.0.1\",\"notes\":\"試し\",\"files\":{\"mac-$K\":{\"url\":\"http://127.0.0.1:8099/new.zip\",\"sha256\":\"$(shasum -a 256 .test/page/new.zip | cut -d' ' -f1)\"}}}" > .test/page/version.json
sw_vers; mkdir -p $HOME/Applications; hdiutil attach -nobrowse macout/toieba-app-mac-$K.dmg | tail -1; ls -la /Volumes/トイエバapp; cp -R "/Volumes/トイエバapp/Toieba app.app" $HOME/Applications/; hdiutil detach "/Volumes/トイエバapp" >/dev/null
APP="$HOME/Applications/Toieba app.app"; BIN="$APP/Contents/MacOS/toieba-app"; "$BIN" --version
defaults write -g AppleLanguages -array ja en; defaults write -g AppleLocale ja_JP; launchctl setenv TOIEBA_VERSION_URL http://127.0.0.1:8099/version.json
nohup python3 .test/serve.py >/dev/null 2>&1 &
sleep 2; curl -s -o /dev/null -w "page %{http_code}\n" http://127.0.0.1:8099/monooki/toieba/
C="$HOME/Library/Application Support/Toieba"; mkdir -p "$C" $HOME/Documents/カメラ; echo a > $HOME/Documents/カメラ保証書.txt; echo '{"url":"http://127.0.0.1:8099/monooki/toieba/"}' > "$C/settings.json"
s(){ screencapture -x $O/$1.png; sips -Z 1500 $O/$1.png >/dev/null; }
k(){ perl -e "alarm 8; exec @ARGV" osascript -e "tell application \"System Events\" to $1"; }
/System/Library/Frameworks/CoreServices.framework/Frameworks/LaunchServices.framework/Support/lsregister -f "$APP"; open "$APP"; sleep 12; s 1open
k 'keystroke "calc"'; sleep 1.5; s 2app; k 'keystroke "a" using command down'; k 'keystroke "path=~/Documents/"'; sleep 1.5; s 3path
k 'keystroke "a" using command down'; k 'keystroke "gomibako"'; sleep 1.5; s 4trash; k 'keystroke "a" using command down'; k 'keystroke "xcode"'; sleep 1.5; s 5xcode
k 'keystroke "a" using command down'; k 'keystroke "timer 2s"'; sleep .7; k 'keystroke return'; sleep 1.5; s 6timer; sleep 2; s 7timer; cat /tmp/note.log; log show --last 1m --predicate 'process == "usernoted" OR process == "NotificationCenter"' --style compact | grep -i toieba | head; pgrep -fl toieba-app
k 'key code 53'; k 'key code 53'; k 'key code 53'; sleep .6
k 'keystroke space using option down'; sleep .8; k 'keystroke "textedit"'; sleep 1.2; k 'keystroke return'; sleep 3; s 8opened; pgrep -l TextEdit; killall TextEdit
"$BIN" --settings & sleep 1; sleep 3; s 9settings
# 起動時に開始、更新
osascript -e 'tell application "System Events" to tell process "toieba-app" to get {position, size} of window 1'
cat > /tmp/c.swift <<'S'
import CoreGraphics
import Foundation
let a = CommandLine.arguments, p = CGPoint(x: Double(a[1])!, y: Double(a[2])!)
for t in [CGEventType.mouseMoved, .leftMouseDown, .leftMouseUp] { CGEvent(mouseEventSource: nil, mouseType: t, mouseCursorPosition: p, mouseButton: .left)!.post(tap: .cghidEventTap); usleep(80000) }
S
swiftc -o /tmp/c /tmp/c.swift
W=$(osascript -e 'tell application "System Events" to tell process "toieba-app" to get position of window 1' | tr -d ,); set -- $W; echo "window $W"
/tmp/c $(($1+501)) $(($2+543)); sleep .8; s a-auto; cat $HOME/Library/LaunchAgents/*toieba*; plutil -lint $HOME/Library/LaunchAgents/*toieba*
/tmp/c $(($1+484)) $(($2+626)); sleep 2; s b-found; /tmp/c $(($1+484)) $(($2+626)); sleep 8; s c-updated; "$BIN" --version; ls $HOME/Applications; codesign --verify --strict "$APP" && echo signed-ok
cat "$C/settings.json"; pgrep -fl toieba-app; ls -t $HOME/Library/Logs/DiagnosticReports | head
"$BIN" --quit; sleep 2; pgrep -fl toieba-app; git checkout -q desktop; true
