# NumPad – on-screen keyboard for Windows

**Author:** Ognyan Zdravkov (Maxa Soft) · **Website:** https://maxasoft.app · **License:** MIT (free and open source)

[English](#english) · [Български](#български)

---

## English

NumPad is a free, open-source on-screen keyboard for Windows: a numeric keypad and a standard
QWERTY keyboard (Bulgarian / English) that types into any program without taking the focus.

Features:
- Numeric keypad and standard keyboard (BG/EN), resizable (50–200 %).
- Text prediction (3 suggestions, BG/EN), learns the words you type – never in password fields.
- Custom buttons (text, keys, shortcuts), save/load to a file.
- Optional "Start with Windows"; single-file installer, no admin rights needed.

### Download
Ready installers are in [Releases](../../releases).

### Build from source
Requirements: Windows with .NET Framework 4.x (built in to Windows 10/11).

```
build.bat
```

`build.bat` compiles `NumPad.cs` with the `csc.exe` of .NET Framework and embeds the icon and the word
lists. It then calls `sign.ps1`, which signs the exe with the author's certificate; without that
certificate the signing step fails, but the unsigned `NumPad-Setup.exe` works the same.

### Licenses
- Source code: MIT – see [LICENSE](LICENSE).
- Word lists `words_bg.gz`, `words_en.gz`: CC BY-SA 4.0, built from FrequencyWords (CC BY-SA 4.0) and the
  Leipzig Corpora Collection (CC BY) – see [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt).

---

## Български

NumPad е безплатна виртуална клавиатура за Windows с отворен код: цифров блок и стандартна
клавиатура (БГ/EN), която пише във всяка програма, без да ѝ взима фокуса.

Възможности:
- Цифров блок и стандартна клавиатура (БГ/EN), с промяна на размера (50–200 %).
- Предвиждане на текст (3 предложения, БГ/EN), учи думите, които пишете – никога в полета за парола.
- Бутони по избор (текст, клавиши, комбинации), запис и зареждане от файл.
- „Стартирай с Windows“ по избор; инсталатор от един файл, без администраторски права.

### Сваляне
Готовите инсталатори са в [Releases](../../releases).

### Сглобяване от кода
Нужни са Windows и .NET Framework 4.x (вграден в Windows 10/11). Пуснете `build.bat`.
Скриптът компилира `NumPad.cs` и вгражда иконата и речниците, после подписва exe файла със
сертификата на автора (`sign.ps1`). Без този сертификат подписването не минава, но неподписаният
`NumPad-Setup.exe` работи по същия начин.

### Лицензи
- Изходен код: MIT – виж [LICENSE](LICENSE).
- Речници `words_bg.gz`, `words_en.gz`: CC BY-SA 4.0 (FrequencyWords, CC BY-SA 4.0, и Leipzig Corpora
  Collection, CC BY) – виж [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt).

Автор: Огнян Здравков (Maxa Soft) – https://maxasoft.app
