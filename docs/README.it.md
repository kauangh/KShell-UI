# KShell UI

[English](../README.md) · [Português](README.pt.md) · [Español](README.es.md) · [Français](README.fr.md) · **Italiano** · [Deutsch](README.de.md) · [Русский](README.ru.md) · [简体中文](README.zh.md) · [हिन्दी](README.hi.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Bahasa Indonesia](README.id.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

KShell UI sostituisce l'interfaccia di Windows con barra delle applicazioni, menu Start, desktop, esplora file e Impostazioni propri, nello stile di Windows 11. Include Universal Store, che cerca, installa, aggiorna e rimuove app da Winget, Chocolatey, Scoop e altri.

**Gestione attività.** Include anche una propria Gestione attività, un programma separato con l'aspetto di quella di Windows 11 che funziona anche su Windows 10. Si apre con Ctrl+Alt+Canc e Ctrl+Maiusc+Esc. Il file di Windows non viene modificato e l'originale torna alla disinstallazione.

**Prende il posto di Esplora risorse.** In modalità completa la barra, Start e Cerca originali non restano aperti, per rendere il computer più veloce e usare meno RAM. Sul PC dell'autore l'accesso è circa 4 volte più veloce, ciò che richiedeva alcuni secondi si apre all'istante e l'interfaccia usa meno della metà della RAM. Il risultato varia da PC a PC.

**Provato su:**
- KShell UI: su Windows 10 IoT Enterprise LTSC (21H2, build 19044) e su Windows 11 IoT Enterprise LTSC (24H2, build 26100)
- Universal Store: sulle stesse due versioni

## Scarica

- [KShell-UI-Setup-3.0.2.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-3.0.2.exe): tutto
- [Universal-Store-Setup-3.0.2.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-3.0.2.exe): solo lo store

**Dopo l'installazione, esci dall'account di Windows e accedi di nuovo.** È necessario perché KShell UI sostituisca l'interfaccia originale.

## Importante

In modalità completa smettono di funzionare le app del Microsoft Store, le Impostazioni originali, le notifiche sullo schermo e Windows + V.

## Tornare indietro

Per tornare indietro, fai clic destro su un punto vuoto della barra o usa il collegamento per tornare al Windows originale. Nulla di Windows viene eliminato. Se lo schermo resta vuoto, premi Ctrl+Maiusc+Esc ed esegui `explorer.exe`.

## Firma e amministratore

I programmi hanno una firma creata dall'autore, quindi SmartScreen può mostrare un avviso. Il programma di installazione aggiunge il certificato (solo firma del codice) alle autorità attendibili del computer e la disinstallazione lo rimuove. I programmi vengono eseguiti come amministratore.

## Licenza

MIT. Usalo, modificalo, vendilo e condividilo liberamente. Mantieni solo i crediti a @kauan_prog e il testo della licenza.

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
