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
