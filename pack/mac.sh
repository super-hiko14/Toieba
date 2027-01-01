#!/bin/bash
# Mac 版の配る形を作る: pack/mac.sh arm64|x64 出力先   (Mac の上で動かす。.NET 10 SDK を使う)
set -euo pipefail
cd "$(dirname "$0")/.."
kind=$1; mkdir -p "$2"; out=$(cd "$2" && pwd)
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' desktop/Toieba.Desktop.csproj)
work=$(mktemp -d); app="$work/disk/Toieba app.app"
mkdir -p "$app/Contents/Resources"
dotnet publish desktop -c Release -r "osx-$kind" -o "$app/Contents/MacOS"
sed -e "s/VERSION/$version/" -e "s/MINIMUM/14.0/" pack/mac/Info.plist > "$app/Contents/Info.plist"
cp -R pack/mac/ja.lproj "$app/Contents/Resources/"
mkdir "$app/Contents/Resources/en.lproj"; echo 'CFBundleDisplayName = "Toieba app";' > "$app/Contents/Resources/en.lproj/InfoPlist.strings"
cp LICENSE ui/Assets/OFL.txt "$app/Contents/Resources/"

# アイコン
set="$work/icon.iconset"; mkdir "$set"
for n in 16 32 128 256 512; do
    sips -z $n $n pack/mac/icon.png --out "$set/icon_${n}x$n.png" >/dev/null
    sips -z $((n * 2)) $((n * 2)) pack/mac/icon.png --out "$set/icon_${n}x$n@2x.png" >/dev/null
done
iconutil -c icns "$set" -o "$app/Contents/Resources/icon.icns"

# Apple の開発者登録がないので、身元のない署名だけ付ける (これがないと、M1 以降の Mac では動かない)
chmod 755 "$app"/Contents/MacOS/*
codesign --force --sign - "$app"/Contents/MacOS/*.dylib
codesign --force --sign - --identifier com.super-hiko14.toieba-app "$app"
codesign --verify --strict "$app"

ditto -c -k --keepParent "$app" "$out/toieba-app-mac-$kind.zip"      # アプリの中からの更新用
ln -s /Applications "$work/disk/Applications"
for i in 1 2 3; do hdiutil create -volname "トイエバapp" -srcfolder "$work/disk" -fs HFS+ -format UDZO -ov "$out/toieba-app-mac-$kind.dmg" && break; sleep 3; done   # 最初に入れるとき用
ls -l "$out"
