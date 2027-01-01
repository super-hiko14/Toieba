#!/bin/sh
# トイエバapp を、自分のアカウントに入れる (管理者の権限はいらない)。消すときは: sh install.sh --remove
set -eu
: "${HOME:?}"
here=$(cd "$(dirname "$0")" && pwd)
data=${XDG_DATA_HOME:-$HOME/.local/share}
to=$HOME/.local/opt/toieba-app
entry=$data/applications/toieba-app.desktop
icons=$data/icons/hicolor
case "${LC_ALL:-${LC_MESSAGES:-${LANG:-}}}" in ja*) ja=1 ;; *) ja= ;; esac
say() { if [ -n "$ja" ]; then echo "$1"; else echo "$2"; fi; }

[ -x "$to/toieba-app" ] && "$to/toieba-app" --quit 2>/dev/null || true
if [ "${1:-}" = --remove ]; then
    rm -rf "$to"
    rm -f "$entry" "$HOME/.local/bin/toieba-app" "${XDG_CONFIG_HOME:-$HOME/.config}/autostart/toieba-app.desktop" "$icons"/*/apps/toieba-app.png
    say "消しました。設定やブックマークは残してあります: ${XDG_CONFIG_HOME:-$HOME/.config}/Toieba と $data/Toieba" \
        "Removed. Your settings and bookmarks are still in ${XDG_CONFIG_HOME:-$HOME/.config}/Toieba and $data/Toieba"
    exit 0
fi

if ! { ldconfig -p 2>/dev/null || /sbin/ldconfig -p 2>/dev/null; } | grep -q 'libwebkit2gtk-4\.1\.so\.0'; then
    say "WebKitGTK 4.1 が見つかりません。先に入れてください:" "WebKitGTK 4.1 was not found. Please install it first:"
    echo "  Ubuntu / Debian / Mint: sudo apt install libwebkit2gtk-4.1-0"
    echo "  Fedora:                 sudo dnf install webkit2gtk4.1"
    echo "  Arch:                   sudo pacman -S webkit2gtk-4.1"
    exit 1
fi

if [ "$here" != "$to" ]; then
    mkdir -p "$to"
    rm -rf "$to"
    cp -R "$here" "$to"
fi
mkdir -p "$data/applications" "$HOME/.local/bin"
ln -sf "$to/toieba-app" "$HOME/.local/bin/toieba-app"
for i in "$to"/icons/*.png; do
    n=$(basename "$i" .png)
    mkdir -p "$icons/${n}x$n/apps"
    cp "$i" "$icons/${n}x$n/apps/toieba-app.png"
done
sed "s|^Exec=toieba-app|Exec=\"$to/toieba-app\"|" "$to/toieba-app.desktop" > "$entry"
update-desktop-database "$data/applications" 2>/dev/null || true
gtk-update-icon-cache -q -t "$icons" 2>/dev/null || true
say "入れました。アプリの一覧から「トイエバapp」を開いてください。" "Installed. Open \"Toieba app\" from your app menu."
