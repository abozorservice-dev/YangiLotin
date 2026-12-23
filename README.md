<div align="center">

<img src="assets/logo-source.png" alt="YangiLotin Logo" width="118" />

# YangiLotin

**Eski o‘zbek lotinida yozavering, harflar real vaqtda yangi lotinga aylanadi: `ö`, `ğ`, `ş`, `ç`**

<p>
  <a href="https://github.com/abozorservice-dev/YangiLotin/releases/latest">
    <img src="https://img.shields.io/badge/Versiya-v1.0.1-FF3B30?style=for-the-badge" alt="Version" />
  </a>
  <a href="https://github.com/abozorservice-dev/YangiLotin/releases/latest/download/YangiLotin-macOS.dmg">
    <img src="https://img.shields.io/badge/macOS-Apple%20Silicon%20%26%20Intel-1C1C1E?style=for-the-badge&logo=apple&logoColor=white" alt="macOS" />
  </a>
  <a href="https://github.com/abozorservice-dev/YangiLotin/releases/latest/download/YangiLotin-Setup.exe">
    <img src="https://img.shields.io/badge/Windows-10%20%2F%2011-0078D4?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" />
  </a>
</p>

<br />

<img src="docs/preview.png" alt="YangiLotin ko‘rinishi" width="100%" />

</div>

---

## Yuklab olish (macOS va Windows)

O‘zingizning tizimingiz uchun faylni tanlab, 1 bosishda yuklab oling:

| Platforma | Fayl | Yuklab olish |
| :--- | :--- | :---: |
| **Windows 10 / 11 (O‘rnatuvchi)** | `YangiLotin-Setup.exe` | [**⬇️ Yuklab olish**](https://github.com/abozorservice-dev/YangiLotin/releases/latest/download/YangiLotin-Setup.exe) |
| **Windows 10 / 11 (Portable)** | `YangiLotin.exe` | [**⬇️ Yuklab olish**](https://github.com/abozorservice-dev/YangiLotin/releases/latest/download/YangiLotin.exe) |
| **macOS (M1 / M2 / M3 / M4 va Intel)** | `YangiLotin-macOS.dmg` | [**⬇️ Yuklab olish**](https://github.com/abozorservice-dev/YangiLotin/releases/latest/download/YangiLotin-macOS.dmg) |

> Barcha versiyalar: [GitHub Releases sahifasi](https://github.com/abozorservice-dev/YangiLotin/releases)

---

## Qanday ishlaydi?

Odatdagi eski lotin klaviaturangizda yozavering, **YangiLotin** harflarni bir zumda almashtiradi:

| Yozasiz | Natija | Bosh harf | Natija | Misol |
| :---: | :---: | :---: | :---: | :--- |
| `o'` | **ö** | `O'` | **Ö** | `o'zbek` → **özbek** |
| `g'` | **ğ** | `G'` | **Ğ** | `g'oya` → **ğoya** |
| `sh` | **ş** | `Sh` / `SH` | **Ş** | `shahar` → **şahar** |
| `ch` | **ç** | `Ch` / `CH` | **Ç** | `choy` → **çoy** |

---

## Asosiy imkoniyatlar

- **Hamma oynada ishlaydi**: Telegram, Chrome, Edge, Safari, Word, Notes, VS Code va boshqa istalgan dasturda ishlaydi.
- **Tezkor yoqish / o‘chirish**:
  - **Windows**: `Ctrl + Alt + L` (yoki soat yonidagi qizil **`Ş`** belgisi)
  - **macOS**: `Control + Option + L` (yoki yuqori menyu panelidagi qizil **`Ş`** belgisi)
- **Harfni orqaga qaytarish**: masalan inglizcha `show` yozayotganda `ş` bo‘lib qolsa, darhol 1 marta `Backspace` bossangiz yana `sh` ga qaytadi.
- **Kirill (rus) klaviaturasiga xalaqit bermaydi**: faqat lotin harflarida ishlaydi.
- **Dasturni istisno qilish**: xohlasangiz, menyudan istalgan dastur uchun 1 bosishda o‘chirib qo‘yishingiz mumkin.
- **100% maxfiy va oflayn**: yozganlaringiz hech qayerga saqlanmaydi va internetga yuborilmaydi.

---

## O‘rnatish yo‘riqnomasi

<div align="center">
  <img src="docs/install-preview.png" alt="Windows va macOS o‘rnatish ko‘rinishi" width="100%" />
</div>

### Windows 10 / 11

1. [**YangiLotin-Setup.exe**](https://github.com/abozorservice-dev/YangiLotin/releases/latest/download/YangiLotin-Setup.exe) faylini yuklab olib oching.
2. Agar ko‘k SmartScreen ogohlantirishi chiqsa: **«Подробнее» (More info)** → **«Выполнить в любом случае» (Run anyway)** ni bosing.
3. **«O‘rnatish»** → **«Tugatish»** tugmasini bosing.
4. Dastur ochiladi va soat yonida qizil **`Ş`** belgisi paydo bo‘ladi.

*(O‘chirish uchun: Windows Settings → Apps → YangiLotin → Uninstall.)*

### macOS (Apple Silicon va Intel)

1. [**YangiLotin-macOS.dmg**](https://github.com/abozorservice-dev/YangiLotin/releases/latest/download/YangiLotin-macOS.dmg) faylini yuklab olib oching.
2. **`YangiLotin.app`** ni **`Applications`** papkasiga tortib qo‘ying.
3. Birinchi marta ochganda Apple ogohlantirishi chiqsa:
   - **System Settings → Privacy & Security** bo‘limining pastida **«Open Anyway»** ni bosing (yoki Terminal’da: `xattr -cr /Applications/YangiLotin.app`).
4. Klaviatura ishlashi uchun 1 marta ruxsat bering:
   - **System Settings → Privacy & Security → Accessibility** bo‘limida **YangiLotin** ni yoqing.
5. Yuqori menyu panelida qizil **`Ş`** belgisi paydo bo‘ladi va darhol ishga tushadi.

---

## Manba koddan yig‘ish (Dasturchilar uchun)

**Windows** (qo‘shimcha dastur kerak emas, Windows ichidagi `.NET` kompilyatori ishlatiladi):
```powershell
.\windows\build.ps1
```

**macOS** (Universal `arm64` + `x86_64`, Xcode Command Line Tools yetarli):
```bash
chmod +x macos/build.sh
./macos/build.sh
```
