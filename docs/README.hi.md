# KShell UI

[English](../README.md) · [Português](README.pt.md) · [Español](README.es.md) · [Français](README.fr.md) · [Italiano](README.it.md) · [Deutsch](README.de.md) · [Русский](README.ru.md) · [简体中文](README.zh.md) · **हिन्दी** · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Bahasa Indonesia](README.id.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

KShell UI, Windows के इंटरफ़ेस की जगह अपना टास्कबार, स्टार्ट मेनू, डेस्कटॉप, फ़ाइल एक्सप्लोरर और सेटिंग्स लाता है, Windows 11 की शैली में। इसमें Universal Store भी है, जो Winget, Chocolatey, Scoop और अन्य से ऐप खोजता, इंस्टॉल, अपडेट और हटाता है।

**टास्क मैनेजर।** इसमें अपना टास्क मैनेजर भी है, जो Windows 11 जैसा दिखने वाला अलग प्रोग्राम है और Windows 10 पर भी चलता है। यह Ctrl+Alt+Del और Ctrl+Shift+Esc से खुलता है। Windows की फ़ाइल नहीं बदली जाती, और अनइंस्टॉल करने पर मूल मैनेजर लौट आता है।

**यह Explorer की जगह लेता है।** पूरे मोड में मूल टास्कबार, स्टार्ट और खोज चलते नहीं रहते, ताकि कंप्यूटर तेज़ हो और कम RAM ले। लेखक के PC पर साइन-इन लगभग 4 गुना तेज़ हुआ, जो चीज़ें कुछ सेकंड में खुलती थीं वे तुरंत खुलती हैं, और इंटरफ़ेस आधे से भी कम RAM लेता है। नतीजा हर PC पर अलग हो सकता है।

**परीक्षण:**
- KShell UI: Windows 10 IoT Enterprise LTSC (21H2, build 19044) और Windows 11 IoT Enterprise LTSC (24H2, build 26100) पर
- Universal Store: इन्हीं दो संस्करणों पर

## डाउनलोड

- [KShell-UI-Setup-3.1.1.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-3.1.1.exe): सब कुछ
- [Universal-Store-Setup-3.1.1.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-3.1.1.exe): केवल स्टोर

**इंस्टॉल करने के बाद Windows से साइन आउट करें और फिर से साइन इन करें।** KShell UI को मूल इंटरफ़ेस की जगह लेने के लिए यह ज़रूरी है।

## ज़रूरी

पूरे मोड में Microsoft Store के ऐप, मूल सेटिंग्स, स्क्रीन की सूचनाएँ और Windows + V काम नहीं करते।

## वापस जाना

वापस जाने के लिए टास्कबार की खाली जगह पर राइट-क्लिक करें या मूल Windows पर लौटने का शॉर्टकट इस्तेमाल करें। Windows का कुछ भी हटाया नहीं जाता। स्क्रीन खाली रहे तो Ctrl+Shift+Esc दबाकर `explorer.exe` चलाएँ।

## हस्ताक्षर और व्यवस्थापक

प्रोग्रामों पर लेखक का अपना बनाया हस्ताक्षर है, इसलिए SmartScreen चेतावनी दिखा सकता है। इंस्टॉलर यह प्रमाणपत्र (केवल कोड साइनिंग) कंप्यूटर की विश्वसनीय अथॉरिटी में जोड़ता है और अनइंस्टॉल करने पर हट जाता है। प्रोग्राम व्यवस्थापक के रूप में चलते हैं।

## लाइसेंस

MIT. इसे खुलकर इस्तेमाल करें, बदलें, बेचें और साझा करें। बस @kauan_prog का श्रेय और लाइसेंस का पाठ बनाए रखें।

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
