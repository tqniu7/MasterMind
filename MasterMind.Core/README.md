# MasterMind (WPF)

Projekt gry MasterMind wykonany w C# (WPF).

## Funkcje
- Nowa gra z parametrami: symbole, d³ugoœæ kodu, liczba prób, limit czasu na ruch
- Sprawdzanie strza³u (Exact / Partial)
- Historia prób w tabeli
- Timer ruchu (auto zakoñczenie po 0)
- Poddanie gry
- Strza³ komputera (losowy)
- Zapis i wczytanie gry do pliku JSON

## Zasady gry (MasterMind)
Program losuje tajny kod o zadanej d³ugoœci (np. 4 znaki) z podanego zestawu symboli (np. `rygbmc`).
Gracz próbuje odgadn¹æ kod w okreœlonej liczbie prób i w limicie czasu na ka¿dy ruch.

Po ka¿dym strzale program zwraca:
- **Exact** – liczba symboli trafionych **dok³adnie** (ten sam symbol i ta sama pozycja)
- **Partial** – liczba symboli trafionych **czêœciowo** (symbol jest w kodzie, ale na innej pozycji)

Wygrana: gdy **Exact = d³ugoœæ kodu**.  
Przegrana: gdy skoñcz¹ siê próby lub czas spadnie do 0.

## Sterowanie w aplikacji
1. Ustaw parametry gry (Symbole, D³ugoœæ, Próby, Limit).
2. Kliknij **Nowa gra**.
3. Wpisz kod w polu **Wpisz kod** i kliknij **SprawdŸ** (lub Enter).
4. Obserwuj wyniki w tabeli (Exact/Partial).
5. Opcje dodatkowe:
   - **Poddaj siê** – koñczy grê
   - **Komputer strzela** – wykonuje losowy strza³
   - **Zapisz** – zapis gry do pliku `.json`
   - **Wczytaj** – wczytanie gry z pliku `.json`

## Jak uruchomiæ
1. Otwórz plik `.sln` w Visual Studio
2. Ustaw projekt `MasterMind.Wpf` jako startowy
3. Uruchom (F5)

## Wymagania
- .NET Framework 4.7.2
- Visual Studio 2022
