# PLFileBrowser

En snabb, dubbelpanelig filhanterare för Windows i klassisk Norton Commander-stil, byggd i C# (.NET 11 WinForms) med direktintegration för **Everything (`es.exe`)**.

![Skärmdump av PLFileBrowser](screenshot.png)

## Funktioner

* **Två paneler med tangentbordsstyrning:** Byt panel med `Tab`, navigera med piltangenterna, gå upp en nivå med `Backspace` och öppna med `Enter`.
* **Blixtsnabb sökning med Everything (`es.exe`):** Tryck `Ctrl+F` eller `Alt+F7` för att söka i aktuell mapp eller över hela datorn.
* **Multimarkering:** Markera flera filer och mappar med `Insert`, `Space`, `Ctrl+A` eller `Shift`/`Ctrl` + klick.
* **Filhantering med realtidsstatistik:** Kopiera (`F5`), flytta (`F6`), skapa mapp (`F7`) och ta bort (`F8`) med förloppsmätare i procent, MB/s och möjlighet att avbryta med `Esc`.

## Länkar & Krav

* **Ladda ner / Källkod:** [PLFileBrowser på GitHub](https://github.com)
* **Sökverktyg:** Kräver [Everything CLI (`es.exe`)](https://voidtools.com) i Windows `PATH` för sökfunktionen.

