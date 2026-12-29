# KShell UI

[English](../README.md) · [Português](README.pt.md) · [Español](README.es.md) · [Français](README.fr.md) · [Italiano](README.it.md) · [Deutsch](README.de.md) · **Русский** · [简体中文](README.zh.md) · [हिन्दी](README.hi.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Bahasa Indonesia](README.id.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

KShell UI заменяет интерфейс Windows собственными панелью задач, меню «Пуск», рабочим столом, проводником и параметрами в стиле Windows 11. В комплекте Universal Store: поиск, установка, обновление и удаление приложений из Winget, Chocolatey, Scoop и других источников.

**Он работает вместо Проводника.** В полном режиме исходные панель, «Пуск» и «Поиск» не остаются запущенными, чтобы компьютер работал быстрее и расходовал меньше ОЗУ. На ПК автора вход в систему стал примерно в 4 раза быстрее, то, что открывалось несколько секунд, открывается мгновенно, а интерфейс занимает менее половины прежнего объёма ОЗУ. На других ПК результат может отличаться.

**Проверено на:**
- KShell UI: на Windows 10 IoT Enterprise LTSC (21H2, build 19044) и на Windows 11 IoT Enterprise LTSC (24H2, build 26100)
- Universal Store: на тех же двух версиях

## Скачать

- [KShell-UI-Setup-2.9.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-2.9.0.exe): всё
- [Universal-Store-Setup-2.9.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-2.9.0.exe): только магазин

**После установки выйдите из учётной записи Windows и войдите снова.** Это нужно, чтобы KShell UI заменил исходный интерфейс.

## Важно

В полном режиме перестают работать приложения Microsoft Store, исходные Параметры, уведомления на экране и Windows + V.

## Как вернуться

Чтобы вернуться, щёлкните правой кнопкой по пустому месту панели или используйте ярлык возврата к обычной Windows. Из Windows ничего не удаляется. Если экран пуст, нажмите Ctrl+Shift+Esc и запустите `explorer.exe`.

## Подпись и права администратора

Программы подписаны сертификатом самого автора, поэтому SmartScreen может показать предупреждение. Установщик добавляет этот сертификат (только для подписи кода) в доверенные центры компьютера, а удаление программы убирает его. Программы работают с правами администратора.

## Лицензия

MIT. Свободно используйте, изменяйте, продавайте и распространяйте. Сохраните лишь указание автора @kauan_prog и текст лицензии.

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
