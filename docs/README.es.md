# KShell UI

[English](../README.md) · [Português](README.pt.md) · **Español** · [Français](README.fr.md) · [Italiano](README.it.md) · [Deutsch](README.de.md) · [Русский](README.ru.md) · [简体中文](README.zh.md) · [हिन्दी](README.hi.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Bahasa Indonesia](README.id.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

KShell UI sustituye la interfaz de Windows por su propia barra de tareas, menú Inicio, escritorio, explorador de archivos y Configuración, al estilo de Windows 11. Incluye Universal Store, que busca, instala, actualiza y quita aplicaciones de Winget, Chocolatey, Scoop y otros.

**Administrador de tareas.** También trae su propio Administrador de tareas, un programa aparte con el aspecto del de Windows 11 que también funciona en Windows 10. Se abre con Ctrl+Alt+Supr y Ctrl+Mayús+Esc. El archivo de Windows no se modifica y el original vuelve al desinstalar.

**Ocupa el lugar del Explorador.** En modo completo, la barra, Inicio y Búsqueda originales no quedan abiertos, para que el equipo vaya más rápido y use menos RAM. En el PC del autor, iniciar sesión es unas 4 veces más rápido, lo que tardaba unos segundos ahora se abre al instante y la interfaz usa menos de la mitad de RAM. El resultado varía según el PC.

**Probado en:**
- KShell UI: en Windows 10 IoT Enterprise LTSC (21H2, build 19044) y en Windows 11 IoT Enterprise LTSC (24H2, build 26100)
- Universal Store: en esas mismas dos versiones

## Descargar

- [KShell-UI-Setup-3.1.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-3.1.0.exe): todo
- [Universal-Store-Setup-3.1.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-3.1.0.exe): solo la tienda

**Después de instalar, cierra la sesión de Windows y vuelve a iniciarla.** Es necesario para que KShell UI reemplace la interfaz original.

## Importante

En modo completo dejan de funcionar las aplicaciones de Microsoft Store, la Configuración original, los avisos en pantalla y Windows + V.

## Cómo volver

Para volver, haz clic derecho en un espacio vacío de la barra o usa el acceso directo para volver al Windows original. No se borra nada de Windows. Si la pantalla queda vacía, pulsa Ctrl+Shift+Esc y ejecuta `explorer.exe`.

## Firma y administrador

Los programas llevan una firma creada por el propio autor, así que SmartScreen puede mostrar un aviso. El instalador añade ese certificado (solo para firmar programas) a las autoridades de confianza del equipo, y al desinstalar se quita. Los programas se ejecutan como administrador.

## Licencia

MIT. Úsalo, cámbialo, véndelo y compártelo libremente. Solo conserva los créditos a @kauan_prog y el texto de la licencia.

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
