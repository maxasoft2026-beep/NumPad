# NumPad – on-screen keyboard for Windows

**Author:** Ognyan Zdravkov (MaxaSoft) · **Website:** https://maxasoft.app · **License:** MIT (free and open source)

[English](#english) · [Български](#български)

---

## English

NumPad is a free, open-source on-screen keyboard for Windows: a numeric keypad and a standard
keyboard in 30 languages that types into any program without taking the focus.

Features:
- Numeric keypad and standard keyboard with Home, End, Page Up, Page Down and AltGr, resizable (50–200 %).
- 30 languages: Albanian, Bosnian, Bulgarian, Croatian, Czech, Danish, Dutch, English, Estonian, Finnish, French,
  German, Greek, Hungarian, Icelandic, Italian, Latvian, Lithuanian, Macedonian, Norwegian, Polish, Portuguese
  (also Brazilian), Romanian, Russian, Serbian (Cyrillic and Latin), Slovak, Slovenian, Spanish, Swedish, Turkish.
  Tick yours in Settings; right-click the language key to pick one. Accent keys combine with the next letter.
- Key layout per language: the one from Windows, or another real Windows layout (Bulgarian: BDS, phonetic, traditional phonetic; US,
  UK, Dvorak and Colemak; QWERTZ, AZERTY, BÉPO and others).
- Menus, installer and help in 21 languages: Bulgarian, Chinese (Simplified), Czech, Dutch, English, French, German, Greek,
  Hungarian, Indonesian, Italian, Japanese, Korean, Polish, Portuguese (also Brazilian), Romanian, Russian, Spanish, Swedish, Turkish.
  There is no Chinese, Japanese or Korean keyboard – only the menus.
- Colours: dark, light, blue, high contrast, or the same as Windows. Sharp on 4K and on screens with different scaling.
- Can show itself when you click a text field (off by default).
- Text prediction (3 suggestions) in every language; swear words only if you turn them on. It learns the words you type – never in password fields.
- Custom buttons (text, keys, shortcuts), save/load to a file.
- Starts with Windows, hidden next to the clock (can be turned off); left-click the icon to show or hide it.
- Types into programs that run as administrator. The ⇄ button sends real key presses, meant for remote desktop.
- Quiet automatic updates (see below); single-file installer – Windows asks for permission once.

### Automatic updates
Once a day the system task "MaxaSoft NumPad Update" reads https://maxasoft.app/versions.json. The request
carries only the program name and version. A new version is downloaded from Releases, checked (size, SHA-256,
digital signature) and installed while the keyboard is hidden. If it does not start, the previous version
comes back.

### Download
Ready installers are in [Releases](../../releases).

### Build from source
Requirements: Windows with .NET Framework 4.x (built in to Windows 10/11).

```
build.bat
```

`build.bat` compiles `NumPad.cs`, `Languages.cs`, `Update.cs` and `Windows.cs` with the `csc.exe` of .NET Framework, embeds the icon, the
translations (`texts.txt`) and the word lists, and signs the files with the author's certificate (`sign.ps1`). Without that certificate use
`build.bat nosign`. Windows starts the installed keyboard (uiAccess) only when it is signed; an unsigned
build can be used without installing (choose "Just run it" when it asks).

### Licenses
- Source code: MIT – see [LICENSE](LICENSE).
- Word lists in `words/`: CC BY-SA 4.0, built from FrequencyWords (CC BY-SA 4.0); Bulgarian also from the
  Leipzig Corpora Collection (CC BY) – see [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt).

---

## Български

NumPad е безплатна виртуална клавиатура за Windows с отворен код: цифров блок и стандартна
клавиатура на 30 езика, която пише във всяка програма, без да ѝ взима фокуса.

Възможности:
- Цифров блок и стандартна клавиатура с Home, End, Page Up, Page Down и AltGr, с промяна на размера (50–200 %).
- 30 езика (списъкът е в английската част): отметнете своите в Настройки; десен бутон върху клавиша за език показва
  избраните. Ударенията се съчетават със следващата буква.
- Подредба на клавишите за всеки език: както в Windows или друга истинска подредба на Windows (за български – БДС, фонетична и
  традиционна фонетична).
- Менюта, инсталатор и помощ на 21 езика (списъкът е в английската част). За китайски, японски и корейски са само менютата, няма клавиатура.
- Цветове: тъмни, светли, сини, висок контраст или като Windows. Ясна на 4K и на екрани с различен мащаб.
- Може да се показва сама при щракване в поле за писане (изключено в началото).
- Предвиждане на текст (3 предложения) на всеки език; ругатни – само ако ги включите. Учи думите, които пишете – никога в полета за парола.
- Бутони по избор (текст, клавиши, комбинации), запис и зареждане от файл.
- Стартира с Windows, скрита до часовника (може да се изключи); ляв клик върху иконата я показва и скрива.
- Пише и в програми, пуснати като администратор. Бутонът ⇄ праща истински клавиши и е предназначен за отдалечен достъп.
- Тихо автоматично обновяване (виж по-долу); инсталатор от един файл – Windows пита за разрешение веднъж.

### Автоматично обновяване
Веднъж на ден системната задача „MaxaSoft NumPad Update“ чете https://maxasoft.app/versions.json. В заявката
има само името и версията на програмата. Новата версия се сваля от Releases, проверява се (размер, SHA-256,
цифров подпис) и се инсталира, докато клавиатурата е скрита. Ако не тръгне, се връща предишната.

### Сваляне
Готовите инсталатори са в [Releases](../../releases).

### Сглобяване от кода
Нужни са Windows и .NET Framework 4.x (вграден в Windows 10/11). Пуснете `build.bat`.
Скриптът компилира `NumPad.cs`, `Languages.cs`, `Update.cs` и `Windows.cs`, вгражда иконата, преводите (`texts.txt`) и речниците и подписва файловете със
сертификата на автора (`sign.ps1`). Без този сертификат ползвайте `build.bat nosign`. Windows пуска
инсталираната клавиатура (uiAccess) само ако е подписана; неподписаната работи без инсталиране (изберете „Само стартирай“).

### Лицензи
- Изходен код: MIT – виж [LICENSE](LICENSE).
- Речници в `words/`: CC BY-SA 4.0 (FrequencyWords, CC BY-SA 4.0; за български и Leipzig Corpora
  Collection, CC BY) – виж [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt).

Автор: Огнян Здравков (MaxaSoft) – https://maxasoft.app
