# GirLtEST - Instrukcja uruchamiania na nowym komputerze

Ten dokument opisuje, jak wdrożyć i uruchomić projekt na nowym komputerze.

## Wymagania wstępne

Przed rozpoczęciem upewnij się, że na komputerze zainstalowano:

- **Unity Hub** (wersja 3.0+) - https://unity.com/en/download
- **Git** - https://git-scm.com/download/win
- Minimum **30 GB** wolnego miejsca na dysku dla projektu i bibliotek

## Krok 1: Klonowanie repozytorium

Otwórz wiersz poleceń lub PowerShell i wykonaj:

```bash
git clone <ADRES_URL_TWOJEGO_REPOZYTORIUM> GirLtEST
cd GirLtEST
```

## Krok 2: Instalacja Unity

1. Otwórz **Unity Hub**
2. Przejdź do karty **Installs**
3. Kliknij **Install Editor**
4. Zainstaluj stabilną wersję Unity (zalecana jest ta sama wersja, którą znajdziesz w pliku `ProjectSettings/ProjectVersion.txt`)

## Krok 3: Otwarcie projektu

1. Otwórz **Unity Hub**
2. Przejdź do karty **Projects**
3. Kliknij **Open** i wybierz folder projektu `GirLtEST`
4. Czekaj na zakończenie importu (pierwszy raz może to potrwać **5-15 minut**)

## Krok 4: Uruchamianie projektu

### Do testowania w edytorze:
1. Otwórz scenę z folderu `Assets/Scenes/`
2. Kliknij **Play** (przycisk w środku na dole edytora)

### Do budowy pliku wykonywalnego:
1. Przejdź do `File > Build Settings`
2. Upewnij się, że sceny są dodane do budowania
3. Wybierz platformę (Windows, macOS, itp.)
4. Kliknij **Build** lub **Build and Run**

## Rozwój na nowym komputerze

### Konfiguracja edytora kodu

Zalecane jest używanie:
- **Visual Studio Code** z rozszerzeniem C# (C# Omnisharp lub Roslyn)
- **JetBrains Rider** (płatna licencja, ale ma bezpłatną wersję dla studentów)

Konfiguracja w Unity:
1. `Edit > Preferences > External Tools`
2. Wybierz swój edytor w polu **External Script Editor**

### Przepływ pracy tworzenia

```
1. Zmień coś w kodzie / zasobach
   ↓
2. Zapisz pliki (Ctrl+S)
   ↓
3. Wróć do edytora Unity (automatycznie rekompiluje)
   ↓
4. Testuj w trybie Play (Space lub przycisk Play)
   ↓
5. Zatwierdź zmiany: git add . && git commit -m "opis zmian"
   ↓
6. Wyślij na serwer: git push
```

### Komendy Git

```bash
# Zaktualizuj kod lokalny z serwera
git pull origin main

# Utwórz nową gałąź dla funkcji
git checkout -b feature/nazwa-funkcji

# Sprawdź status
git status

# Dodaj wszystkie zmiany i zatwierdź
git add .
git commit -m "opis zmian"

# Wyślij zmiany
git push origin feature/nazwa-funkcji
```

## Czyszczenie pamięci podręcznej projektu

Jeśli pojawią się błędy lub projekt działa powoli:

```bash
# Zamknij edytor Unity!

# Usuń foldery:
# - Library/
# - obj/
# - Temp/

# Następnie ponownie otwórz projekt - Unity przebuduje pamięć podręczną
```

Lub wykonaj w folderze projektu:

```powershell
# PowerShell
Remove-Item -Recurse -Force "Library"
Remove-Item -Recurse -Force "obj"
Remove-Item -Recurse -Force "Temp"
```

## Rozwiązywanie problemów

### Problem: Projekt otwiera się zbyt długo
- **Rozwiązanie:** Wyczyść pamięć podręczną (zobacz sekcję "Czyszczenie pamięci podręcznej projektu")

### Problem: Błędy kompilacji kodu
- Upewnij się, że zainstalowana jest prawidłowa wersja .NET Framework
- Spróbuj ponownie uruchomić edytor Unity

### Problem: Konflikty Git
```bash
# Sprawdź konflikty
git status

# Rozwiąż konflikty w edytorze, a następnie:
git add .
git commit -m "rozwiązane konflikty"
git push
```

## Dodatkowe zasoby

- [Dokumentacja Unity](https://docs.unity.com)
- [Dokumentacja Git](https://git-scm.com/doc)
- Folder projektu: `Assets/` - główne pliki projektu

---

**Data ostatniej aktualizacji:** 24 marca 2026 r.
