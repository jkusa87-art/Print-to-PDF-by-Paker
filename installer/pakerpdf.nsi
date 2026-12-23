; Instalator „Print to PDF by Paker” – NSIS 3, kodowanie UTF-8
; Instaluje program dla wszystkich użytkowników (drukarka wymaga uprawnień administratora).
Unicode true
ManifestDPIAware true
!define APPNAME "Print to PDF by Paker"
!define EXE "PakerPDF.exe"
!ifndef VERSION
  !define VERSION "0.10.4"
!endif
!ifndef SRCDIR
  !define SRCDIR "..\publish"
!endif
!define UNINSTKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\PakerPDF"
!define MENUNAME "PakerPDF"

Name "${APPNAME}"
OutFile "PakerPDF-Setup-${VERSION}.exe"
InstallDir "$PROGRAMFILES64\Print to PDF by Paker"
InstallDirRegKey HKLM "${UNINSTKEY}" "InstallLocation"
RequestExecutionLevel admin
SetCompressor /SOLID lzma
SetCompressorDictSize 64
BrandingText "${APPNAME} ${VERSION}"
VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "${APPNAME}"
VIAddVersionKey "FileDescription" "Instalator ${APPNAME}"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "Copyright © 2026 PakerSoft (pakersoft.com) – licencja GPL v3"
VIAddVersionKey "CompanyName" "Paker"

!include "MUI2.nsh"
!include "x64.nsh"
!include "FileFunc.nsh"
!include "LogicLib.nsh"
!include "nsDialogs.nsh"
!include "skroty.nsh"

!define MUI_ICON "pakerpdf.ico"
!define MUI_UNICON "pakerpdf.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "welcome.bmp"
!define MUI_UNWELCOMEFINISHPAGE_BITMAP "welcome.bmp"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_RIGHT
!define MUI_HEADERIMAGE_BITMAP "header.bmp"
!define MUI_ABORTWARNING
!define MUI_LANGDLL_REGISTRY_ROOT "HKLM"
!define MUI_LANGDLL_REGISTRY_KEY "Software\Paker\PrintToPDF"
!define MUI_LANGDLL_REGISTRY_VALUENAME "InstallerLanguage"

!define MUI_WELCOMEPAGE_TITLE "$(T_WELCOME)"
!define MUI_WELCOMEPAGE_TEXT "$(T_WELCOME_TEXT)"

!define MUI_PAGE_CUSTOMFUNCTION_SHOW WelcomeAnimShow
!define MUI_PAGE_CUSTOMFUNCTION_LEAVE WelcomeAnimLeave
!insertmacro MUI_PAGE_WELCOME
Page custom LangPageShow LangPageLeave

; ───── animowany ekran powitalny (6 klatek, kolejność tam i z powrotem) ─────
Var AnimIdx
Var AnimImg
Function WelcomeAnimShow
  InitPluginsDir
  File "/oname=$PLUGINSDIR\wa1.bmp" "welcome-1.bmp"
  File "/oname=$PLUGINSDIR\wa2.bmp" "welcome-2.bmp"
  File "/oname=$PLUGINSDIR\wa3.bmp" "welcome-3.bmp"
  File "/oname=$PLUGINSDIR\wa4.bmp" "welcome-4.bmp"
  File "/oname=$PLUGINSDIR\wa5.bmp" "welcome-5.bmp"
  File "/oname=$PLUGINSDIR\wa6.bmp" "welcome-6.bmp"
  StrCpy $AnimIdx 0
  StrCpy $AnimImg ""
  ${NSD_CreateTimer} WelcomeAnimTick 200
FunctionEnd
Function WelcomeAnimTick
  Push $0
  IntOp $AnimIdx $AnimIdx + 1
  ${If} $AnimIdx >= 10
    StrCpy $AnimIdx 0
  ${EndIf}
  ${If} $AnimIdx > 5
    IntOp $0 11 - $AnimIdx
  ${Else}
    IntOp $0 $AnimIdx + 1
  ${EndIf}
  ${If} $AnimImg != ""
    ${NSD_FreeImage} $AnimImg
  ${EndIf}
  ${NSD_SetStretchedImage} $mui.WelcomePage.Image "$PLUGINSDIR\wa$0.bmp" $AnimImg
  Pop $0
FunctionEnd
Function WelcomeAnimLeave
  ${NSD_KillTimer} WelcomeAnimTick
FunctionEnd

!insertmacro MUI_PAGE_LICENSE "license.txt"
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES

