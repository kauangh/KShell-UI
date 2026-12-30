# KShell UI

[English](../README.md) · [Português](README.pt.md) · [Español](README.es.md) · **Français** · [Italiano](README.it.md) · [Deutsch](README.de.md) · [Русский](README.ru.md) · [简体中文](README.zh.md) · [हिन्दी](README.hi.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Bahasa Indonesia](README.id.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

KShell UI remplace l'interface de Windows par ses propres barre des tâches, menu Démarrer, bureau, explorateur de fichiers et Paramètres, dans le style de Windows 11. Il inclut Universal Store, qui recherche, installe, met à jour et supprime des applications de Winget, Chocolatey, Scoop et d'autres.

**Gestionnaire des tâches.** Il apporte aussi son propre Gestionnaire des tâches, un programme séparé à l'aspect de celui de Windows 11, qui fonctionne aussi sur Windows 10. Il s'ouvre avec Ctrl+Alt+Suppr et Ctrl+Maj+Échap. Le fichier de Windows n'est pas modifié et l'original revient à la désinstallation.

**Il prend la place de l'Explorateur.** En mode complet, la barre, Démarrer et Recherche d'origine ne restent pas ouverts, pour rendre l'ordinateur plus rapide et utiliser moins de RAM. Sur le PC de l'auteur, l'ouverture de session est environ 4 fois plus rapide, ce qui prenait quelques secondes s'ouvre instantanément et l'interface utilise moins de la moitié de la RAM. Le résultat varie d'un PC à l'autre.

**Testé sur:**
- KShell UI: sur Windows 10 IoT Enterprise LTSC (21H2, build 19044) et sur Windows 11 IoT Enterprise LTSC (24H2, build 26100)
- Universal Store: sur ces deux mêmes versions

## Télécharger

- [KShell-UI-Setup-3.1.1.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-3.1.1.exe): tout
- [Universal-Store-Setup-3.1.1.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-3.1.1.exe): la boutique seule

**Après l'installation, déconnectez-vous de Windows puis reconnectez-vous.** C'est nécessaire pour que KShell UI remplace l'interface d'origine.

## Important

En mode complet, les applications du Microsoft Store, les Paramètres d'origine, les notifications à l'écran et Windows + V ne fonctionnent plus.

## Revenir en arrière

Pour revenir, faites un clic droit sur un espace vide de la barre ou utilisez le raccourci de retour au Windows d'origine. Rien n'est supprimé de Windows. Si l'écran reste vide, appuyez sur Ctrl+Maj+Échap et lancez `explorer.exe`.

## Signature et administrateur

Les programmes portent une signature créée par l'auteur ; SmartScreen peut donc afficher un avertissement. Le programme d'installation ajoute ce certificat (signature de code uniquement) aux autorités de confiance de l'ordinateur, et la désinstallation le retire. Les programmes s'exécutent en tant qu'administrateur.

## Licence

MIT. Utilisez, modifiez, vendez et partagez librement. Conservez seulement les crédits à @kauan_prog et le texte de la licence.

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
