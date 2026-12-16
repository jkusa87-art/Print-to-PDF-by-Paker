; Instalator „Print to PDF by Paker” – NSIS 3, kodowanie UTF-8
; Instaluje program dla wszystkich użytkowników (drukarka wymaga uprawnień administratora).
Unicode true
ManifestDPIAware true
!define APPNAME "Print to PDF by Paker"
!define EXE "PakerPDF.exe"
!ifndef VERSION
  !define VERSION "0.9.0"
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
VIAddVersionKey "LegalCopyright" "Copyright © 2026 jkusa87-art – licencja GPL v3"
VIAddVersionKey "CompanyName" "Paker"

!include "MUI2.nsh"
!include "x64.nsh"
!include "FileFunc.nsh"
!include "LogicLib.nsh"
!include "nsDialogs.nsh"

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

!insertmacro MUI_LANGUAGE "Polish"
!insertmacro MUI_LANGUAGE "English"
!include "langpage.nsh"
!insertmacro MUI_RESERVEFILE_LANGDLL

LangString T_WELCOME ${LANG_POLISH} "Print to PDF by Paker"
LangString T_WELCOME ${LANG_ENGLISH} "Print to PDF by Paker"
LangString T_WELCOME_TEXT ${LANG_POLISH} "Darmowa drukarka PDF z rodziny programów Paker.$\r$\n$\r$\nPo instalacji w każdym programie pojawi się drukarka „Print to PDF by Paker”. Wydruki trafiają do okna, w którym możesz połączyć je z innymi plikami PDF i zdjęciami w jeden dokument.$\r$\n$\r$\nKliknij Dalej, aby kontynuować."
LangString T_WELCOME_TEXT ${LANG_ENGLISH} "A free PDF printer from the Paker family of programs.$\r$\n$\r$\nAfter installation every program will show the “Print to PDF by Paker” printer. Printouts go to a window where you can combine them with other PDF files and pictures into one document.$\r$\n$\r$\nClick Next to continue."
LangString T_FINISH ${LANG_POLISH} "Gotowe"
LangString T_FINISH ${LANG_ENGLISH} "Done"
LangString T_FINISH_TEXT ${LANG_POLISH} "Drukarka „Print to PDF by Paker” jest zainstalowana. Wybierz ją w oknie drukowania dowolnego programu.$\r$\n$\r$\nDokumenty i zdjęcia możesz też przekonwertować i połączyć prawym przyciskiem myszy: „Konwertuj do PDF (Paker)”."
LangString T_FINISH_TEXT ${LANG_ENGLISH} "The “Print to PDF by Paker” printer is installed. Choose it in the print dialog of any program.$\r$\n$\r$\nYou can also convert and combine documents and pictures with a right-click: “Convert to PDF (Paker)”."
LangString T_RUN ${LANG_POLISH} "Uruchom Print to PDF by Paker"
LangString T_RUN ${LANG_ENGLISH} "Run Print to PDF by Paker"
LangString T_MENU ${LANG_POLISH} "Konwertuj do PDF (Paker)"
LangString T_MENU ${LANG_ENGLISH} "Convert to PDF (Paker)"
LangString M_PRINTER ${LANG_POLISH} "Instalowanie drukarki „Print to PDF by Paker”..."
LangString M_PRINTER ${LANG_ENGLISH} "Installing the “Print to PDF by Paker” printer..."
LangString M_PRINTER_FAIL ${LANG_POLISH} "Nie udało się zainstalować drukarki (kod $0).$\r$\nSprawdź, czy w Windows jest włączona funkcja „Microsoft Print to PDF” (Funkcje systemu Windows), i uruchom instalator ponownie.$\r$\n$\r$\nSzczegóły: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_PRINTER_FAIL ${LANG_ENGLISH} "Could not install the printer (code $0).$\r$\nMake sure the “Microsoft Print to PDF” Windows feature is turned on and run the installer again.$\r$\n$\r$\nDetails: $COMMONPROGRAMDATA\Paker\PrintToPDF\install.log"
LangString M_X64 ${LANG_POLISH} "Ten program wymaga 64-bitowego Windows 10 lub 11."
LangString M_X64 ${LANG_ENGLISH} "This program requires 64-bit Windows 10 or 11."
LangString M_SHORTCUT ${LANG_POLISH} "Drukarka PDF i łączenie plików w jeden PDF"
LangString M_SHORTCUT ${LANG_ENGLISH} "PDF printer and combining files into one PDF"

; Po cichej aktualizacji z programu (/RUN) uruchom go ponownie – na koncie użytkownika, bez uprawnień administratora.
Function .onInstSuccess
  ${GetParameters} $R0
  ClearErrors
  ${GetOptions} $R0 "/RUN" $R1
  ${IfNot} ${Errors}
    Exec '"$WINDIR\explorer.exe" "$INSTDIR\${EXE}"'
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
  WriteRegStr HKLM "${UNINSTKEY}" "Publisher" "Jacek Kusa"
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