!define MUI_FINISHPAGE_TITLE "$(T_FINISH)"
!define MUI_FINISHPAGE_TEXT "$(T_FINISH_TEXT)"
!define MUI_FINISHPAGE_RUN ""
!define MUI_FINISHPAGE_RUN_TEXT "$(T_RUN)"
!define MUI_FINISHPAGE_RUN_FUNCTION RunAsUser
!define MUI_PAGE_CUSTOMFUNCTION_SHOW FinishImgShow
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Polish"
!insertmacro MUI_LANGUAGE "German"
!insertmacro MUI_LANGUAGE "French"
!insertmacro MUI_LANGUAGE "Spanish"
!insertmacro MUI_LANGUAGE "Italian"
!insertmacro MUI_LANGUAGE "PortugueseBR"
!insertmacro MUI_LANGUAGE "Dutch"
!insertmacro MUI_LANGUAGE "Czech"
!insertmacro MUI_LANGUAGE "Slovak"
!insertmacro MUI_LANGUAGE "Ukrainian"
!insertmacro MUI_LANGUAGE "Russian"
!insertmacro MUI_LANGUAGE "Turkish"
!insertmacro MUI_LANGUAGE "SimpChinese"
!include "langpage.nsh"
!insertmacro MUI_RESERVEFILE_LANGDLL

