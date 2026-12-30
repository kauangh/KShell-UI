# KShell UI

[English](../README.md) · [Português](README.pt.md) · [Español](README.es.md) · [Français](README.fr.md) · [Italiano](README.it.md) · [Deutsch](README.de.md) · [Русский](README.ru.md) · [简体中文](README.zh.md) · [हिन्दी](README.hi.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Bahasa Indonesia](README.id.md) · **日本語** · [한국어](README.ko.md)

KShell UI は、Windows の画面を Windows 11 風の独自のタスク バー、スタート メニュー、デスクトップ、ファイル エクスプローラー、設定に置き換えます。Winget、Chocolatey、Scoop などのアプリを検索、インストール、更新、削除できる Universal Store も含まれます。

**タスク マネージャー。** 独自のタスク マネージャーも付属します。Windows 11 風の独立したプログラムで、Windows 10 でも動作します。Ctrl+Alt+Del と Ctrl+Shift+Esc で開きます。Windows のファイルは変更されず、アンインストールすると元に戻ります。

**Explorer の代わりに動作します。** 完全モードでは元のタスク バー、スタート、検索が動き続けないため、パソコンを速くし、メモリの使用量を減らすことを目指しています。作者の PC では、サインインが約 4 倍速くなり、数秒かかっていたものがすぐに開き、画面まわりのメモリ使用量は半分以下になりました。効果は PC によって異なります。

**動作確認:**
- KShell UI: Windows 10 IoT Enterprise LTSC (21H2, build 19044) と Windows 11 IoT Enterprise LTSC (24H2, build 26100)
- Universal Store: 上記と同じ 2 つのバージョン

## ダウンロード

- [KShell-UI-Setup-3.0.2.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-3.0.2.exe): すべて
- [Universal-Store-Setup-3.0.2.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-3.0.2.exe): ストアのみ

**インストール後、Windows からサインアウトし、もう一度サインインしてください。** KShell UI が元の画面に置き換わるために必要です。

## 重要

完全モードでは、Microsoft Store アプリ、元の設定、画面上の通知、Windows + V が使えなくなります。

## 元に戻す

元に戻すには、タスク バーの空いている場所を右クリックするか、元の Windows に戻すショートカットを使います。Windows のものは何も削除されません。画面に何も出ない場合は Ctrl+Shift+Esc を押して `explorer.exe` を実行してください。

## 署名と管理者

プログラムの署名は作者自身が作成したものなので、SmartScreen の警告が出ることがあります。インストーラーはこの証明書（コード署名専用）をコンピューターの信頼された機関に追加し、アンインストール時に削除します。プログラムは管理者として動作します。

## ライセンス

MIT。自由に使用、変更、販売、共有できます。@kauan_prog のクレジットとライセンス文だけ残してください。

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
