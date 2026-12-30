# KShell UI

**English** · [Português](docs/README.pt.md) · [Español](docs/README.es.md) · [Français](docs/README.fr.md) · [Italiano](docs/README.it.md) · [Deutsch](docs/README.de.md) · [Русский](docs/README.ru.md) · [简体中文](docs/README.zh.md) · [हिन्दी](docs/README.hi.md) · [العربية](docs/README.ar.md) · [বাংলা](docs/README.bn.md) · [Bahasa Indonesia](docs/README.id.md) · [日本語](docs/README.ja.md) · [한국어](docs/README.ko.md)

KShell UI replaces the Windows interface with its own taskbar, Start menu, desktop, file explorer and Settings app, in the style of Windows 11. It includes Universal Store, which searches, installs, updates and removes apps from Winget, Chocolatey, Scoop and others.

**Task Manager.** It also brings its own Task Manager, a separate program that looks like the Windows 11 one and also works on Windows 10. It opens with Ctrl+Alt+Del and Ctrl+Shift+Esc. The Windows file is not changed, and the original comes back when you uninstall.

**It takes the place of Explorer.** In full mode the original taskbar, Start and Search are not left running, to make the computer faster and use less RAM. On the author's PC, signing in became about 4 times faster, menus and windows that took a few seconds now open instantly, and the interface uses less than half the RAM. Results vary from PC to PC.

**Tested on:**
- KShell UI: on Windows 10 IoT Enterprise LTSC (21H2, build 19044) and Windows 11 IoT Enterprise LTSC (24H2, build 26100)
- Universal Store: on the same two versions

## Download

- [KShell-UI-Setup-3.0.2.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-3.0.2.exe): everything
- [Universal-Store-Setup-3.0.2.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-3.0.2.exe): only the store

**After installing, sign out of Windows and sign back in.** This is required for KShell UI to replace the original interface.

## Important

In full mode, Microsoft Store apps, the original Settings, on-screen notifications and Windows + V stop working.

## Going back

To go back, right-click an empty area of the taskbar or use the “Back to original Windows” shortcut. Nothing from Windows is deleted. If the screen stays empty, press Ctrl+Shift+Esc and run `explorer.exe`.

## Signature and administrator

The programs carry a self-made signature, so SmartScreen may show a warning. The installer adds that certificate (code signing only) to the computer's trusted authorities, and uninstalling removes it. The programs run as administrator.

## License

MIT. Use, change, sell and share it freely. Just keep the credits to @kauan_prog and the license text.

## Building

See [docs/BUILD.md](docs/BUILD.md).

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