LangString T_WELCOME ${LANG_POLISH} "Drukuj do PDF by Paker"
LangString T_WELCOME ${LANG_ENGLISH} "Print to PDF by Paker"
LangString T_WELCOME ${LANG_GERMAN} "Als PDF drucken by Paker"
LangString T_WELCOME ${LANG_FRENCH} "Imprimer en PDF by Paker"
LangString T_WELCOME ${LANG_SPANISH} "Imprimir a PDF by Paker"
LangString T_WELCOME ${LANG_ITALIAN} "Stampa in PDF by Paker"
LangString T_WELCOME ${LANG_PORTUGUESEBR} "Imprimir em PDF by Paker"
LangString T_WELCOME ${LANG_DUTCH} "Afdrukken naar PDF by Paker"
LangString T_WELCOME ${LANG_CZECH} "Tisk do PDF by Paker"
LangString T_WELCOME ${LANG_SLOVAK} "Tlač do PDF by Paker"
LangString T_WELCOME ${LANG_UKRAINIAN} "Друк у PDF by Paker"
LangString T_WELCOME ${LANG_RUSSIAN} "Печать в PDF by Paker"
LangString T_WELCOME ${LANG_TURKISH} "PDF’e Yazdır by Paker"
LangString T_WELCOME ${LANG_SIMPCHINESE} "打印到 PDF by Paker"
LangString T_WELCOME_TEXT ${LANG_POLISH} "Darmowa drukarka PDF z rodziny programów Paker.$\r$\n$\r$\nPo instalacji w każdym programie pojawi się drukarka „Print to PDF by Paker”. Wydruki trafiają do okna, w którym możesz połączyć je z innymi plikami PDF i zdjęciami w jeden dokument.$\r$\n$\r$\nKliknij Dalej, aby kontynuować."
LangString T_WELCOME_TEXT ${LANG_ENGLISH} "A free PDF printer from the Paker family of programs.$\r$\n$\r$\nAfter installation every program will show the “Print to PDF by Paker” printer. Printouts go to a window where you can combine them with other PDF files and pictures into one document.$\r$\n$\r$\nClick Next to continue."
LangString T_WELCOME_TEXT ${LANG_GERMAN} "Ein kostenloser PDF-Drucker aus der Paker-Programmfamilie.$\r$\n$\r$\nNach der Installation zeigt jedes Programm den Drucker „Print to PDF by Paker“. Ausdrucke landen in einem Fenster, in dem Sie sie mit anderen PDF-Dateien und Bildern zu einem Dokument zusammenfügen können.$\r$\n$\r$\nKlicken Sie auf Weiter, um fortzufahren."
LangString T_WELCOME_TEXT ${LANG_FRENCH} "Une imprimante PDF gratuite de la famille Paker.$\r$\n$\r$\nAprès l’installation, tous les programmes proposent l’imprimante « Print to PDF by Paker ». Les impressions arrivent dans une fenêtre où vous pouvez les combiner avec d’autres PDF et des images en un seul document.$\r$\n$\r$\nCliquez sur Suivant pour continuer."
LangString T_WELCOME_TEXT ${LANG_SPANISH} "Una impresora PDF gratuita de la familia Paker.$\r$\n$\r$\nTras la instalación, todos los programas mostrarán la impresora «Print to PDF by Paker». Las impresiones llegan a una ventana donde puedes unirlas con otros PDF e imágenes en un solo documento.$\r$\n$\r$\nHaz clic en Siguiente para continuar."
LangString T_WELCOME_TEXT ${LANG_ITALIAN} "Una stampante PDF gratuita della famiglia Paker.$\r$\n$\r$\nDopo l’installazione ogni programma mostrerà la stampante “Print to PDF by Paker”. Le stampe arrivano in una finestra in cui puoi unirle ad altri PDF e immagini in un unico documento.$\r$\n$\r$\nFai clic su Avanti per continuare."
LangString T_WELCOME_TEXT ${LANG_PORTUGUESEBR} "Uma impressora PDF gratuita da família Paker.$\r$\n$\r$\nDepois da instalação, todo programa mostrará a impressora “Print to PDF by Paker”. As impressões vão para uma janela onde você pode juntá-las com outros PDFs e imagens num só documento.$\r$\n$\r$\nClique em Avançar para continuar."
LangString T_WELCOME_TEXT ${LANG_DUTCH} "Een gratis pdf-printer uit de Paker-familie.$\r$\n$\r$\nNa installatie toont elk programma de printer ‘Print to PDF by Paker’. Afdrukken komen in een venster waar je ze met andere pdf-bestanden en afbeeldingen tot één document kunt samenvoegen.$\r$\n$\r$\nKlik op Volgende om door te gaan."
LangString T_WELCOME_TEXT ${LANG_CZECH} "Bezplatná tiskárna PDF z rodiny programů Paker.$\r$\n$\r$\nPo instalaci se v každém programu objeví tiskárna „Print to PDF by Paker“. Výtisky přijdou do okna, kde je můžete spojit s dalšími soubory PDF a obrázky do jednoho dokumentu.$\r$\n$\r$\nPokračujte kliknutím na Další."
LangString T_WELCOME_TEXT ${LANG_SLOVAK} "Bezplatná tlačiareň PDF z rodiny programov Paker.$\r$\n$\r$\nPo inštalácii sa v každom programe objaví tlačiareň „Print to PDF by Paker“. Výtlačky prídu do okna, kde ich môžete spojiť s ďalšími súbormi PDF a obrázkami do jedného dokumentu.$\r$\n$\r$\nPokračujte kliknutím na Ďalej."
LangString T_WELCOME_TEXT ${LANG_UKRAINIAN} "Безкоштовний PDF-принтер із родини програм Paker.$\r$\n$\r$\nПісля встановлення в кожній програмі з’явиться принтер «Print to PDF by Paker». Роздруківки потрапляють у вікно, де їх можна об’єднати з іншими PDF-файлами й зображеннями в один документ.$\r$\n$\r$\nНатисніть «Далі», щоб продовжити."
LangString T_WELCOME_TEXT ${LANG_RUSSIAN} "Бесплатный PDF-принтер из семейства программ Paker.$\r$\n$\r$\nПосле установки в каждой программе появится принтер «Print to PDF by Paker». Распечатки попадают в окно, где их можно объединить с другими PDF-файлами и изображениями в один документ.$\r$\n$\r$\nНажмите «Далее», чтобы продолжить."
LangString T_WELCOME_TEXT ${LANG_TURKISH} "Paker ailesinden ücretsiz bir PDF yazıcı.$\r$\n$\r$\nKurulumdan sonra her programda “Print to PDF by Paker” yazıcısı görünür. Çıktılar, onları başka PDF dosyaları ve resimlerle tek belgede birleştirebileceğiniz bir pencereye gelir.$\r$\n$\r$\nDevam etmek için İleri’ye tıklayın."
LangString T_WELCOME_TEXT ${LANG_SIMPCHINESE} "Paker 系列的免费 PDF 打印机。$\r$\n$\r$\n安装后,所有程序中都会出现“Print to PDF by Paker”打印机。打印内容会进入一个窗口,您可以在其中将其与其他 PDF 文件和图片合并为一个文档。$\r$\n$\r$\n单击“下一步”继续。"
LangString T_FINISH ${LANG_POLISH} "Gotowe"
LangString T_FINISH ${LANG_ENGLISH} "Done"
LangString T_FINISH ${LANG_GERMAN} "Fertig"
LangString T_FINISH ${LANG_FRENCH} "Terminé"
LangString T_FINISH ${LANG_SPANISH} "Listo"
LangString T_FINISH ${LANG_ITALIAN} "Fatto"
LangString T_FINISH ${LANG_PORTUGUESEBR} "Pronto"
LangString T_FINISH ${LANG_DUTCH} "Klaar"
LangString T_FINISH ${LANG_CZECH} "Hotovo"
LangString T_FINISH ${LANG_SLOVAK} "Hotovo"
LangString T_FINISH ${LANG_UKRAINIAN} "Готово"
LangString T_FINISH ${LANG_RUSSIAN} "Готово"
LangString T_FINISH ${LANG_TURKISH} "Tamam"
LangString T_FINISH ${LANG_SIMPCHINESE} "完成"
LangString T_FINISH_TEXT ${LANG_POLISH} "Drukarka „Print to PDF by Paker” jest zainstalowana. Wybierz ją w oknie drukowania dowolnego programu.$\r$\n$\r$\nDokumenty i zdjęcia możesz też przekonwertować i połączyć prawym przyciskiem myszy: „Konwertuj do PDF (Paker)”."
LangString T_FINISH_TEXT ${LANG_ENGLISH} "The “Print to PDF by Paker” printer is installed. Choose it in the print dialog of any program.$\r$\n$\r$\nYou can also convert and combine documents and pictures with a right-click: “Convert to PDF (Paker)”."
LangString T_FINISH_TEXT ${LANG_GERMAN} "Der Drucker „Print to PDF by Paker“ ist installiert. Wählen Sie ihn im Druckdialog eines beliebigen Programms.$\r$\n$\r$\nDokumente und Bilder können Sie auch per Rechtsklick umwandeln und zusammenfügen: „In PDF umwandeln (Paker)“."
LangString T_FINISH_TEXT ${LANG_FRENCH} "L’imprimante « Print to PDF by Paker » est installée. Choisissez-la dans la fenêtre d’impression de n’importe quel programme.$\r$\n$\r$\nVous pouvez aussi convertir et combiner documents et images par clic droit : « Convertir en PDF (Paker) »."
LangString T_FINISH_TEXT ${LANG_SPANISH} "La impresora «Print to PDF by Paker» está instalada. Elígela en el cuadro de impresión de cualquier programa.$\r$\n$\r$\nTambién puedes convertir y unir documentos e imágenes con el botón derecho: «Convertir a PDF (Paker)»."
LangString T_FINISH_TEXT ${LANG_ITALIAN} "La stampante “Print to PDF by Paker” è installata. Sceglila nella finestra di stampa di qualsiasi programma.$\r$\n$\r$\nPuoi anche convertire e unire documenti e immagini con il clic destro: “Converti in PDF (Paker)”."
LangString T_FINISH_TEXT ${LANG_PORTUGUESEBR} "A impressora “Print to PDF by Paker” está instalada. Escolha-a na janela de impressão de qualquer programa.$\r$\n$\r$\nVocê também pode converter e juntar documentos e imagens com o botão direito: “Converter em PDF (Paker)”."
LangString T_FINISH_TEXT ${LANG_DUTCH} "De printer ‘Print to PDF by Paker’ is geïnstalleerd. Kies hem in het afdrukvenster van elk programma.$\r$\n$\r$\nJe kunt documenten en afbeeldingen ook met de rechtermuisknop omzetten en samenvoegen: ‘Omzetten naar pdf (Paker)’."
LangString T_FINISH_TEXT ${LANG_CZECH} "Tiskárna „Print to PDF by Paker“ je nainstalována. Vyberte ji v okně tisku libovolného programu.$\r$\n$\r$\nDokumenty a obrázky můžete také převést a spojit pravým tlačítkem myši: „Převést do PDF (Paker)“."
LangString T_FINISH_TEXT ${LANG_SLOVAK} "Tlačiareň „Print to PDF by Paker“ je nainštalovaná. Vyberte ju v okne tlače ľubovoľného programu.$\r$\n$\r$\nDokumenty a obrázky môžete aj previesť a spojiť pravým tlačidlom myši: „Previesť do PDF (Paker)“."
LangString T_FINISH_TEXT ${LANG_UKRAINIAN} "Принтер «Print to PDF by Paker» встановлено. Виберіть його у вікні друку будь-якої програми.$\r$\n$\r$\nДокументи й зображення можна також перетворити й об’єднати правою кнопкою миші: «Перетворити в PDF (Paker)»."
LangString T_FINISH_TEXT ${LANG_RUSSIAN} "Принтер «Print to PDF by Paker» установлен. Выберите его в окне печати любой программы.$\r$\n$\r$\nДокументы и изображения можно также преобразовать и объединить правой кнопкой мыши: «Преобразовать в PDF (Paker)»."
LangString T_FINISH_TEXT ${LANG_TURKISH} "“Print to PDF by Paker” yazıcısı yüklendi. Herhangi bir programın yazdırma penceresinde seçin.$\r$\n$\r$\nBelgeleri ve resimleri sağ tıklayarak da dönüştürüp birleştirebilirsiniz: “PDF’e dönüştür (Paker)”."
LangString T_FINISH_TEXT ${LANG_SIMPCHINESE} "“Print to PDF by Paker”打印机已安装。可在任意程序的打印窗口中选择它。$\r$\n$\r$\n也可以右键单击文档和图片进行转换与合并:“转换为 PDF(Paker)”。"
LangString T_RUN ${LANG_POLISH} "Uruchom Drukuj do PDF by Paker"
LangString T_RUN ${LANG_ENGLISH} "Run Print to PDF by Paker"
LangString T_RUN ${LANG_GERMAN} "Als PDF drucken by Paker starten"
LangString T_RUN ${LANG_FRENCH} "Lancer Imprimer en PDF by Paker"
LangString T_RUN ${LANG_SPANISH} "Ejecutar Imprimir a PDF by Paker"
LangString T_RUN ${LANG_ITALIAN} "Avvia Stampa in PDF by Paker"
LangString T_RUN ${LANG_PORTUGUESEBR} "Executar Imprimir em PDF by Paker"
LangString T_RUN ${LANG_DUTCH} "Afdrukken naar PDF by Paker starten"
LangString T_RUN ${LANG_CZECH} "Spustit Tisk do PDF by Paker"
LangString T_RUN ${LANG_SLOVAK} "Spustiť Tlač do PDF by Paker"
LangString T_RUN ${LANG_UKRAINIAN} "Запустити Друк у PDF by Paker"
LangString T_RUN ${LANG_RUSSIAN} "Запустить Печать в PDF by Paker"
LangString T_RUN ${LANG_TURKISH} "PDF’e Yazdır by Paker uygulamasını çalıştır"
LangString T_RUN ${LANG_SIMPCHINESE} "运行 打印到 PDF by Paker"
LangString T_MENU ${LANG_POLISH} "Konwertuj do PDF (Paker)"
LangString T_MENU ${LANG_ENGLISH} "Convert to PDF (Paker)"
LangString T_MENU ${LANG_GERMAN} "In PDF umwandeln (Paker)"
LangString T_MENU ${LANG_FRENCH} "Convertir en PDF (Paker)"
LangString T_MENU ${LANG_SPANISH} "Convertir a PDF (Paker)"
LangString T_MENU ${LANG_ITALIAN} "Converti in PDF (Paker)"
LangString T_MENU ${LANG_PORTUGUESEBR} "Converter em PDF (Paker)"
LangString T_MENU ${LANG_DUTCH} "Omzetten naar pdf (Paker)"
LangString T_MENU ${LANG_CZECH} "Převést do PDF (Paker)"
LangString T_MENU ${LANG_SLOVAK} "Previesť do PDF (Paker)"
LangString T_MENU ${LANG_UKRAINIAN} "Перетворити в PDF (Paker)"
LangString T_MENU ${LANG_RUSSIAN} "Преобразовать в PDF (Paker)"
LangString T_MENU ${LANG_TURKISH} "PDF’e dönüştür (Paker)"
LangString T_MENU ${LANG_SIMPCHINESE} "转换为 PDF(Paker)"
LangString M_PRINTER ${LANG_POLISH} "Instalowanie drukarki „Print to PDF by Paker”..."
LangString M_PRINTER ${LANG_ENGLISH} "Installing the “Print to PDF by Paker” printer..."
LangString M_PRINTER ${LANG_GERMAN} "Drucker „Print to PDF by Paker“ wird installiert..."
LangString M_PRINTER ${LANG_FRENCH} "Installation de l’imprimante « Print to PDF by Paker »..."
LangString M_PRINTER ${LANG_SPANISH} "Instalando la impresora «Print to PDF by Paker»..."
LangString M_PRINTER ${LANG_ITALIAN} "Installazione della stampante “Print to PDF by Paker”..."
LangString M_PRINTER ${LANG_PORTUGUESEBR} "Instalando a impressora “Print to PDF by Paker”..."
LangString M_PRINTER ${LANG_DUTCH} "Printer ‘Print to PDF by Paker’ installeren..."
LangString M_PRINTER ${LANG_CZECH} "Instalace tiskárny „Print to PDF by Paker“..."
LangString M_PRINTER ${LANG_SLOVAK} "Inštalácia tlačiarne „Print to PDF by Paker“..."
LangString M_PRINTER ${LANG_UKRAINIAN} "Встановлення принтера «Print to PDF by Paker»..."
LangString M_PRINTER ${LANG_RUSSIAN} "Установка принтера «Print to PDF by Paker»..."
LangString M_PRINTER ${LANG_TURKISH} "“Print to PDF by Paker” yazıcısı yükleniyor..."
LangString M_PRINTER ${LANG_SIMPCHINESE} "正在安装“Print to PDF by Paker”打印机..."
LangString M_PRINTER_FAIL ${LANG_POLISH} "Nie udało się zainstalować drukarki (kod $0).$\r$\nSprawdź, czy w Windows jest włączona funkcja „Microsoft Print to PDF” (Funkcje systemu Windows), i uruchom instalator ponownie.$\r$\n$\r$\nSzczegóły: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_ENGLISH} "Could not install the printer (code $0).$\r$\nMake sure the “Microsoft Print to PDF” Windows feature is turned on and run the installer again.$\r$\n$\r$\nDetails: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_GERMAN} "Der Drucker konnte nicht installiert werden (Code $0).$\r$\nPrüfen Sie, ob die Windows-Funktion „Microsoft Print to PDF“ aktiviert ist, und starten Sie das Installationsprogramm erneut.$\r$\n$\r$\nDetails: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_FRENCH} "Impossible d’installer l’imprimante (code $0).$\r$\nVérifiez que la fonctionnalité Windows « Microsoft Print to PDF » est activée et relancez l’installateur.$\r$\n$\r$\nDétails : $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_SPANISH} "No se pudo instalar la impresora (código $0).$\r$\nComprueba que la característica de Windows «Microsoft Print to PDF» está activada y vuelve a ejecutar el instalador.$\r$\n$\r$\nDetalles: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_ITALIAN} "Impossibile installare la stampante (codice $0).$\r$\nVerifica che la funzionalità di Windows “Microsoft Print to PDF” sia attiva ed esegui di nuovo il programma di installazione.$\r$\n$\r$\nDettagli: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_PORTUGUESEBR} "Não foi possível instalar a impressora (código $0).$\r$\nVerifique se o recurso do Windows “Microsoft Print to PDF” está ativado e execute o instalador novamente.$\r$\n$\r$\nDetalhes: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_DUTCH} "Kan de printer niet installeren (code $0).$\r$\nControleer of de Windows-functie ‘Microsoft Print to PDF’ is ingeschakeld en start het installatieprogramma opnieuw.$\r$\n$\r$\nDetails: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_CZECH} "Tiskárnu se nepodařilo nainstalovat (kód $0).$\r$\nZkontrolujte, zda je zapnutá funkce Windows „Microsoft Print to PDF“, a spusťte instalátor znovu.$\r$\n$\r$\nPodrobnosti: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_SLOVAK} "Tlačiareň sa nepodarilo nainštalovať (kód $0).$\r$\nSkontrolujte, či je zapnutá funkcia Windows „Microsoft Print to PDF“, a spustite inštalátor znova.$\r$\n$\r$\nPodrobnosti: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_UKRAINIAN} "Не вдалося встановити принтер (код $0).$\r$\nПеревірте, чи ввімкнено компонент Windows «Microsoft Print to PDF», і запустіть інсталятор ще раз.$\r$\n$\r$\nПодробиці: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_RUSSIAN} "Не удалось установить принтер (код $0).$\r$\nПроверьте, включён ли компонент Windows «Microsoft Print to PDF», и запустите установщик снова.$\r$\n$\r$\nПодробности: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_TURKISH} "Yazıcı yüklenemedi (kod $0).$\r$\n“Microsoft Print to PDF” Windows özelliğinin açık olduğundan emin olun ve yükleyiciyi yeniden çalıştırın.$\r$\n$\r$\nAyrıntılar: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_SIMPCHINESE} "无法安装打印机(代码 $0)。$\r$\n请确认已启用 Windows 功能“Microsoft Print to PDF”,然后重新运行安装程序。$\r$\n$\r$\n详细信息:$COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_X64 ${LANG_POLISH} "Ten program wymaga 64-bitowego Windows 10 lub 11."
LangString M_X64 ${LANG_ENGLISH} "This program requires 64-bit Windows 10 or 11."
LangString M_X64 ${LANG_GERMAN} "Dieses Programm benötigt 64-Bit-Windows 10 oder 11."
LangString M_X64 ${LANG_FRENCH} "Ce programme nécessite Windows 10 ou 11 en 64 bits."
LangString M_X64 ${LANG_SPANISH} "Este programa requiere Windows 10 u 11 de 64 bits."
LangString M_X64 ${LANG_ITALIAN} "Questo programma richiede Windows 10 o 11 a 64 bit."
LangString M_X64 ${LANG_PORTUGUESEBR} "Este programa requer Windows 10 ou 11 de 64 bits."
LangString M_X64 ${LANG_DUTCH} "Dit programma vereist 64-bits Windows 10 of 11."
LangString M_X64 ${LANG_CZECH} "Tento program vyžaduje 64bitový Windows 10 nebo 11."
LangString M_X64 ${LANG_SLOVAK} "Tento program vyžaduje 64-bitový Windows 10 alebo 11."
LangString M_X64 ${LANG_UKRAINIAN} "Ця програма потребує 64-розрядної Windows 10 або 11."
LangString M_X64 ${LANG_RUSSIAN} "Этой программе нужна 64-разрядная Windows 10 или 11."
LangString M_X64 ${LANG_TURKISH} "Bu program 64 bit Windows 10 veya 11 gerektirir."
LangString M_X64 ${LANG_SIMPCHINESE} "此程序需要 64 位 Windows 10 或 11。"
LangString M_SHORTCUT ${LANG_POLISH} "Drukarka PDF i łączenie plików w jeden PDF"
LangString M_SHORTCUT ${LANG_ENGLISH} "PDF printer and combining files into one PDF"
LangString M_SHORTCUT ${LANG_GERMAN} "PDF-Drucker und Zusammenfügen von Dateien zu einem PDF"
LangString M_SHORTCUT ${LANG_FRENCH} "Imprimante PDF et fusion de fichiers en un seul PDF"
LangString M_SHORTCUT ${LANG_SPANISH} "Impresora PDF y unión de archivos en un solo PDF"
LangString M_SHORTCUT ${LANG_ITALIAN} "Stampante PDF e unione di file in un unico PDF"
LangString M_SHORTCUT ${LANG_PORTUGUESEBR} "Impressora PDF e junção de arquivos num só PDF"
LangString M_SHORTCUT ${LANG_DUTCH} "Pdf-printer en bestanden samenvoegen tot één pdf"
LangString M_SHORTCUT ${LANG_CZECH} "Tiskárna PDF a spojování souborů do jednoho PDF"
LangString M_SHORTCUT ${LANG_SLOVAK} "Tlačiareň PDF a spájanie súborov do jedného PDF"
LangString M_SHORTCUT ${LANG_UKRAINIAN} "PDF-принтер і об’єднання файлів в один PDF"
LangString M_SHORTCUT ${LANG_RUSSIAN} "PDF-принтер и объединение файлов в один PDF"
LangString M_SHORTCUT ${LANG_TURKISH} "PDF yazıcı ve dosyaları tek PDF’te birleştirme"
LangString M_SHORTCUT ${LANG_SIMPCHINESE} "PDF 打印机,将文件合并为一个 PDF"

