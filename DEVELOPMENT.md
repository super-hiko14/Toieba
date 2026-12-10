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
| `src/SettingsForm.cs` | トレイの「設定」画面 (呼び出しキー・起動時に開始・更新の確認) |
| `src/SetupForm.cs` / `src/Installer.cs` | exe 自身がインストーラーを兼ねる (`%LOCALAPPDATA%\Programs\Toieba`) |
| `src/Updater.cs` | 1 日 1 回 `version.json` を見て、新しい版があれば知らせる |
| `src/AppSettings.cs` | `%APPDATA%\Toieba\settings.json` (開くページの URL と呼び出しキー) |
| `src/Native.cs` | Win32 の呼び出し (ホットキー・角丸・拡大率) |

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
| 本体 → ページ | `hello` | 実際に使っている呼び出しキーとバージョン |
| 本体 → ページ | `shown` | ウィンドウを出した (入力欄にフォーカスする) |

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
