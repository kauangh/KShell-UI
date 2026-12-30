# KShell UI

[English](../README.md) · [Português](README.pt.md) · [Español](README.es.md) · [Français](README.fr.md) · [Italiano](README.it.md) · [Deutsch](README.de.md) · [Русский](README.ru.md) · **简体中文** · [हिन्दी](README.hi.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Bahasa Indonesia](README.id.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

KShell UI 用自己的任务栏、开始菜单、桌面、文件资源管理器和设置替换 Windows 界面，风格与 Windows 11 相近。内含 Universal Store，可搜索、安装、更新和删除来自 Winget、Chocolatey、Scoop 等的应用。

**任务管理器。** 还自带任务管理器，它是独立程序，外观与 Windows 11 的相同，也可在 Windows 10 上使用。按 Ctrl+Alt+Del 或 Ctrl+Shift+Esc 即可打开。Windows 的文件不会被修改，卸载后恢复原来的任务管理器。

**它取代资源管理器。** 在完整模式下，原来的任务栏、开始和搜索不会继续运行，目的是让电脑更快、占用更少内存。在作者的电脑上，登录速度约为原来的 4 倍，过去需要几秒才能打开的内容现在立即打开，界面占用的内存不到原来的一半。效果因电脑而异。

**测试环境:**
- KShell UI: 在 Windows 10 IoT Enterprise LTSC (21H2, build 19044) 和 Windows 11 IoT Enterprise LTSC (24H2, build 26100) 上
- Universal Store: 在同样的两个版本上

## 下载

- [KShell-UI-Setup-3.0.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-3.0.0.exe): 全部
- [Universal-Store-Setup-3.0.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-3.0.0.exe): 仅商店

**安装完成后，请注销 Windows 并重新登录。** 只有这样，KShell UI 才能取代原来的界面。

## 重要

在完整模式下，Microsoft Store 应用、原来的设置、屏幕通知和 Windows + V 将无法使用。

## 恢复原版

要恢复，请右键单击任务栏空白处，或使用返回原版 Windows 的快捷方式。不会删除 Windows 的任何内容。如果屏幕为空，请按 Ctrl+Shift+Esc 并运行 `explorer.exe`。

## 签名与管理员

程序使用作者自制的签名，因此 SmartScreen 可能会显示警告。安装程序会把该证书（仅用于代码签名）加入电脑的受信任机构，卸载时会移除。程序以管理员身份运行。

## 许可证

MIT。可自由使用、修改、出售和分享，只需保留对 @kauan_prog 的署名和许可证文本。

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
