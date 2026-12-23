# YangiLotin (macOS va Windows)

Eski o‘zbek lotin alifbosida odatdagidek yozavering, **YangiLotin** harflarni real vaqtda yangi lotin alifbosiga avtomatik aylantiradi:

| Yozasiz | Natija | Bosh harf | Natija |
| :--- | :---: | :--- | :---: |
| `o'` | **ö** | `O'` | **Ö** |
| `g'` | **ğ** | `G'` | **Ğ** |
| `sh` | **ş** | `Sh` / `SH` | **Ş** |
| `ch` | **ç** | `Ch` / `CH` | **Ç** |

## Imkoniyatlar

- **Tezkor yoqish / o‘chirish**:
  - **macOS**: `Control + Option + L` (yoki yuqori menyu panelidagi `Ş` belgisi)
  - **Windows**: `Ctrl + Alt + L` (yoki soat yonidagi `Ş` belgisi)
- **Backspace bilan qaytarish**: masalan inglizcha `show` yozayotganda `ş` chiqsa, darhol `Backspace` bossangiz `sh` ga qaytadi (menyudan o‘chirib-yoqish mumkin).
- **Dasturlarni istisno qilish**: Terminal, VS Code, Xcode, IntelliJ, PowerShell kabi dasturlarda sukut bo‘yicha o‘chiq; istalgan dasturni menyudan 1 bosishda istisno qilish mumkin.
- **Xavfsiz**: parol maydonlari va brauzer manzil satrida (URL bar) ishlamaydi; rus/kirill klaviaturasiga xalaqit bermaydi; hech qanday matn saqlanmaydi va internetga yuborilmaydi.

---

## Windows uchun ishlatish (tayyor!)

Tayyor yig‘ilgan fayllar `dist/` papkasida:
- `dist/YangiLotin-Setup.exe`: to‘liq Windows o‘rnatuvchisi (avtostart, Ish stoli yorlig‘i va O‘chirish bilan)
- `dist/YangiLotin.exe`: o‘rnatmasdan ishlaydigan portable versiya

Qaytadan yig‘ish uchun (qo‘shimcha dastur shart emas, Windows’ning o‘zidagi `.NET` kompilyatori ishlatiladi):
```powershell
.\windows\build.ps1
```

---

## macOS uchun yig‘ish (Apple Silicon + Intel Universal `.dmg`)

### 1-usul: Mac kompyuterda 1 buyruq bilan
`yangilotin` papkasini Mac’ga o‘tkazib, Terminal’da quyidagini bajaring (Xcode Command Line Tools yetarli):
```bash
chmod +x macos/build.sh
./macos/build.sh
```
Natijada `dist/YangiLotin-macOS.dmg` (Apple Silicon M1/M2/M3/M4 va Intel uchun Universal) hosil bo‘ladi.

### 2-usul: Windows’dan turib GitHub Actions orqali `.dmg` olish
`yangilotin` papkasini yangi GitHub repozitoriyasiga yuklang, `.github/workflows/build-releases.yml` avtomatik ishga tushib, **Actions → Artifacts** bo‘limida tayyor `YangiLotin-macOS.dmg` va `YangiLotin-Setup.exe` fayllarini beradi.

### macOS’da birinchi marta ishga tushirish
1. `YangiLotin.app` ni **Applications** papkasiga tortib qo‘ying.
2. Ilovani birinchi marta ochishda (Developer ID imzosisiz bo‘lgani uchun) o‘ng tugma → **Open** bosing (yoki Terminal’da: `xattr -cr /Applications/YangiLotin.app`).
3. **System Settings → Privacy & Security → Accessibility** bo‘limida **YangiLotin** ga ruxsat bering (ilova buni o‘zi avtomatik aniqlab, darhol ishga tushadi).
