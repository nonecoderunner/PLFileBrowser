# PLFileBrowser

[English](README.md) | **Svenska**

En snabb, dubbelpanelig filhanterare för Windows i klassisk Norton Commander-stil, byggd i C# (.NET 11 WinForms) med direktintegration för **Everything (`es.exe`)** och inbyggd förhandsvisning för båda panelerna.

![Skärmdump av PLFileBrowser](example1.png)
![Screenshot of PLFileBrowser](example2.png)

## Funktioner

* **Två paneler med tangentbordsstyrning:** Byt panel med `Tab`, navigera med piltangenterna, gå upp en nivå med `Backspace` och öppna med `Enter`.
* **4-delad förhandsvisning (`Preview`-kryssruta):** Delar fönstret i ett 2×2-rutnät med oberoende bild-, video- och ljudförhandsvisning under både vänster och höger filpanel utan att låsa filerna på disken.
* **Helskärmsläge för media (`F`):** Tryck `F` när `Preview` är aktiverat för att visa bilder eller videor i helskärm utan kanter, spola i videor (`Vänster` / `Höger` eller `Ctrl + Vänster/Höger`), pausa (`Space`) och bläddra mellan filer (`Upp` / `Ner`).
* **Redigerbart sökvägsfält:** Klicka på mappens sökväg överst i någon av panelerna för att skriva eller klistra in en sökväg och tryck `Enter` för att hoppa dit direkt (`Esc` avbryter).
* **Blixtsnabb sökning med Everything (`es.exe`):** Tryck `Ctrl+F` eller `Alt+F7` för att söka i aktuell mapp eller över hela datorn.
* **Multimarkering:** Markera flera filer och mappar med `Insert`, `Space`, `Ctrl+A` eller `Shift`/`Ctrl` + klick.
* **Snabb kopiering av sökväg:** Högerklicka på valfri fil, mapp eller tom yta i en panel för att kopiera den fullständiga sökvägen till urklipp.
* **Filhantering med realtidsstatistik:** Byt namn (`F2`), kopiera (`F5`), flytta (`F6`), skapa mapp (`F7`) och ta bort (`F8`) med förloppsmätare i procent, MB/s och möjlighet att avbryta med `Esc`.
* **Tvåspråkigt gränssnitt (Svenska / Engelska):** Växla språk i hela programmet direkt med `EN` / `SV`-knappen i toppmenyn.

## Förkrav

* **Windows 10 / 11**
* **[.NET 11 SDK](https://microsoft.com/download/dotnet/)** (för att bygga och köra från källkod)
* **[Everything](https://voidtools.com/downloads/)** igång i bakgrunden samt **`es.exe` (Everything CLI)** i din Windows `PATH` för att sökfunktionen ska fungera.
* *(Valfritt)* **[K-Lite Codec Pack Basic](https://codecguide.com/download_kl.htm)** för utökat formatstöd (t.ex. `.webm`, `.mkv` och HEVC) i den inbyggda mediaspelaren.

## Kom igång (Bygg & Kör)

1. **Klona repot:**
   ```cmd
   git clone https://github.com/nonecoderunner/PLFileBrowser
   cd PLFileBrowser
   ```

2. **Kör direkt från terminalen:**
   ```cmd
   dotnet run
   ```

3. **Bygg en färdig `.exe` (valfritt):**
   ```cmd
   dotnet build -c Release
   ```
   Den färdiga programfilen hamnar i `bin\Release\net11.0-windows\PLFileBrowser.exe`.

## Ladda ner (Färdig Release)

Vill du slippa bygga från källkod? Ladda ner den färdiga Windows-versionen direkt:

* **[Ladda ner PLFileBrowser Releases](https://github.com/nonecoderunner/PLFileBrowser/blob/main/Release/)** — ladda ner `PLFileBrowser-win-x64.zip`, packa upp och kör `PLFileBrowser.exe` *(kräver [.NET 11 Desktop Runtime](https://microsoft.com))*.


## Kortkommandon & Musstyrning

| Kontroll | Åtgärd |
| :--- | :--- |
| `Tab` | Byt aktiv panel |
| `Enter` | Öppna mapp eller fil |
| `Backspace` | Gå upp en mappnivå (markerar mappen du lämnade) |
| `Skriv bokstäver` | Snabbsök och hoppa direkt till både mappar och filer |
| `Klicka på kolumnrubrik` | Sortera efter Namn, Storlek eller Ändrad |
| `Klicka på sökvägen` | Skriv eller klistra in en mappsökväg och tryck `Enter` för att navigera |
| `Högerklick` | Kopiera fullständig sökväg (eller aktuell mapp) till urklipp |
| `Insert` / `Space` | Markera/avmarkera fil och gå till nästa |
| `Ctrl + A` | Markera/avmarkera alla i panelen |
| `Ctrl + O` | Hoppa till/från NC-kommandoraden längst ner (`d:`, `cd ..` eller valfritt `cmd`-kommando) |
| `Ctrl + Z` | Ångra mappbyte (`Backspace`, `Ctrl+E`, `Ctrl+U`, `Ctrl+J`, `cd`, diskbyte) |
| `Ctrl + E` | Öppna samma mapp i den andra panelen |
| `Ctrl + U` | Byt plats på vänster och höger panel |
| `Ctrl + R` | Ladda om båda panelerna och förhandsvisningarna |
| `Ctrl + T` / `CMD` | Öppna externt Kommandotolk-fönster (`cmd.exe`) i aktiv mapp |
| `Ctrl + J` | Hoppa direkt till vald sökträffs mapp oavsett disk |
| `F` *(med Preview på)* | Öppna aktiv förhandsvisning i helskärm (bild, video, text/NFO) |
| `Vänster` / `Höger` *(video)* | Spola video -5 sek / +5 sek (`Ctrl + Vänster/Höger` för -30 sek / +30 sek) |
| `Upp` / `Ner` *(helskärm)* | Nästa / föregående bild-, media- eller text/NFO-fil |
| `Space` *(video i helskärm)* | Pausa / spela video |
| `F` / `Esc` *(helskärm)* | Avsluta helskärm |
| `F2` | Byt namn på markerad fil eller mapp |
| `F5` | Kopiera markerade objekt |
| `F6` | Flytta markerade objekt |
| `F7` | Skapa ny mapp |
| `F8` / `Delete` | Ta bort markerade objekt (behåller markörens radposition) |
| `Ctrl + F` / `Alt + F7` | Sök med Everything (`es.exe`) |
