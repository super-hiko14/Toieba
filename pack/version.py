#!/usr/bin/env python3
"""pack/version.py v1.0.0        : 番号・更新履歴・説明がそろっているか確かめる
   pack/version.py v1.0.0 dist   : そのうえで、配るファイルの指紋と、ダウンロードページに置く version.json を書き出す"""
import hashlib, json, pathlib, re, sys

tag, here = sys.argv[1], pathlib.Path(__file__).parent
read = lambda p: (here.parent / p).read_text(encoding="utf-8-sig")
version = re.search(r"<Version>(.*?)</Version>", read("Directory.Build.props"))[1]
if tag != "v" + version:
    sys.exit(f"タグは {tag} ですが、Directory.Build.props の <Version> は {version} です")
entry = re.search(rf"^## {re.escape(tag)} — (\d{{4}}-\d\d-\d\d)\s*$", read("CHANGELOG.md"), re.M)
if not entry:
    sys.exit(f"CHANGELOG.md に「## {tag} — 2027-01-02」のような見出しがありません")
notes = read("pack/notes.md").strip()
if notes.startswith("#") or not notes:
    sys.exit("pack/notes.md の 1 行目は、更新のお知らせに出る文にしてください (見出しにはしない)")
if len(sys.argv) < 3:
    sys.exit(0)

dist = pathlib.Path(sys.argv[2])
root = f"https://github.com/super-hiko14/toieba/releases/download/{tag}/"
# アプリの中からの更新に使うもの
files = {
    "windows": "toieba-app-windows.exe",
    "mac-arm64": "toieba-app-mac-arm64.zip", "mac-x64": "toieba-app-mac-x64.zip",
    "linux-x64": "toieba-app-linux-x64.tar.gz", "linux-arm64": "toieba-app-linux-arm64.tar.gz",
}
sums = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(dist.glob("toieba-app-*"))}
(dist / "SHA256SUMS.txt").write_text("".join(f"{h}  {n}\n" for n, h in sums.items()))
(dist / "version.json").write_text(json.dumps({
    "version": version, "date": entry[1], "notes": notes.splitlines()[0],
    "files": {k: {"url": root + n, "sha256": sums[n]} for k, n in files.items()},
}, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
# 「トイエバ for Windows」(1.4 まで) は、前のページの version.json を前の書き方で読む。番号は 1.4.0 より大きくないと知らせてくれない
(dist / "version-toieba-windows.json").write_text(json.dumps({
    "version": "1.4.1", "url": root + files["windows"], "date": entry[1],
    "notes": f"名前が「トイエバapp」に変わりました。番号は 1.0.0 から数え直したので、入れると v{version} になりますが、これがいちばん新しい版です。設定やデータはそのまま残ります。",
    "sha256": sums[files["windows"]],
}, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