; Po cichej aktualizacji z programu (/RUN) uruchom go ponownie – na koncie użytkownika, bez uprawnień administratora.
Function .onInstSuccess
  ${GetParameters} $R0
  ClearErrors
  ${GetOptions} $R0 "/RUN" $R1
  ${IfNot} ${Errors}
    Exec '"$WINDIR\explorer.exe" "$INSTDIR\${EXE}"'
  ${Else}
    ; instalator zamknął działający program – uruchom go z powrotem w tle, inaczej nikt nie odbierze wydruków
    nsExec::Exec '"$SYSDIR\schtasks.exe" /run /tn "\Paker\Print to PDF"'
  ${EndIf}
FunctionEnd

; Uruchomienie programu na koncie użytkownika (bez uprawnień administratora) – przez Eksploratora.
Function RunAsUser
  Exec '"$WINDIR\explorer.exe" "$INSTDIR\${EXE}"'
FunctionEnd

!macro MenuFor ext
  WriteRegStr HKLM "Software\Classes\SystemFileAssociations\${ext}\shell\${MENUNAME}" "MUIVerb" "$(T_MENU)"
  WriteRegStr HKLM "Software\Classes\SystemFileAssociations\${ext}\shell\${MENUNAME}" "Icon" "$INSTDIR\${EXE},0"
  WriteRegStr HKLM "Software\Classes\SystemFileAssociations\${ext}\shell\${MENUNAME}\command" "" '"$INSTDIR\${EXE}" "%1"'
