# 2026-11-21 — Roadmapa funkcjonalności z wagami i kolejnością

## Metadata
- **Data**: 2026-11-21
- **Status**: Propozycja (do akceptacji przez użytkownika)
- **Związane milestone'y**: M4 (Persistence), M5 (Editing experience), polish przed release
- **Autor**: użytkownik (pytanie) + GitHub Copilot (opracowanie)

## Gdzie jesteśmy teraz
- Zrobione: M1–M3 — szkielet rozwiązania, domena (`MindMap`, `Topic`, silnie typowane ID), podstawowy widok WPF, testy jednostkowe.
- W serwisie (`MindMapService`) jest już logika: dodawanie dziecka/rodzeństwa, usuwanie, przesuwanie poddrzewa, promowanie/demowanie, klonowanie, wyodrębnianie poddrzewa, zmiana kolejności.
- **Czego nie ma**: persistance (zapis/odczyt), tytuł mapy w domenie, model `Connection`, ekran startowy z wieloma mapami, undo/redo, skróty klawiszowe w UI.

## Skala wag
- **5** — bez tego aplikacja nie jest „prawdziwa” (krytyczne dla v1)
- **4** — bardzo ważne, mocno podnosi użyteczność
- **3** — wartościowe, komfort / kompletność
- **2** — miłe do having, można odłożyć
- **1** — zbędne w v1

## Faza 1 — fundament „prawdziwej aplikacji" (M4: Persistence)

| # | Funkcja | Warstwa | Waga | Uzasadnienie / zależności |
|---|---------|---------|------|---------------------------|
| 1 | **Tytuł mapy w domenie + zmiana nazwy mapy** (`MindMap.Title`, `Rename`) | Domain → VM → UI | **5** | Bezpośrednio z listy użytkownika; mały krok; tytuł musi być też zapisywany w pliku |
| 2 | **Zapis/odczyt mapy do JSON** (New / Open / Save / Save As + dialogi plików) | Infrastructure.Persistence + WPF | **5** | Definicja M4; bez tego aplikacja nie pamięta pracy między uruchomieniami |
| 3 | **Obsługa uszkodzonych / nieobsługiwanych plików** (walidacja, czytelny komunikat) | Infrastructure + UI | **4** | Wymóg M4; zależy od kroku 2 |
| 4 | **Zarządzanie wieloma mapami**: ekran startowy, lista ostatnich plików (MRU), tworzenie / otwieranie / usuwanie map | Application + WPF | **5** | „Dodawanie/usuwanie map” ma sens dopiero przy wielu mapach; zależy od kroku 2 |
| 5 | **Pełne zarządzanie węzłami w UI**: dodaj / zmień nazwę / usuń / przesuń + skróty (Enter, Tab, Delete) | VM + WPF | **5** | Logika już istnieje w `MindMapService` — trzeba podłączyć do UI i klawiatury |

## Faza 2 — doświadczenie edycji (M5)

| # | Funkcja | Waga | Uwagi |
|---|---------|------|-------|
| 6 | **Undo/redo** | **4** | Najlepiej przez istniejące komendy (`IApplicationCommand`) + stos historii |
| 7 | **Autosave + wskaźnik „niezapisane zmiany” + pytanie przy zamknięciu** | **4** | Chroni pracę; zależy od kroku 2 |
| 8 | **Zaznaczanie węzłów i nawigacja klawiaturą** | **4** | Podstawa dla kroków 6, 9, 10 |
| 9 | **Drag & drop węzłów + zmiana kolejności rodzeństwa** | **4** | `MoveSubtree` / `ReorderSibling` już są w serwisie |
| 10 | **Zoom i przesuwanie płótna** | **3** | Komfort pracy przy dużych mapach |

## Faza 3 — „polerka” przed pierwszym release

| # | Funkcja | Waga |
|---|---------|------|
| 11 | Tytuł okna z nazwą pliku + ikona aplikacji | **3** |
| 12 | Testy UI krytycznych przepływów (create → edit → save → reopen) | **3** |
| 13 | **Model `Connection`** — połączenia między dowolnymi węzłami | **3** (w README, ale można odłożyć poza v1) |
| 14 | Eksport mapy do Markdown / czystego tekstu | **2** |
| 15 | Ustawienia (motyw, rozmiar czcionki) + ekran pomocy ze skrótami | **2** |

## Poza zakresem v1 (non-goals z README)
Chmura, współpraca w czasie rzeczywistym, konta użytkowników, pluginy, aplikacje mobile/web, pełna kompatybilność z zewnętrznymi formatami mind-map.

## Zasada kolejności
Każdy krok to **mały pionowy slice**: domena → serwis → ViewModel → widok → testy → (jeśli dotyczy) persistance. Po każdym kroku aplikacja ma się budować, przechodzić testy i dawać uruchomić. Dzięki temu kroki 1→5 to w praktyce definicja sukcesu pierwszej wersji z README:

```text
utwórz mapę → edytuj węzły → zapisz → zamknij aplikację → otwórz mapę ponownie
```

## Sugerowany następny krok
Krok 1 (tytuł mapy w domenie + `Rename`) — najmniejszy, a odblokowuje zapisywanie nazwy mapy w pliku (krok 2).
