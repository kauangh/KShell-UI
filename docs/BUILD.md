# Building

The code is C# 7 (WPF, .NET Framework 4.7.2+). It is built on Linux with `mcs`.

You need `mono-mcs`, `g++-mingw-w64-x86-64`, `g++-mingw-w64-i686`, `python3`, `osslsigncode` (only to sign) and the WPF reference assemblies from [Wine Mono](https://github.com/wine-mono/wine-mono).

```bash
export WPF_GAC=/path/to/wine-mono/lib/mono/gac   # has PresentationFramework, PresentationCore, WindowsBase and System.Xaml
instalador/build.sh
```

The results are `instalador/build/KShell-UI-Setup.exe` and `instalador/build/Universal-Store-Setup.exe`.

`D=-define:TESTE instalador/build.sh` builds a version with sample data, to run in Wine.

## Folders

| Folder | Contents |
|---|---|
| `casca` | Taskbar, Start menu, desktop and file explorer |
| `config` | Settings app, and code shared by the programs |
| `gerente` | Task Manager, a separate program |
| `unistore` | Universal Store |
| `instalador` | Both installers |
| `idiomas` | Translations, one line per text; `pt.txt` holds the originals |
| `assinatura` | Signing script and public certificate |

## Signing in a fork

The private key is not in this repository, so your build is not signed. Replace `assinatura/cert.pem` and `assinatura/cert.cer` with your own certificate and put its key in `assinatura/chave.pem`. The installer adds `cert.cer` to the computer's trusted authorities, so do not ship the original one with programs you signed yourself.

## Updates

About 40 seconds after sign-in, a short-lived process reads `downloads/versao.txt` from this repository and compares it with `config/src/Versao.cs`. Nothing else is sent. If the version there is newer, the user is asked whether to update. The installer is only run if its SHA-256 matches `versao.txt` and it is signed with the certificate whose SHA-256 is in `Versao.cs`; a fork needs to change that value and the address. The check can be turned off in Settings.

## Wi-Fi list and Location

On Windows 11 24H2, Windows may refuse the list of nearby networks to desktop programs while Location is off. The interface does not turn Location on and does not read it. In that case `config/src/Wifi.cs` runs `Interface.exe /redes` once in the system account, through a scheduled task that is deleted right after, and reads the list from it. The exchange files stay in the program folder, where only administrators can write.
