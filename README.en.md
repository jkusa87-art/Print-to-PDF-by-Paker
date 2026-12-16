# Print to PDF by Paker

<img src="art/pakerpdf-512.png" width="150" align="right" alt="Print to PDF by Paker">

**A free PDF printer for Windows from the [Paker](https://github.com/jkusa87-art/Paker) family.**
Print from any program – Word, Excel, a web browser, invoicing software – and the printout lands in a window where you can
add more documents and **save everything as one PDF**. A free alternative to PDFCreator.

Free for everyone, including companies, schools and public offices. No sign-up. GNU GPL v3 licence – the name and logo are not covered by it (see [NOTICE.md](NOTICE.md)).

*Polski: [README.md](README.md)*

## ⬇️ Download

**[Download the latest version (installer for Windows 10/11, 64-bit)](https://github.com/jkusa87-art/Print-to-PDF-by-Paker/releases/latest)** – file `PakerPDF-Setup-….exe`.

![Program window (dark theme)](docs/okno-ciemne.png)

## Features
- 🖨️ A **“Print to PDF by Paker” printer** available in every program.
- 📎 **Combine into one PDF** – printouts, PDF files and pictures (JPG, PNG, BMP, GIF, TIFF incl. multi-page).
- ↕️ **Reorder** with buttons, drag & drop or Ctrl+↑ / Ctrl+↓.
- 💾 Save as **one PDF** or **each document separately**.
- 🖱️ Right-click PDF files and pictures in Explorer: **“Combine into PDF (Paker)”**.
- 📄 Other documents (.docx, .xlsx, .txt…) added to the list are printed to PDF through the program that opens them.
- ⚡ Optional **automatic saving** of every printout to a chosen folder, no window.
- 🌗 **Light, dark** or system theme; 14 interface languages (system language, English when it is not available; switchable in Settings).

## How to use
1. Install, accept the administrator prompt (needed only to add the printer). If Windows SmartScreen appears, click
   **More info → Run anyway** (the program is not code-signed yet).
2. In any program press **Ctrl+P** and choose the **Print to PDF by Paker** printer.
3. The program window opens with your document. Print more documents or add files, arrange them and click **Save as PDF…**.
4. **⚙ Settings** (bottom-right corner): language, theme, automatic saving folder, open PDF after saving, start with Windows, printer repair.

**Updates:** the program checks GitHub once a day and offers a one-click update (Settings → Updates → Check now; can be turned off).

**Feedback:** [send feedback or report a bug](https://github.com/jkusa87-art/Print-to-PDF-by-Paker/issues/new/choose) – also available in Settings → Project. A ⭐ helps others find the program.

Uninstall via Windows Settings → Apps → Print to PDF by Paker – the printer is removed too.

## How it works
The printer uses Windows' built-in *Microsoft Print To PDF* driver, but instead of a “Save as” dialog it writes the job to
`C:\ProgramData\Paker\PrintToPDF\spool`, where the background program picks it up. No Ghostscript, no extra drivers.
PDF merging: [PDFsharp](https://www.pdfsharp.com) (MIT).
