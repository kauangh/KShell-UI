# KShell UI

[English](../README.md) · [Português](README.pt.md) · [Español](README.es.md) · [Français](README.fr.md) · [Italiano](README.it.md) · [Deutsch](README.de.md) · [Русский](README.ru.md) · [简体中文](README.zh.md) · [हिन्दी](README.hi.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · **Bahasa Indonesia** · [日本語](README.ja.md) · [한국어](README.ko.md)

KShell UI menggantikan antarmuka Windows dengan bilah tugas, menu Mulai, desktop, penjelajah file, dan Pengaturan sendiri bergaya Windows 11. Dilengkapi Universal Store untuk mencari, menginstal, memperbarui, dan menghapus aplikasi dari Winget, Chocolatey, Scoop, dan lainnya.

**Pengelola Tugas.** Tersedia juga Pengelola Tugas sendiri, program terpisah yang tampilannya seperti Windows 11 dan juga berjalan di Windows 10. Terbuka dengan Ctrl+Alt+Del dan Ctrl+Shift+Esc. File Windows tidak diubah, dan yang asli kembali saat dihapus.

**Ia menempati posisi Explorer.** Dalam mode penuh, bilah tugas, Mulai, dan Pencarian asli tidak tetap berjalan, agar komputer lebih cepat dan memakai lebih sedikit RAM. Di PC pembuatnya, masuk ke akun menjadi sekitar 4 kali lebih cepat, hal yang tadinya perlu beberapa detik kini langsung terbuka, dan antarmuka memakai kurang dari setengah RAM. Hasilnya berbeda di tiap PC.

**Diuji di:**
- KShell UI: di Windows 10 IoT Enterprise LTSC (21H2, build 19044) dan Windows 11 IoT Enterprise LTSC (24H2, build 26100)
- Universal Store: di dua versi yang sama

## Unduh

- [KShell-UI-Setup-3.1.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-3.1.0.exe): semuanya
- [Universal-Store-Setup-3.1.0.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-3.1.0.exe): hanya toko

**Setelah menginstal, keluar dari akun Windows lalu masuk lagi.** Ini diperlukan agar KShell UI menggantikan antarmuka asli.

## Penting

Dalam mode penuh, aplikasi Microsoft Store, Pengaturan asli, notifikasi layar, dan Windows + V berhenti berfungsi.

## Kembali ke asli

Untuk kembali, klik kanan ruang kosong di bilah tugas atau gunakan pintasan kembali ke Windows asli. Tidak ada bagian Windows yang dihapus. Jika layar kosong, tekan Ctrl+Shift+Esc dan jalankan `explorer.exe`.

## Tanda tangan dan administrator

Program memakai tanda tangan buatan pembuatnya sendiri, jadi SmartScreen mungkin menampilkan peringatan. Penginstal menambahkan sertifikat itu (hanya untuk penandatanganan kode) ke otoritas tepercaya komputer, dan penghapusan instalasi mencabutnya. Program berjalan sebagai administrator.

## Lisensi

MIT. Bebas digunakan, diubah, dijual, dan dibagikan. Cukup pertahankan kredit kepada @kauan_prog dan teks lisensinya.

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
