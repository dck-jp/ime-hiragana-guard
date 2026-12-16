# IMEひらがなガード

Windows 11 の新しい Microsoft IME で、変換キーを「IME-オン」、無変換キーを「IME-オフ」に割り当てていると、無変換で英字を打ったあとに変換キーを押しても、入力モードがひらがなに戻らず全角英数／半角英数のままになることがあります。

このツールはタスクトレイに常駐し、前面のウィンドウで IME がオンなのに変換モードが英数（`IME_CMODE_NATIVE` が立っていない状態）だったら、ひらがな（`IME_CMODE_NATIVE | IME_CMODE_FULLSHAPE`）へ書き換えます。IME がオフのときは何もしないので、無変換キーで英字を打つ使い方はそのまま残ります。

## 必要なもの

- Windows 10 / 11（x64）
- ビルドする場合は [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)（11.0.100 以降）

実行ファイルだけ使う場合、PC に .NET を入れておく必要はありません（自己完結の単一ファイルとして発行できます）。

## 使い方

![通知領域の「あ」アイコンと、右クリックで開くメニュー](screenshot.png)

1. `ImeHiraganaGuard.exe` を起動します。メインウィンドウは出ず、通知領域（タスクトレイ）に「あ」のアイコンが現れます。
2. アイコンを右クリックしてメニューを操作します。
   - **有効** … 補正のオン／オフ
   - **IMEオン時のみ補正**（初期値） … IME がオフからオンに切り替わったときだけ補正します。IME がオンのまま自分で英数に切り替えた場合は、触れません。
   - **常時補正** … IME がオンで英数モードになっているあいだ、繰り返しひらがなへ戻します。
   - **スタートアップに登録** … ログオン時に自動起動します（`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`）。
   - **終了**
3. 設定のうち「有効」と補正方法は `%LOCALAPPDATA%\ImeHiraganaGuard\settings.json` に保存されます。二重起動はしません（すでに動いている場合、後から起動した側はすぐに終了します）。

「IMEオン時のみ補正」では、このアプリを起動した直後の状態は補正しません。起動時点ですでに英数のまま IME がオンでも、次に IME をオフ→オンしたときに直します。すぐ直したいときは、いったん無変換→変換するか、「常時補正」に切り替えてください。

## ビルドと発行

開発ビルドは JIT のままです。配布用は Native AOT で、Windows 上で発行します。Native AOT は Windows 向けにクロスコンパイルできません。

```bash
# 開発ビルド
# RuntimeIdentifier を付けるときはソリューションではなくプロジェクトを指定してください
dotnet build src/ImeHiraganaGuard/ImeHiraganaGuard.csproj -c Release -r win-x64

# テスト
dotnet test ImeHiraganaGuard.slnx

# Native AOT（.NET ランタイムのインストールは不要）
dotnet publish src/ImeHiraganaGuard/ImeHiraganaGuard.csproj -c Release -r win-x64 -o artifacts/win-x64
```

発行先フォルダの `ImeHiraganaGuard.exe` がネイティブ実行ファイルです。発行先フォルダの `ImeHiraganaGuard.exe` 単体のみで動作・配布できます（付属 DLL は不要です）。

ターゲットフレームワークは `net11.0-windows` です。プロジェクトでは `PublishAot` と `EnableWindowsTargeting` を有効にしてあります。

## 動かないことがある場合（管理者権限のアプリ）

このツールは通常権限（`asInvoker`）で動きます。管理者権限で起動しているアプリ（インストール系のダイアログなど）には、Windows の UIPI（User Interface Privilege Isolation）でメッセージが届かないため、英数のまま直らないことがあります。そのウィンドウだけは、このツール自身を管理者として起動するか、手動でひらがなに戻してください。常時を管理者権限で動かすのはおすすめしません。

## 仕組み（概要）

約 200ms ごとに、前面ウィンドウ（`GetGUIThreadInfo` のフォーカス、取れなければ `GetForegroundWindow`）のデフォルト IME ウィンドウ（`ImmGetDefaultIMEWnd`）へ `WM_IME_CONTROL`（`0x283`）を送ります。

- `IMC_GETOPENSTATUS`（5）で IME のオン／オフ
- `IMC_GETCONVERSIONMODE`（1）で変換モード
- 英数なら `IMC_SETCONVERSIONMODE`（2）でひらがなへ

対象ウィンドウが応答しないときにトレイアプリごと固まるのを避けるため、実際の送信は `SendMessageTimeout`（100ms、`SMTO_ABORTIFHUNG`）を使っています。

## ライセンス

[MIT License](LICENSE) です。著作権表示とライセンス本文を残せば、利用・改変・再配布ができます。
