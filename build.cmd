@echo off
rem Wymaga .NET 8 SDK i NSIS 3
dotnet publish PakerPDF\PakerPDF.csproj -c Release -o publish -p:PublishReadyToRun=true
makensis /DSRCDIR=..\publish installer\pakerpdf.nsi
pause
