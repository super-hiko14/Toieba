# 開発メモ

トイエバ for Windows の作り・ビルド・公開のしかた。

## しくみ

キーひとつで画面中央にトイエバの入力欄を出すランチャー。
中身は Web 版 (`https://super-hiko14.com/monooki/toieba/?app=1`) を WebView2 で表示しているだけで、
計算などのロジックはこのアプリの中に一切ない。**Web 版を更新すれば、アプリを作り直さなくても中身が変わる。**

| ファイル | 役割 |
| --- | --- |
| `src/Program.cs` | 起動。セットアップ画面を出すか、二重起動か、などの振り分け |
| `src/LauncherForm.cs` | 入力欄のウィンドウ本体。呼び出しキー・高さ合わせ・クリップボード・タイマー通知・トレイ |
| `src/SettingsForm.cs` | トレイの「設定」画面 (呼び出しキー・検索の候補・起動時に開始・更新の確認)。値と操作はここが持ち、見た目は `src/settings.html` を WebView2 で描く |
| `src/settings.html` | 設定画面の見た目 (exe に埋め込み)。`chrome.webview.postMessage` で SettingsForm とやりとりする。`Toieba.exe --settings` で起動直後に開ける |
| `src/SetupForm.cs` / `src/Installer.cs` | exe 自身がインストーラーを兼ねる (`%LOCALAPPDATA%\Programs\Toieba`) |
| `src/Updater.cs` | 1 日 1 回 `version.json` を見て、新しい版があれば知らせる |
| `src/AppSettings.cs` | `%APPDATA%\Toieba\settings.json` (開くページの URL と呼び出しキー) |
| `src/Native.cs` | Win32 の呼び出し (ホットキー・角丸・拡大率) |
| `src/Search.cs` | アプリ・設定ページ・フォルダ・ファイルを探して開く (アプリ版だけの機能) |
| `src/ShellIcons.cs` | エクスプローラーと同じアイコンを PNG にする。シェルの COM を呼ぶ STA のスレッドもここ |

## ビルド

.NET 10 SDK が必要。動かす PC には .NET 10 デスクトップ ランタイムと WebView2 ランタイム (Windows 11 は標準搭載) が要る。

```powershell
dotnet publish src -c Release -o dist    # dist\Toieba.exe ができる
```

公開前の Web 版をローカルで試すとき:

```powershell
dist\Toieba.exe --url http://localhost:8765/monooki/toieba/ --show
```

開発用の引数: `--url <URL>` / `--hotkey <キー>` / `--show` (起動時に表示) / `--stay` (フォーカスが外れても閉じない) / `--devtools`

- `--install [--autostart] [--launch]` 画面なしでインストール / `--uninstall [--quiet]` アンインストール
- `--snapshot <フォルダ>` セットアップと設定の画面を PNG に書き出すだけ (見た目の確認用)

## ページとのやりとり

ページ (Web 版の `monooki/toieba/app.js`) と本体 (`LauncherForm.cs`) は WebView2 のメッセージで話す。
本体は、設定した URL と同じオリジンのページからの連絡しか受け付けない。

| 向き | type | 内容 |
| --- | --- | --- |
| ページ → 本体 | `ready` | 読み込み完了 |
| ページ → 本体 | `size` | 中身の高さ。ウィンドウをこの高さに合わせる |
| ページ → 本体 | `hide` | 閉じる |
| ページ → 本体 | `copy` | クリップボードに入れる文字 |
| ページ → 本体 | `timers` | 動いているタイマー。終了の通知は本体が出す |
| ページ → 本体 | `theme` | 背景と枠の色 |
| ページ → 本体 | `appSettings` | アプリの設定画面を開く |
| ページ → 本体 | `quit` | アプリを終了 |
| ページ → 本体 | `search` | `{ q, seq, files }` で探す。files: 0 = アプリなどだけ / 1 = ファイルも少し / 2 = ファイルだけ |
| ページ → 本体 | `launch` | `{ id, reveal }` 候補を開く (reveal ならエクスプローラーで場所を表示) |
| ページ → 本体 | `hideFound` | `{ id }` その候補を次から出さない (`SearchHidden` に足す。設定画面で戻せる) |
| 本体 → ページ | `hello` | 実際に使っている呼び出しキー・バージョン・`features` (できること。いまは `["launch"]`)・`launch.web` (「ウェブで検索」を出すか)・`launch.filePrefix` (ファイルだけを探す合図)・`launch.hide` (Ctrl+Delete で候補を隠せるか)。設定画面で変えたら送り直す |
| 本体 → ページ | `shown` | ウィンドウを出した (入力欄にフォーカスする) |
| 本体 → ページ | `found` | `{ seq, items: [{ id, kind, name, sub, icon, reveal }] }` 見つかったもの。ファイルも探すときは、アプリなどだけで 1 回、ファイルも入れてもう 1 回返す |
| 本体 → ページ | `launchFailed` | 開けなかった (`name`, `error`) |

### アプリ・ファイル検索

- ページに渡すのは候補の番号 (`id`) だけで、パスなどの実体は本体が持つ。ページから好きなパスやコマンドを開かせることはできない
- アプリは `shell:AppsFolder` (スタートの「すべてのアプリ」) を読む。数分に 1 回、呼び出したときに読み直す
- ファイルは Windows Search のインデックスに問い合わせる (`System.Data.OleDb`)。Windows Search が止まっている PC では、デスクトップ・ドキュメント・ダウンロードなどを浅く見て回る
- 開いた回数は `%APPDATA%\Toieba\usage.json` に残し、よく開くものを上に出す
- `features` に `launch` がない古いアプリでは、ページは何も出さない (Web 版を先に公開しても大丈夫)

## 新しいバージョンを出す (Releases)

1. `src/Toieba.csproj` の `<Version>` を上げる (例: `1.2.0`)
2. `CHANGELOG.md` の「未公開」を `## v1.2.0 — 日付` に書き換える
3. コミットして push
4. タグを付けて push する

   ```powershell
   git tag v1.2.0
   git push origin v1.2.0
   ```

5. GitHub Actions が自動で exe をビルドして、Releases に `Toieba.exe` と SHA-256 を載せる (数分)

タグの数字と `<Version>` がずれているとビルドが止まるので、1 と 4 は同じ数字にする。

### サイトのダウンロードページも更新するとき

インストール済みのアプリは、サイトの `monooki/toieba-windows/version.json` を見て更新を知らせる。
Releases の `Toieba.exe` をサイトの `monooki/toieba-windows/Toieba.exe` に置き換え、
`version.json` の `version` と、ダウンロードページ (`index.html`) の表記・SHA-256 を合わせて直す。
