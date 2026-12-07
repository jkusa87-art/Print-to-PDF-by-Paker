# Print to PDF by Paker

<img src="art/pakerpdf-512.png" width="160" alt="Print to PDF by Paker">

Darmowa drukarka PDF z rodziny programów [Paker](https://github.com/jkusa87-art/Paker).

- instaluje się jako drukarka **„Print to PDF by Paker”** – drukujesz z dowolnego programu (Word, Excel, przeglądarka, faktury…),
- wydruk trafia do okna programu, gdzie możesz dołożyć kolejne wydruki, pliki PDF i zdjęcia (JPG, PNG, BMP, GIF, TIFF),
- ustawiasz kolejność (przyciski albo przeciąganie) i zapisujesz **wszystko jako jeden PDF** albo każdy dokument osobno,
- prawy przycisk myszy na plikach PDF/zdjęciach: **„Połącz w PDF (Paker)”**,
- inne dokumenty (np. .docx) dodane do listy są drukowane do PDF przez skojarzony z nimi program.

Darmowy także dla firm, szkół i urzędów. Licencja MIT.

## Jak to działa
Drukarka korzysta z wbudowanego w Windows sterownika *Microsoft Print To PDF*, ale zamiast pytać o miejsce zapisu
zapisuje wydruk do folderu kolejki (`C:\ProgramData\Paker\PrintToPDF\spool`). Program działający w tle (ikona przy zegarze)
odbiera plik i pokazuje go w oknie. Łączenie PDF: biblioteka PDFsharp (MIT).

## Ustawienia
Przycisk **⚙ Ustawienia** (prawy dolny róg okna): język (polski/angielski), motyw jasny/ciemny/systemowy,
automatyczny zapis wydruków do wybranego folderu (bez okna), otwieranie PDF po zapisaniu, start z Windows, naprawa drukarki.

## Budowanie
`build.cmd` – wymaga .NET 8 SDK i NSIS 3.