!macroend

!macro UnMenuFor ext
  DeleteRegKey HKLM "Software\Classes\SystemFileAssociations\${ext}\shell\${MENUNAME}"
!macroend

; ekran końcowy: obraz skalowany do panelu (domyślnie MUI rozciąga go z niskiej rozdzielczości i jest rozmyty)
Var FinImg
Function FinishImgShow
  InitPluginsDir
  File "/oname=$PLUGINSDIR\fin.bmp" "welcome.bmp"
  ${NSD_SetStretchedImage} $mui.FinishPage.Image "$PLUGINSDIR\fin.bmp" $FinImg
FunctionEnd

Section "Program" SecMain
  SectionIn RO
  SetShellVarContext all
  ; zamknij działającą wersję (aktualizacja)
  nsExec::Exec 'taskkill /im ${EXE} /f'
  Sleep 300
  ; folder instalacji zawsze kończy się na „Print to PDF by Paker” – odinstalowanie nie usunie cudzych plików
  ${GetFileName} "$INSTDIR" $0
  ${If} $0 != "Print to PDF by Paker"
    StrCpy $INSTDIR "$INSTDIR\Print to PDF by Paker"
  ${EndIf}
  SetOutPath "$INSTDIR"
  File /r /x "*.pdb" "${SRCDIR}\*.*"
  File "license.txt"
  WriteUninstaller "$INSTDIR\Odinstaluj.exe"

  DetailPrint "$(M_PRINTER)"
  ExecWait '"$INSTDIR\${EXE}" --install-printer' $0
  ${If} $0 != 0
    MessageBox MB_OK|MB_ICONEXCLAMATION "$(M_PRINTER_FAIL)" /SD IDOK
  ${EndIf}

  ; program startuje z Windows (w tle, ikona przy zegarze) i czeka na wydruki
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Run" "PakerPDF" '"$INSTDIR\${EXE}" --agent'

  ; „Konwertuj do PDF (Paker)” w menu prawego przycisku
  !insertmacro MenuFor ".pdf"
  !insertmacro MenuFor ".docx"
  !insertmacro MenuFor ".doc"
  !insertmacro MenuFor ".xlsx"
  !insertmacro MenuFor ".xls"
  !insertmacro MenuFor ".pptx"
  !insertmacro MenuFor ".ppt"
  !insertmacro MenuFor ".odt"
  !insertmacro MenuFor ".ods"
  !insertmacro MenuFor ".odp"
  !insertmacro MenuFor ".rtf"
  !insertmacro MenuFor ".txt"
  !insertmacro MenuFor ".csv"
  !insertmacro MenuFor ".webp"
  !insertmacro MenuFor ".svg"
  !insertmacro MenuFor ".jpg"
  !insertmacro MenuFor ".jpeg"
  !insertmacro MenuFor ".png"
  !insertmacro MenuFor ".bmp"
  !insertmacro MenuFor ".gif"
  !insertmacro MenuFor ".tif"
  !insertmacro MenuFor ".tiff"

  CreateShortCut "$SMPROGRAMS\Print to PDF by Paker.lnk" "$INSTDIR\${EXE}" "" "$INSTDIR\${EXE}" 0 SW_SHOWNORMAL "" "$(M_SHORTCUT)"

  WriteRegStr HKLM "${UNINSTKEY}" "DisplayName" "${APPNAME}"
  WriteRegStr HKLM "${UNINSTKEY}" "DisplayIcon" "$INSTDIR\${EXE},0"
  WriteRegStr HKLM "${UNINSTKEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKLM "${UNINSTKEY}" "Publisher" "pakersoft.com"
  WriteRegStr HKLM "${UNINSTKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${UNINSTKEY}" "UninstallString" '"$INSTDIR\Odinstaluj.exe"'
  WriteRegStr HKLM "${UNINSTKEY}" "QuietUninstallString" '"$INSTDIR\Odinstaluj.exe" /S'
  WriteRegDWORD HKLM "${UNINSTKEY}" "NoModify" 1
  WriteRegDWORD HKLM "${UNINSTKEY}" "NoRepair" 1
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegDWORD HKLM "${UNINSTKEY}" "EstimatedSize" "$0"

  ; odśwież menu Eksploratora
  System::Call 'shell32::SHChangeNotify(i 0x08000000, i 0, p 0, p 0)'
