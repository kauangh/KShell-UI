# KShell UI

[English](../README.md) · [Português](README.pt.md) · [Español](README.es.md) · [Français](README.fr.md) · [Italiano](README.it.md) · [Deutsch](README.de.md) · [Русский](README.ru.md) · [简体中文](README.zh.md) · [हिन्दी](README.hi.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Bahasa Indonesia](README.id.md) · [日本語](README.ja.md) · **한국어**

KShell UI는 Windows 인터페이스를 Windows 11 스타일의 자체 작업 표시줄, 시작 메뉴, 바탕 화면, 파일 탐색기, 설정으로 바꿉니다. Winget, Chocolatey, Scoop 등의 앱을 검색, 설치, 업데이트, 제거하는 Universal Store도 포함됩니다.

**작업 관리자.** 자체 작업 관리자도 포함됩니다. Windows 11과 같은 모양의 별도 프로그램이며 Windows 10에서도 작동합니다. Ctrl+Alt+Del과 Ctrl+Shift+Esc로 열립니다. Windows 파일은 변경되지 않으며 제거하면 원래 관리자가 돌아옵니다.

**Explorer를 대신합니다.** 전체 모드에서는 원래 작업 표시줄, 시작, 검색이 계속 실행되지 않아 컴퓨터를 더 빠르게 하고 RAM을 덜 쓰도록 만들었습니다. 제작자의 PC에서는 로그인이 약 4배 빨라졌고, 몇 초 걸리던 것이 바로 열리며, 인터페이스의 RAM 사용량은 절반 아래로 줄었습니다. 결과는 PC마다 다릅니다.

**테스트 환경:**
- KShell UI: Windows 10 IoT Enterprise LTSC (21H2, build 19044) 및 Windows 11 IoT Enterprise LTSC (24H2, build 26100)
- Universal Store: 위와 같은 두 버전

## 다운로드

- [KShell-UI-Setup-3.0.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-3.0.0.exe): 전체
- [Universal-Store-Setup-3.0.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-3.0.0.exe): 스토어만

**설치 후 Windows에서 로그아웃했다가 다시 로그인하세요.** KShell UI가 원래 인터페이스를 대체하려면 필요합니다.

## 중요

전체 모드에서는 Microsoft Store 앱, 원래 설정, 화면 알림, Windows + V가 작동하지 않습니다.

## 되돌리기

되돌리려면 작업 표시줄의 빈 곳을 마우스 오른쪽 버튼으로 클릭하거나 원래 Windows로 돌아가는 바로 가기를 사용하세요. Windows의 어떤 것도 삭제되지 않습니다. 화면이 비어 있으면 Ctrl+Shift+Esc를 누르고 `explorer.exe`를 실행하세요.

## 서명과 관리자

프로그램 서명은 제작자가 직접 만든 것이라 SmartScreen 경고가 나타날 수 있습니다. 설치 프로그램은 이 인증서(코드 서명 전용)를 컴퓨터의 신뢰할 수 있는 기관에 추가하고, 제거하면 삭제합니다. 프로그램은 관리자 권한으로 실행됩니다.

## 라이선스

MIT. 자유롭게 사용, 수정, 판매, 공유할 수 있습니다. @kauan_prog 저작자 표시와 라이선스 문구만 유지하세요.

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
