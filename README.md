# Nowy plik – „Dowolny plik…” w menu Nowy

*Windows 11/10: create a file with any name and extension straight from Explorer's **New** menu.*

Dodaje do menu kontekstowego Eksploratora Windows pozycję **Nowy → Dowolny plik…**.
Po kliknięciu pojawia się małe okienko, w którym wpisujesz pełną nazwę pliku razem z rozszerzeniem, np. `config.yml`, i plik od razu powstaje w bieżącym folderze.

Nie trzeba już tworzyć „Nowego dokumentu tekstowego”, zmieniać mu nazwy i potwierdzać ostrzeżenia o zmianie rozszerzenia.

!\[Zrzut ekranu](screenshot.png)

## Możliwości

* Dowolne rozszerzenie: `.yml`, `.json`, `.toml`, `.env`, `.py`, `.sh`…
* Nazwy bez rozszerzenia (`Dockerfile`, `Makefile`) i zaczynające się od kropki (`.env`, `.gitignore`).
* Tworzenie w podfolderach: `src/app.py` utworzy też folder `src`.
* Nowy plik jest od razu zaznaczony w oknie Eksploratora.
* Opcja „Otwórz po utworzeniu” (zapamiętywana).
* Sprawdzanie nazw: niedozwolone znaki, nazwy zarezerwowane (`CON`, `NUL`…), istniejące pliki.
* Pozycja jest w nowym menu Windows 11, więc nie trzeba klikać „Pokaż więcej opcji”.

## Instalacja

1. Pobierz repozytorium: **Code → Download ZIP** albo plik z zakładki **Releases**.
2. Rozpakuj je i kliknij dwukrotnie **`Zainstaluj.cmd`**.
3. Gotowe. Kliknij prawym przyciskiem w folderze i wybierz **Nowy → Dowolny plik…**

Uprawnienia administratora nie są potrzebne. Po instalacji pobrane pliki możesz usunąć.

> Jeśli Windows pokaże komunikat „System Windows ochronił ten komputer”, kliknij \\\*\\\*Więcej informacji → Uruchom mimo to\\\*\\\*. Tak wygląda każdy niepodpisany skrypt pobrany z internetu. Cały kod jest jawny i możesz go przejrzeć w tym repozytorium.

## Odinstalowanie

**Ustawienia → Aplikacje → Zainstalowane aplikacje → Nowy plik → Odinstaluj**

## Co dokładnie robi instalator

Wszystkie zmiany dotyczą wyłącznie bieżącego użytkownika (`HKEY\\\_CURRENT\\\_USER`):

|Co|Gdzie|
|-|-|
|Program (kompilowany z `NowyPlik.cs` wbudowanym w Windows kompilatorem .NET Framework) i deinstalator|`%LOCALAPPDATA%\\\\NowyPlik\\\\`|
|Pozycja w menu „Nowy”|`HKCU\\\\Software\\\\Classes\\\\.nowyplik` (klucz `ShellNew`) oraz `HKCU\\\\Software\\\\Classes\\\\NowyPlik.Dowolny`|
|Wpis w „Zainstalowanych aplikacjach”|`HKCU\\\\Software\\\\Microsoft\\\\Windows\\\\CurrentVersion\\\\Uninstall\\\\NowyPlik`|
|Zapamiętane ustawienie „Otwórz po utworzeniu”|`HKCU\\\\Software\\\\NowyPlik`|

Program nie działa w tle, nie dodaje się do autostartu i nie łączy z internetem. Uruchamia się tylko po kliknięciu „Dowolny plik…”.

## Pliki w repozytorium

|Plik|Rola|
|-|-|
|`Zainstaluj.cmd`|To ten plik klikasz. Uruchamia `Instaluj.ps1`.|
|`Instaluj.ps1`|Kompiluje program, kopiuje deinstalator i dodaje wpisy w rejestrze.|
|`NowyPlik.cs`|Kod źródłowy okienka (C#, WinForms).|
|`Odinstaluj.ps1`|Usuwa wszystko, co dodał instalator.|

## Wymagania

Windows 10 lub 11. .NET Framework 4.x jest wbudowany w system, więc nie trzeba niczego doinstalowywać.

## Licencja

[MIT](LICENSE)

