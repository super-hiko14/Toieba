#!/usr/bin/env python3
"""version.py v1.0.0 dist : 配るファイルの指紋と、ダウンロードページに置く version.json を書き出す。"""
import hashlib, json, pathlib, sys

tag, dist = sys.argv[1], pathlib.Path(sys.argv[2])
root = f"https://github.com/super-hiko14/toieba/releases/download/{tag}/"
# アプリの中からの更新に使うもの
files = {
    "windows": "toieba-app-windows.exe",
    "mac-arm64": "toieba-app-mac-arm64.zip", "mac-x64": "toieba-app-mac-x64.zip",
    "linux-x64": "toieba-app-linux-x64.tar.gz", "linux-arm64": "toieba-app-linux-arm64.tar.gz",
}
sums = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(dist.glob("toieba-app-*"))}
log = pathlib.Path(__file__).with_name("notes.md").read_text(encoding="utf-8").strip().splitlines()[0]
date = next(l.split("—")[1].strip() for l in pathlib.Path(__file__).parents[1].joinpath("CHANGELOG.md").read_text(encoding="utf-8").splitlines() if l.startswith(f"## {tag} "))
(dist / "SHA256SUMS.txt").write_text("".join(f"{h}  {n}\n" for n, h in sums.items()))
(dist / "version.json").write_text(json.dumps({
    "version": tag.lstrip("v"), "date": date, "notes": log,
    "files": {k: {"url": root + n, "sha256": sums[n]} for k, n in files.items()},
}, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
# 「トイエバ for Windows」(1.4 まで) は、前のページの version.json を前の書き方で読む。番号は 1.4.0 より大きくないと知らせてくれない
(dist / "version-toieba-windows.json").write_text(json.dumps({
    "version": "1.4.1", "url": root + files["windows"], "date": date,
    "notes": "名前が「トイエバapp」に変わりました。設定やデータはそのまま残ります。", "sha256": sums[files["windows"]],
}, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
