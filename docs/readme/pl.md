<p align="center">
  <img src="../banner.jpg" alt="TslGameTrim" width="100%">
</p>

<p align="center">
  <a href="../../README.md">English</a> ·
  <a href="../../README.ru.md">Русский</a> ·
  <a href="uk.md">Українська</a> ·
  <a href="es.md">Español</a> ·
  <a href="pt.md">Português (Brasil)</a> ·
  <a href="de.md">Deutsch</a> ·
  <a href="fr.md">Français</a> ·
  <b>Polski</b> ·
  <a href="tr.md">Türkçe</a> ·
  <a href="ko.md">한국어</a> ·
  <a href="zh.md">简体中文</a> ·
  <a href="ja.md">日本語</a> ·
  <a href="vi.md">Tiếng Việt</a>
</p>

# TslGameTrim: Optymalizacja PUBG

Darmowy program open source dla Windows 10 i 11. W pamięci zostaje zbędny proces TslGame, przez który gra może przycinać nawet na mocnych komputerach. Program zamknie go za ciebie.

<p align="center">
  <img src="pl.png" width="820" alt="TslGameTrim">
</p>

Co to może dać:

- **Mniejszy input lag.** Mysz reaguje szybciej.
- **Mniej przycięć.** Gra rzadziej się zawiesza, mniej spadków FPS.

To zależy od komputera. Porównaj grę z włączonym i wstrzymanym programem.

## Instalacja

**[Pobierz TslGameTrim.exe](https://github.com/Artyom1337/TslGameTrim/releases/latest/download/TslGameTrim.exe)**

Otwórz plik i kliknij **Tak**, gdy Windows zapyta o uprawnienia administratora. To jeden plik, nic nie trzeba rozpakowywać.

1. Przeglądarka może napisać, że plik jest rzadko pobierany: wybierz **Zachowaj**.
2. Niebieskie okno „System Windows ochronił ten komputer”: kliknij **Więcej informacji**, a potem **Uruchom mimo to**. Pojawia się, bo program nie ma płatnego podpisu cyfrowego.
3. Pytanie o uprawnienia administratora: kliknij **Tak**.
4. W oknie programu kliknij **Gotowe** i po prostu graj.

Możesz zamknąć to okno. Program sam uruchomi się razem z grą i zamknie się, gdy skończy.

## Jak to działa

1. **Znajduje grę.** To największy proces TslGame.exe. Program nigdy nie zamyka go sam z siebie.
2. **Rozpoznaje zbędny proces.** Jest mały, nie ma okna, działa z tego samego pliku, a jego rozmiar się nie zmienia.
3. **Czeka i go zamyka.** Program prosi Windows o zakończenie procesu, tak jak robi to Menedżer zadań.
4. **Sprawdza, czy gra nadal działa.** Jeśli gra wyłączy się w ciągu minuty, następna przerwa będzie dłuższa.

## Pytania i odpowiedzi

**Co zrobić, gdy gra się wyłącza lub nie startuje?**<br>
Otwórz ustawienia i wybierz tryb „Ostrożny”: program poczeka 2 minuty, aż gra się wczyta. Nie pomogło? Naciśnij „Wstrzymaj” i uruchom grę: jeśli błąd pozostał, przyczyną nie jest ten program.

**Czy mogę dostać za to bana?**<br>
Nie znamy przypadków bana za zamknięcie tego procesu. Decyduje jednak twórca gry, więc nie ma gwarancji.

**Czy gra widzi, kto zamknął proces?**<br>
Proces kończy sam Windows, tak samo jak z Menedżera zadań. Jednak system antycheat może widzieć, jakie programy działają i co robią, w tym TslGameTrim. Program się nie ukrywa i nie rusza pamięci ani plików gry.

## Wesprzyj projekt

<a href="https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=USD"><img src="../cat.gif" width="90" alt="Nakarm mojego kota"></a>

[Nakarm mojego kota](https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=USD)

---

Ustawienia, budowanie z kodu i inne szczegóły są [po angielsku](../../README.md). Błąd w tłumaczeniu? [Napisz do nas](https://github.com/Artyom1337/TslGameTrim/issues).

To nieoficjalny program. Nie jest powiązany z KRAFTON ani PUBG Studios i nie został przez nie zatwierdzony. PUBG: BATTLEGROUNDS jest znakiem towarowym KRAFTON, Inc. Licencja programu: MIT.
