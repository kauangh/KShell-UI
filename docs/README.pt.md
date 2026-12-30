# KShell UI

[English](../README.md) · **Português** · [Español](README.es.md) · [Français](README.fr.md) · [Italiano](README.it.md) · [Deutsch](README.de.md) · [Русский](README.ru.md) · [简体中文](README.zh.md) · [हिन्दी](README.hi.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Bahasa Indonesia](README.id.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

O KShell UI substitui a interface do Windows por barra de tarefas, menu Iniciar, área de trabalho, explorador de arquivos e Configurações próprios, no estilo do Windows 11. Vem com a Universal Store, que procura, instala, atualiza e remove programas do Winget, Chocolatey, Scoop e outros.

**Gerenciador de Tarefas.** Também traz um Gerenciador de Tarefas próprio, um programa separado, com a cara do Windows 11 e que funciona também no Windows 10. Abre com Ctrl+Alt+Del e Ctrl+Shift+Esc. O arquivo do Windows não é alterado, e o original volta ao desinstalar.

**Ele fica no lugar do Explorer.** No modo completo, a barra, o Iniciar e o Pesquisar originais não ficam abertos, para deixar o computador mais rápido e gastar menos RAM. No PC do autor, entrar na conta ficou cerca de 4 vezes mais rápido, o que levava alguns segundos para abrir passou a abrir na hora e a interface gasta menos da metade da RAM. O resultado varia de um PC para outro.

**Testado em:**
- KShell UI: no Windows 10 IoT Enterprise LTSC (21H2, build 19044) e no Windows 11 IoT Enterprise LTSC (24H2, build 26100)
- Universal Store: nessas mesmas duas versões

## Baixar

- [KShell-UI-Setup-3.1.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-3.1.0.exe): tudo
- [Universal-Store-Setup-3.1.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-3.1.0.exe): só a loja

**Depois de instalar, saia da conta do Windows (logoff) e entre de novo.** Isso é necessário para o KShell UI ficar no lugar da interface original.

## Importante

No modo completo, param de funcionar os aplicativos da Microsoft Store, as Configurações originais, os avisos na tela e o Windows + V.

## Como voltar

Para voltar, use o botão direito em um espaço vazio da barra ou o atalho “Voltar ao Windows original”. Nada do Windows é apagado. Se a tela ficar vazia, aperte Ctrl+Shift+Esc e execute `explorer.exe`.

## Assinatura e administrador

Os programas têm uma assinatura feita pelo próprio autor, então o SmartScreen pode mostrar um aviso. O instalador coloca esse certificado (só para assinar programas) nas autoridades confiáveis do computador, e desinstalar remove. Os programas rodam como administrador.

## Licença

MIT. Pode usar, mudar, vender e compartilhar à vontade. Só mantenha os créditos a @kauan_prog e o texto da licença.

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