SectionEnd

Function .onInit
  ; aktualizacja z programu (/S /UPDATE /RUN) – bez pytania o język
  ${GetParameters} $R0
  ClearErrors
  ${GetOptions} $R0 "/UPDATE" $R1
  ${If} ${Errors}
    Call LangParse
  ${EndIf}
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "$(M_X64)"
    Abort
  ${EndIf}
  SetRegView 64
FunctionEnd

Function un.onInit
  !insertmacro MUI_UNGETLANGUAGE
  SetRegView 64
FunctionEnd

Section "Uninstall"
  SetShellVarContext all
  nsExec::Exec 'taskkill /im ${EXE} /f'
  Sleep 300
  ExecWait '"$INSTDIR\${EXE}" --uninstall-printer'
  DeleteRegValue HKLM "Software\Microsoft\Windows\CurrentVersion\Run" "PakerPDF"
  !insertmacro UnMenuFor ".pdf"
  !insertmacro UnMenuFor ".docx"
  !insertmacro UnMenuFor ".doc"
  !insertmacro UnMenuFor ".xlsx"
  !insertmacro UnMenuFor ".xls"
  !insertmacro UnMenuFor ".pptx"
  !insertmacro UnMenuFor ".ppt"
  !insertmacro UnMenuFor ".odt"
  !insertmacro UnMenuFor ".ods"
  !insertmacro UnMenuFor ".odp"
  !insertmacro UnMenuFor ".rtf"
  !insertmacro UnMenuFor ".txt"
  !insertmacro UnMenuFor ".csv"
  !insertmacro UnMenuFor ".webp"
  !insertmacro UnMenuFor ".svg"
  !insertmacro UnMenuFor ".jpg"
  !insertmacro UnMenuFor ".jpeg"
  !insertmacro UnMenuFor ".png"
  !insertmacro UnMenuFor ".bmp"
  !insertmacro UnMenuFor ".gif"
  !insertmacro UnMenuFor ".tif"
  !insertmacro UnMenuFor ".tiff"
  !insertmacro PakerUsunSkroty "$INSTDIR\${EXE}" all
  Delete "$SMPROGRAMS\Print to PDF by Paker.lnk"
  ${un.GetFileName} "$INSTDIR" $0
  ${If} $0 == "Print to PDF by Paker"
    RMDir /r "$INSTDIR"
  ${Else}
    Delete "$INSTDIR\${EXE}"
    Delete "$INSTDIR\Odinstaluj.exe"
    RMDir "$INSTDIR"
  ${EndIf}
  DeleteRegKey HKLM "${UNINSTKEY}"
  DeleteRegKey HKLM "Software\Paker\PrintToPDF"
  System::Call 'shell32::SHChangeNotify(i 0x08000000, i 0, p 0, p 0)'
SectionEnd
