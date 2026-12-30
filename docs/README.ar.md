# KShell UI

<div dir="rtl">

[English](../README.md) · [Português](README.pt.md) · [Español](README.es.md) · [Français](README.fr.md) · [Italiano](README.it.md) · [Deutsch](README.de.md) · [Русский](README.ru.md) · [简体中文](README.zh.md) · [हिन्दी](README.hi.md) · **العربية** · [বাংলা](README.bn.md) · [Bahasa Indonesia](README.id.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

يستبدل KShell UI واجهة Windows بشريط مهام وقائمة ابدأ وسطح مكتب ومستكشف ملفات وإعدادات خاصة به، على نمط Windows 11. ويتضمن Universal Store للبحث عن التطبيقات وتثبيتها وتحديثها وإزالتها من Winget وChocolatey وScoop وغيرها.

**مدير المهام.** يتضمن أيضًا مدير مهام خاصًا به، وهو برنامج منفصل بمظهر مدير Windows 11 ويعمل كذلك على Windows 10. يُفتح بـ Ctrl+Alt+Del و Ctrl+Shift+Esc. لا يُعدَّل ملف Windows، ويعود المدير الأصلي عند إلغاء التثبيت.

**يحل محل Explorer.** في الوضع الكامل لا يبقى شريط المهام وابدأ والبحث الأصلية قيد التشغيل، ليصبح الكمبيوتر أسرع ويستهلك ذاكرة أقل. على كمبيوتر المؤلف أصبح تسجيل الدخول أسرع بنحو 4 مرات، وما كان يستغرق ثواني صار يفتح فورًا، وتستهلك الواجهة أقل من نصف الذاكرة. تختلف النتيجة من جهاز إلى آخر.

**تم الاختبار على:**
- KShell UI: على Windows 10 IoT Enterprise LTSC (21H2, build 19044) وعلى Windows 11 IoT Enterprise LTSC (24H2, build 26100)
- Universal Store: على الإصدارين نفسيهما

## تنزيل

- [KShell-UI-Setup-3.0.2.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-3.0.2.exe): كل شيء
- [Universal-Store-Setup-3.0.2.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-3.0.2.exe): المتجر فقط

**بعد التثبيت، سجّل الخروج من Windows ثم سجّل الدخول مرة أخرى.** هذا ضروري ليحل KShell UI محل الواجهة الأصلية.

## مهم

في الوضع الكامل تتوقف تطبيقات Microsoft Store والإعدادات الأصلية وإشعارات الشاشة وWindows + V عن العمل.

## العودة

للعودة، انقر بزر الماوس الأيمن على مساحة فارغة من الشريط أو استخدم اختصار العودة إلى Windows الأصلي. لا يُحذف أي شيء من Windows. إذا بقيت الشاشة فارغة، اضغط Ctrl+Shift+Esc وشغّل `explorer.exe`.

## التوقيع والمسؤول

تحمل البرامج توقيعًا أنشأه المؤلف بنفسه، لذلك قد يعرض SmartScreen تحذيرًا. يضيف المثبّت هذه الشهادة (لتوقيع البرامج فقط) إلى الجهات الموثوقة في الكمبيوتر، وتزيلها إزالة التثبيت. تعمل البرامج كمسؤول.

## الترخيص

MIT. استخدمه وعدّله وبعه وشاركه بحرية. فقط احتفظ بنسبة العمل إلى @kauan_prog ونص الترخيص.

</div>

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
