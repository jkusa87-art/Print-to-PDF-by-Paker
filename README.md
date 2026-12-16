# Print to PDF by Paker

<img src="art/pakerpdf-512.png" width="150" align="right" alt="Print to PDF by Paker">

**Darmowa drukarka PDF dla Windows z rodziny programów [Paker](https://github.com/jkusa87-art/Paker).**
Drukujesz z dowolnego programu – Worda, Excela, przeglądarki, programu do faktur – a wydruk trafia do okna,
w którym możesz dołożyć kolejne dokumenty i **zapisać wszystko jako jeden PDF**. Darmowy zamiennik PDFCreatora.

Darmowy dla wszystkich – także dla firm, szkół i urzędów. Bez rejestracji. Licencja GNU GPL v3 – nazwa i logo nie są nią objęte (szczegóły w [NOTICE.md](NOTICE.md)).

*English: [README.en.md](README.en.md)*

## ⬇️ Pobierz

📱 **Android 8+:** [PrintToPDF-Android.apk](https://github.com/jkusa87-art/Print-to-PDF-by-Paker/releases/latest/download/PrintToPDF-Android.apk) – drukarka w oknie „Drukuj” każdej aplikacji i konwerter plików (zdjęcia, PDF, DOCX, XLSX, PPTX, ODT, ODS, ODP, RTF, TXT, HTML) do jednego PDF.

💻 **Windows:** **[Pobierz najnowszą wersję (instalator Windows 10/11, 64-bit)](https://github.com/jkusa87-art/Print-to-PDF-by-Paker/releases/latest)** – plik `PakerPDF-Setup-….exe`.

![Jak to działa](docs/jak-to-dziala.png)

![Okno programu (motyw ciemny)](docs/okno-ciemne.png)

## Co potrafi

- 🖨️ **Drukarka „Print to PDF by Paker”** widoczna w każdym programie.
- 📎 **Łączenie w jeden PDF** – wydruki, pliki PDF i zdjęcia (JPG, PNG, BMP, GIF, TIFF, także wielostronicowe).
- ↕️ **Kolejność** – przyciski „W górę / W dół”, przeciąganie myszą albo Ctrl+↑ / Ctrl+↓.
- 💾 **Zapis** jako jeden PDF albo każdy dokument osobno.
- 🖱️ **Prawy przycisk myszy** na plikach PDF i zdjęciach: **„Połącz w PDF (Paker)”**.
- 📄 **Inne dokumenty** (np. .docx, .xlsx, .txt) dodane do listy są automatycznie drukowane do PDF przez program, który je otwiera.
- ⚡ **Zapis automatyczny** – jeśli chcesz, każdy wydruk od razu ląduje w wybranym folderze, bez żadnego okna.
- 🌗 Motyw **jasny, ciemny** albo systemowy; 14 języków (język systemu, a gdy go brak – angielski; do zmiany w ustawieniach).
- 🏷️ Sensowne nazwy plików – zamiast „Poczta.txt — Notatnik” po prostu „Poczta”.

## Instrukcja

### Instalacja
1. Pobierz instalator z [Wydań (Releases)](https://github.com/jkusa87-art/Print-to-PDF-by-Paker/releases/latest) i uruchom go.
2. Windows może pokazać niebieskie okno **„System Windows ochronił ten komputer”** (program nie ma jeszcze płatnego podpisu cyfrowego).
   Kliknij **„Więcej informacji”**, a potem **„Uruchom mimo to”**.
3. Zgódź się na uprawnienia administratora – są potrzebne tylko do dodania drukarki.
4. Gotowe. Program uruchamia się razem z Windows i czeka w tle (ikona przy zegarze).

### Drukowanie do PDF
1. W dowolnym programie wybierz **Drukuj** (Ctrl+P).
2. Jako drukarkę wybierz **Print to PDF by Paker** i kliknij **Drukuj**.
3. Otworzy się okno programu z Twoim dokumentem.
4. Wpisz nazwę pliku (podpowiada się sama) i kliknij **Zapisz jako PDF…**.

### Łączenie kilku dokumentów w jeden PDF
1. Wydrukuj po kolei kilka dokumentów na drukarce *Print to PDF by Paker* – każdy dopisze się do listy.
2. Możesz też kliknąć **Dodaj pliki…** albo przeciągnąć do okna pliki PDF i zdjęcia.
3. Ustaw kolejność (**W górę / W dół** albo przeciągnij wiersz myszą).
4. Kliknij **Zapisz jako PDF…** – powstanie jeden plik ze wszystkimi stronami.

Szybciej: zaznacz pliki PDF/zdjęcia w Eksploratorze → prawy przycisk → **Połącz w PDF (Paker)**.

### Ustawienia
Przycisk **⚙ Ustawienia** w prawym dolnym rogu okna (albo prawy przycisk na ikonie przy zegarze):
- **Język** – jak Windows albo jeden z 14 (gdy języka Windows nie ma na liście – angielski),
- **Motyw** – systemowy, jasny albo ciemny,
- **Po wydrukowaniu** – pokaż okno (łączenie plików) albo **zapisz od razu do folderu** (domyślnie `Dokumenty\PDF`),
- **Otwórz PDF po zapisaniu**,
- **Uruchamiaj razem z Windows**,
- **Zainstaluj / napraw drukarkę**, gdyby zniknęła z listy drukarek.

### Aktualizacje
Program sam sprawdza raz dziennie, czy na GitHubie jest nowa wersja, i proponuje aktualizację jednym kliknięciem
(pobiera instalator, sprawdza jego sumę kontrolną i instaluje go po cichu). Niezapisane wydruki wracają na listę po aktualizacji.
Ręcznie: **⚙ Ustawienia → Aktualizacje → Sprawdź teraz**. Automatyczne sprawdzanie można tam wyłączyć.

### Odinstalowanie
Ustawienia Windows → Aplikacje → **Print to PDF by Paker** → Odinstaluj. Drukarka zostanie usunięta razem z programem.

## Pytania

**Nic się nie dzieje po wydrukowaniu.** Sprawdź, czy przy zegarze jest ikona programu. Jeśli nie – uruchom
*Print to PDF by Paker* z menu Start. Ostatni wydruk poczeka i pojawi się po uruchomieniu programu.

**Drukarki nie ma na liście.** Otwórz program → ⚙ Ustawienia → **Zainstaluj drukarkę**. Drukarka korzysta z wbudowanej
w Windows funkcji „Microsoft Print to PDF” – musi być włączona w *Funkcjach systemu Windows*.
Szczegóły instalacji: `C:\ProgramData\Paker\PrintToPDF\install.log`.

**Czy coś jest wysyłane do internetu?** Nie. Wydruki i pliki nigdy nie opuszczają komputera. Program łączy się tylko po baner z innymi programami Paker (bez wysyłania danych) oraz po to, by
sprawdzić raz dziennie, czy na GitHubie jest nowa wersja (można je wyłączyć w ustawieniach).

## 💬 Opinie i sugestie
Masz pomysł, uwagę albo coś nie działa? **[Napisz opinię albo zgłoś błąd](https://github.com/jkusa87-art/Print-to-PDF-by-Paker/issues/new/choose)** –
każda wiadomość pomaga ulepszyć program. To samo znajdziesz w programie: ⚙ Ustawienia → Projekt.
Jeśli program Ci się przydaje, zostaw ⭐ na GitHubie – dzięki temu łatwiej go znaleźć innym.

## Jak to działa (dla dociekliwych)
Drukarka używa wbudowanego w Windows sterownika *Microsoft Print To PDF*, ale zamiast okna „Zapisz jako” zapisuje wydruk
do folderu kolejki `C:\ProgramData\Paker\PrintToPDF\spool`. Program działający w tle odbiera plik, nadaje mu nazwę dokumentu
i pokazuje go w oknie. Bez Ghostscripta i bez dodatkowych sterowników. Łączenie PDF – biblioteka [PDFsharp](https://www.pdfsharp.com) (MIT).

## Budowanie
`build.cmd` – wymaga .NET 8 SDK i NSIS 3. Wersję testową buduje też GitHub Actions („Wersja testowa”).

## Rodzina Paker
- [Paker – archiwizator ZIP, RAR, 7z](https://github.com/jkusa87-art/Paker)
- **Print to PDF by Paker** – drukarka PDF i łączenie plików w jeden PDF

## Standard

Program trzyma się [standardu programów Paker](https://jkusa87-art.github.io/STANDARD.md): instalator, ikona i animacja, 14 języków, motyw, pasek banerowy.
