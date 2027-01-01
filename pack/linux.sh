#!/bin/bash
# Linux 版の配る形を作る: pack/linux.sh x64|arm64 出力先   (.NET 10 SDK と ImageMagick、dpkg-deb、rpmbuild を使う)
set -euo pipefail
cd "$(dirname "$0")/.."
kind=$1; out=$(realpath -m "$2")
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' desktop/Toieba.Desktop.csproj)
work=$(mktemp -d); app=$work/toieba-app
mkdir -p "$out"
dotnet publish desktop -c Release -r "linux-$kind" -o "$app"
chmod 755 "$app"/toieba-app; chmod 644 "$app"/*.so
mkdir "$app/icons"
for n in 48 64 128 256; do convert ui/Assets/icon.png -filter box -resize ${n}x$n -strip "$app/icons/$n.png"; done
cp LICENSE "$app/LICENSE"; cp ui/Assets/OFL.txt "$app/OFL.txt"; cp pack/linux/toieba-app.desktop "$app/"

# そのまま展開して使う形
install -m 755 pack/linux/install.sh "$app/install.sh"
tar -C "$work" --owner=0 --group=0 -czf "$out/toieba-app-linux-$kind.tar.gz" toieba-app
rm "$app/install.sh"

# deb と rpm で、置き場所は同じ
root=$work/root; lib=$root/usr/lib/toieba-app
mkdir -p "$lib" "$root/usr/bin" "$root/usr/share/applications" "$root/usr/share/doc/toieba-app"
cp "$app"/toieba-app "$app"/*.so "$lib/"
ln -s ../lib/toieba-app/toieba-app "$root/usr/bin/toieba-app"
cp pack/linux/toieba-app.desktop "$root/usr/share/applications/"
cat LICENSE ui/Assets/OFL.txt > "$root/usr/share/doc/toieba-app/copyright"
for n in 48 64 128 256; do mkdir -p "$root/usr/share/icons/hicolor/${n}x$n/apps"; cp "$app/icons/$n.png" "$root/usr/share/icons/hicolor/${n}x$n/apps/toieba-app.png"; done

deb=$([ "$kind" = arm64 ] && echo arm64 || echo amd64)
cp -a "$root" "$work/deb"; mkdir "$work/deb/DEBIAN"
cat > "$work/deb/DEBIAN/control" <<C
Package: toieba-app
Version: $version
Architecture: $deb
Maintainer: Super Hiko14 <super-hiko14@users.noreply.github.com>
Installed-Size: $(du -sk "$root" | cut -f1)
Depends: libwebkit2gtk-4.1-0, libgtk-3-0t64 | libgtk-3-0, libx11-6, libfontconfig1, libicu-dev | libicu78 | libicu77 | libicu76 | libicu74 | libicu72 | libicu70
Section: utils
Priority: optional
Homepage: https://super-hiko14.com/monooki/toieba-app/
Description: Toieba app - one box for answers, apps and files
 Calculate, convert units and currencies, set timers, and open apps,
 folders and files from one box you can summon with a key.
C
dpkg-deb --root-owner-group -Zxz --build "$work/deb" "$out/toieba-app-linux-$kind.deb"

rpm=$([ "$kind" = arm64 ] && echo aarch64 || echo x86_64)
cat > "$work/toieba.spec" <<C
%global debug_package %{nil}
%global __strip /bin/true
%global __brp_mangle_shebangs %{nil}
%global _build_id_links none
%global __provides_exclude_from ^/usr/lib/toieba-app/.*$
%global __requires_exclude_from ^/usr/lib/toieba-app/.*$
Name: toieba-app
Version: $version
Release: 1
Summary: One box for answers, apps and files
License: MIT and OFL-1.1
URL: https://super-hiko14.com/monooki/toieba-app/
Requires: libwebkit2gtk-4.1.so.0()(64bit), libgtk-3.so.0()(64bit), libfontconfig.so.1()(64bit), libicu
%description
Calculate, convert units and currencies, set timers, and open apps, folders
and files from one box you can summon with a key.
%install
cp -a $root/. %{buildroot}/
%files
/usr/lib/toieba-app
/usr/bin/toieba-app
/usr/share/applications/toieba-app.desktop
/usr/share/icons/hicolor/*/apps/toieba-app.png
/usr/share/doc/toieba-app
C
if command -v rpmbuild >/dev/null; then
    rpmbuild -bb --quiet --target "$rpm" --define "_topdir $work/rpm" "$work/toieba.spec"
    cp "$work"/rpm/RPMS/*/*.rpm "$out/toieba-app-linux-$kind.rpm"
fi
rm -rf "$work"
ls -l "$out"
