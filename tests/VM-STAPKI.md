# Проба във виртуалната Windows (преди всяко публикуване)

Пуска се с окончателно подписания `NumPad-Setup.exe`. С пробния (`NumPad-Setup-<версия>-proba.exe`) върви същото, но без писане в програми, пуснати като администратор.

1. Виртуална машина, върната на чиста снимка, вход с обикновен работен плот (не през SSH – иначе няма работен плот за NumPad).
2. Копират се в `C:\proba\`: новият `NumPad-Setup.exe`, `vm-proba.ps1` и старите инсталатори в свои папки (`2.4.0`, `2.4.1`, `2.4.2`, `2.5.0`, `2.6.0`; те са в Releases).
3. PowerShell като администратор:
   `powershell -ExecutionPolicy Bypass -File C:\proba\vm-proba.ps1 -New C:\proba\NumPad-Setup.exe -Old C:\proba\2.4.0\NumPad-Setup.exe,C:\proba\2.4.1\NumPad-Setup.exe,C:\proba\2.4.2\NumPad-Setup.exe,C:\proba\2.5.0\NumPad-Setup.exe,C:\proba\2.6.0\NumPad-Setup.exe -DaTovaEVirtualna`
   Мишката и клавиатурата не се пипат, докато върви (старите инсталатори се потвърждават с Enter).
4. Очаква се `FAILED: 0` в `vm-rezultat.txt`.
5. На ръка: пускане на `NumPad-Setup.exe` с двоен клик → прозорецът е на езика на Windows → избор на друг език → „Инсталирай“ → програмата е на избрания език; в Настройки – смяна на подредбата; писане в Notepad и в PowerShell като администратор; „Премахни“ от Настройките на Windows → „Да“ за данните → `%APPDATA%\NumPad` я няма.
6. Тихо обновяване и връщане на предишната версия: `proba-admin.ps1` и `pusni.ps1` (версиите вътре се сменят).
7. Машината се връща на чистата снимка.
