#!/usr/bin/env python3
"""pack/version.py v1.0.0        : 番号と説明がそろっているか確かめる
   pack/version.py v1.0.0 dist   : そのうえで、Releases の説明 (release.md) と、ホームページに置くもの (dist/homepage.zip) を作る

説明を書くのは pack/notes.md の 1 か所だけ。
Releases の説明・アプリに出る更新のお知らせ (1 行目)・ホームページの更新履歴は、全部そこから作る。"""
import datetime, hashlib, html, json, pathlib, re, sys, zipfile

here = pathlib.Path(__file__).parent
read = lambda p: (here.parent / p).read_text(encoding="utf-8-sig")


def inline(s):
    """`コード`、**太字**、[言葉](アドレス) だけを HTML にする"""
    out = []
    for i, part in enumerate(s.split("`")):
        if i % 2:
            out.append(f"<code>{html.escape(part, False)}</code>")
            continue
        part = re.sub(r"\*\*(.+?)\*\*", r"<b>\1</b>", html.escape(part, False))
        out.append(re.sub(r"\[(.+?)\]\((.+?)\)", r'<a href="\2">\1</a>', part))
    return "".join(out)


def entry(title, date, text, kind="app"):
    """更新履歴のページの 1 つ分。1 行目はまとめ、あとは「- 」の箇条書き (2 つ下げると中に入る) と「### 見出し」"""
    lines = [l.rstrip() for l in text.strip().splitlines() if l.strip()]
    body, depth = [f"<p>{inline(lines[0])}</p>"], 0
    for l in lines[1:]:
        m = re.match(r"( *)- (.*)", l)
        want = len(m[1]) // 2 + 1 if m else 0
        while depth > want:
            body.append("</li></ul>")
            depth -= 1
        if m:
            body.append("<ul>" if want > depth else "</li>")
            depth = want
            body.append("<li>" + inline(m[2]))
        else:
            h = re.match(r"#+ (.*)", l)
            body.append(f"<h3>{inline(h[1])}</h3>" if h else f"<p>{inline(l)}</p>")
    body.append("</li></ul>" * depth)
    name = title if kind == "app" else f"web-{date}"
    return (f'<article id="{name}" data-kind="{kind}">\n  <header><h2>{title}</h2><time>{date}</time></header>\n'
            f'  <div>{"".join(body)}</div>\n</article>\n')


def main():
    tag = sys.argv[1]
    version = re.search(r"<Version>(.*?)</Version>", read("Directory.Build.props"))[1]
    if tag != "v" + version:
        sys.exit(f"タグは {tag} ですが、Directory.Build.props の <Version> は {version} です")
    notes = read("pack/notes.md").strip()
    first = notes.splitlines()[0] if notes else ""
    if not first or first[0] in "#-":
        sys.exit("pack/notes.md の 1 行目は、更新のお知らせに出る文にしてください (見出しや箇条書きにはしない)")
    if len(sys.argv) < 3:
        return

    dist = pathlib.Path(sys.argv[2])
    date = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=9))).strftime("%Y-%m-%d")
    root = f"https://github.com/super-hiko14/toieba/releases/download/{tag}/"
    # アプリの中からの更新に使うもの
    files = {
        "windows": "toieba-app-windows.exe",
        "mac-arm64": "toieba-app-mac-arm64.zip", "mac-x64": "toieba-app-mac-x64.zip",
        "linux-x64": "toieba-app-linux-x64.tar.gz", "linux-arm64": "toieba-app-linux-arm64.tar.gz",
    }
    sums = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(dist.glob("toieba-app-*"))}
    (dist / "SHA256SUMS.txt").write_text("".join(f"{h}  {n}\n" for n, h in sums.items()))
    pathlib.Path("release.md").write_text(notes + "\n\n" + read("pack/download.md"), encoding="utf-8")

    new = {"version": version, "date": date, "notes": first, "files": {k: {"url": root + n, "sha256": sums[n]} for k, n in files.items()}}
    # 「トイエバ for Windows」(1.4 まで) は、前のページの version.json を前の書き方で読む。番号は 1.4.0 より大きくないと知らせてくれない
    old = {
        "version": "1.4.1", "url": root + files["windows"], "date": date,
        "notes": f"名前が「トイエバapp」に変わりました。番号は 1.0.0 から数え直したので、入れると v{version} になりますが、これがいちばん新しい版です。設定やデータはそのまま残ります。",
        "sha256": sums[files["windows"]],
    }
    with zipfile.ZipFile(dist / "homepage.zip", "w", zipfile.ZIP_DEFLATED) as z:
        for name, data in (("version.json", new), ("version-toieba-windows.json", old)):
            z.writestr(name, json.dumps(data, ensure_ascii=False, indent=2) + "\n")
        z.writestr("changelog.html", entry(tag, date, notes))


if __name__ == "__main__":
    main()
