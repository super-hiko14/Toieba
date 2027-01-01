# 入れて、動かして、写す: linux.sh 名前
O=$PWD/out/linux-$1; rm -rf $O; mkdir -p $O; exec > $O/log.txt 2>&1
. /etc/os-release; echo "$PRETTY_NAME $(uname -m)"; toieba-app --version
export DISPLAY=:77 HOME=$(mktemp -d) LANG=ja_JP.UTF-8 XDG_CURRENT_DESKTOP=GNOME WEBKIT_DISABLE_SANDBOX_THIS_IS_DANGEROUS=1; export XDG_RUNTIME_DIR=$HOME
mkdir -p $HOME/.config/Toieba $HOME/Documents; echo '{"url":"http://127.0.0.1:8099/monooki/toieba/"}' > $HOME/.config/Toieba/settings.json
python3 .test/serve.py & H=$!
Xvfb :77 -screen 0 1300x900x24 +extension Composite & sleep 1; openbox & sleep .5; xsetroot -solid '#6f8f9f'; eval $(dbus-launch --sh-syntax)
toieba-app & sleep 10; import -window root $O/1.png
xdotool type '12*34'; sleep 1.5; import -window root $O/2.png; xdotool key ctrl+a; xdotool type 'path=~/'; sleep 1.5; import -window root $O/3.png
toieba-app --settings; sleep 4; import -window root $O/4.png; toieba-app --quit; sleep 1; pgrep -f toieba-app; kill $H; true
