# QuickDrop 2.1.0 クイックガイド

[English](../README.md) · [**ダウンロード**](https://request10hour.github.io/rustdesk-quickdrop/ja/#downloads) · [互換性とテスト結果](compatibility.md)

QuickDrop は RustDesk 用の非公式ツールです。ファイル名を含むフルパスを貼り付けるだけで、QuickDrop から直接ファイルを転送できます。RustDesk のファイル転送画面を開く必要はありません。マウスやキーボードのマクロも使いません。

> 公式の RustDesk 1.5.5 デスクトップ版が必要です。接続前にインストール済みのコアを照合します。 [リリース情報](https://github.com/request10hour/rustdesk-quickdrop/releases/tag/v2.1.0)

## 準備

- **Windows** · EXE をそのまま起動するか、MSI で自分のアカウントにインストールします。RustDesk と同じ CPU 向けを選びます。.NET Framework は x64 では 4.8、ARM64 では 4.8.1 が必要です。
- **Linux** · パッケージをインストールして quickdrop を実行します。圧縮版は展開後に ./QuickDrop/quickdrop を実行します。Python 3.9 以上と Tk 8.6 以上が必要です。quickdrop --doctor で互換性を確認できます。
- **macOS** · Intel と Apple Silicon 共通の ZIP です。アプリケーションフォルダーに RustDesk を置き、python.org から CPU に合う Tk 付き Python をインストールしてください。Mac 実機では未検証です。署名と公証がないため macOS が起動をブロックする場合があります。

未署名のため、実行前に SHA-256 を確認してください。 [SHA-256](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/SHA256SUMS.txt)

## 接続先を選ぶ

QuickDrop でセッションを選びます。Linux や macOS で接続先の名前が表示されない場合は、RustDesk の数字の ID を入力できます。

RustDesk で相手の端末に接続し、QuickDrop のセッションメニューから端末を選びます。QuickDrop は RustDesk のウィンドウ名やタブ名を読み取り、数字の ID で接続先を識別します。`ID@ホスト名` にも対応していますが、別名は使えません。表示言語は同じメニューの **言語** で変更できます。白い余白をドラッグするとウィンドウが移動します。

ファイル転送には、相手の許可を得た専用の接続を別途開きます。RustDesk コアが保存済みのログイン情報を使う場合や、パスワード、認証コード、相手の承認が必要な場合があります。QuickDrop は保存済みの認証情報を直接読み取らず、入力されたパスワードや認証コードも保存しません。

## ファイルを受け取る

リモートのフルパス（例 `/home/demo/exports/cover.png`）を貼り付け、**受信** をクリックします。初回に選んだ PC 上の保存先は次回の起動後も有効です。ボタンには最後のフォルダー名が表示されます。マウスポインターを合わせるとフルパスを確認でき、クリックすると保存先を変更できます。

## この PC から送る

Windows ではエクスプローラーからドラッグできます。Linux と macOS ではパス欄を右クリックして、ファイルまたはフォルダーを選べます。 初回は **送信** をクリックし、表示された欄にリモートの既存フォルダーのフルパス（例 `/home/demo/inbox`）を入力します。もう一度 **送信** をクリックしてください。送信先は QuickDrop を終了するまで端末ごとに記憶されます。変更するには **送信** を右クリックします。

## 複数項目の転送とキャンセル

- パスは 1 行に 1 件ずつ貼り付けます。サブフォルダー、隠しファイルや隠しフォルダー、空のフォルダーも転送されます。
- 上書きやフォルダーの統合は行いません。同名の項目は保存先を変えてください。リンクや Windows で使えない名前は転送できません。
- 進捗は QuickDrop に表示されます。**Esc** を押すと転送中の項目と待機中の項目をキャンセルします。転送済みの項目は残り、リモート側に転送途中のデータが残る場合もあります。

## 互換性

RustDesk とは独立した非公式プロジェクトです。 公式の RustDesk 1.5.5 デスクトップ版が必要です。接続前にインストール済みのコアを照合します。 [RustDesk 1.5.5](https://github.com/rustdesk/rustdesk/releases/tag/1.5.5) · [SHA-256](compatibility.md)
