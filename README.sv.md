# PLFileBrowser

[English](README.md) | **Svenska**

En snabb, dubbelpanelig filhanterare för Windows i klassisk Norton Commander-stil, byggd i C# (.NET 11 WinForms) med direktintegration för **Everything (`es.exe`)**.

![Skärmdump av PLFileBrowser](example1.png)

## Funktioner

* **Två paneler med tangentbordsstyrning:** Byt panel med `Tab`, navigera med piltangenterna, gå upp en nivå med `Backspace` och öppna med `Enter`.
* **Blixtsnabb sökning med Everything (`es.exe`):** Tryck `Ctrl+F` eller `Alt+F7` för att söka i aktuell mapp eller över hela datorn.
* **Multimarkering:** Markera flera filer och mappar med `Insert`, `Space`, `Ctrl+A` eller `Shift`/`Ctrl` + klick.
* **Filhantering med realtidsstatistik:** Byt namn (`F2`), kopiera (`F5`), flytta (`F6`), skapa mapp (`F7`) och ta bort (`F8`) med förloppsmätare i procent, MB/s och möjlighet att avbryta med `Esc`.
* **Tvåspråkigt gränssnitt (Svenska / Engelska):** Växla språk i hela programmet direkt med `EN` / `SV`-knappen i toppmenyn.

## Förkrav

* **Windows 10 / 11**
* **[.NET 11 SDK](https://microsoft.com)** (för att bygga och köra från källkod)
* **[Everything](https://voidtools.com)** igång i bakgrunden samt **`es.exe` (Everything CLI)** i din Windows `PATH` för att sökfunktionen ska fungera.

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

## Kortkommandon

| Tangent | Åtgärd |
| :--- | :--- |
| `Tab` | Byt aktiv panel |
| `Enter` | Öppna mapp eller fil |
| `Backspace` | Gå upp en mappnivå |
| `Insert` / `Space` | Markera/avmarkera fil och gå till nästa |
| `Ctrl + A` | Markera/avmarkera alla i panelen |
| `F2` | Byt namn på markerad fil eller mapp |
| `F5` | Kopiera markerade objekt |
| `F6` | Flytta markerade objekt |
| `F7` | Skapa ny mapp |
| `F8` / `Delete` | Ta bort markerade objekt |
| `Ctrl + F` / `Alt + F7` | Sök med Everything (`es.exe`) |
