# KShell UI

[English](../README.md) · [Português](README.pt.md) · [Español](README.es.md) · [Français](README.fr.md) · [Italiano](README.it.md) · [Deutsch](README.de.md) · [Русский](README.ru.md) · [简体中文](README.zh.md) · [हिन्दी](README.hi.md) · [العربية](README.ar.md) · **বাংলা** · [Bahasa Indonesia](README.id.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

KShell UI উইন্ডোজের ইন্টারফেসের বদলে Windows 11-এর ধাঁচে নিজস্ব টাস্কবার, স্টার্ট মেনু, ডেস্কটপ, ফাইল এক্সপ্লোরার ও সেটিংস দেয়। সঙ্গে আছে Universal Store, যা Winget, Chocolatey, Scoop ও অন্যান্য থেকে অ্যাপ খোঁজে, ইনস্টল, আপডেট ও অপসারণ করে।

**টাস্ক ম্যানেজার।** এতে নিজস্ব টাস্ক ম্যানেজারও আছে, যা Windows 11-এর মতো দেখতে একটি আলাদা প্রোগ্রাম এবং Windows 10-এও চলে। Ctrl+Alt+Del ও Ctrl+Shift+Esc দিয়ে খোলে। Windows-এর ফাইল বদলানো হয় না, আর আনইনস্টল করলে মূলটি ফিরে আসে।

**এটি Explorer-এর জায়গা নেয়।** পূর্ণ মোডে আসল টাস্কবার, স্টার্ট ও সার্চ চালু থাকে না, যাতে কম্পিউটার দ্রুত হয় ও কম RAM লাগে। লেখকের PC-তে সাইন-ইন প্রায় ৪ গুণ দ্রুত হয়েছে, যা খুলতে কয়েক সেকেন্ড লাগত তা এখন সঙ্গে সঙ্গে খোলে, আর ইন্টারফেস অর্ধেকেরও কম RAM নেয়। ফল PC ভেদে আলাদা হয়।

**পরীক্ষিত:**
- KShell UI: Windows 10 IoT Enterprise LTSC (21H2, build 19044) এবং Windows 11 IoT Enterprise LTSC (24H2, build 26100)-এ
- Universal Store: ওই একই দুটি সংস্করণে

## ডাউনলোড

- [KShell-UI-Setup-3.1.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-3.1.0.exe): সবকিছু
- [Universal-Store-Setup-3.1.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-3.1.0.exe): শুধু স্টোর

**ইনস্টল করার পর Windows থেকে সাইন আউট করে আবার সাইন ইন করুন।** মূল ইন্টারফেসের জায়গায় KShell UI আসার জন্য এটি জরুরি।

## গুরুত্বপূর্ণ

পূর্ণ মোডে Microsoft Store-এর অ্যাপ, আসল সেটিংস, পর্দার বিজ্ঞপ্তি ও Windows + V কাজ করে না।

## ফিরে যাওয়া

ফিরে যেতে টাস্কবারের ফাঁকা জায়গায় ডান ক্লিক করুন বা আসল Windows-এ ফেরার শর্টকাট ব্যবহার করুন। Windows-এর কিছুই মোছা হয় না। পর্দা ফাঁকা থাকলে Ctrl+Shift+Esc চেপে `explorer.exe` চালান।

## স্বাক্ষর ও প্রশাসক

প্রোগ্রামগুলোতে লেখকের নিজের তৈরি স্বাক্ষর আছে, তাই SmartScreen সতর্কতা দেখাতে পারে। ইনস্টলার এই সার্টিফিকেট (শুধু কোড সাইনিং) কম্পিউটারের বিশ্বস্ত কর্তৃপক্ষে যোগ করে, আনইনস্টল করলে তা সরে যায়। প্রোগ্রামগুলো প্রশাসক হিসেবে চলে।

## লাইসেন্স

MIT. স্বাধীনভাবে ব্যবহার, পরিবর্তন, বিক্রি ও শেয়ার করুন। শুধু @kauan_prog-এর কৃতিত্ব ও লাইসেন্সের পাঠ রাখুন।

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
