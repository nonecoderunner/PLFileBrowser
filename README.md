# PLFileBrowser

**English** | [Svenska](README.sv.md)

A fast, dual-pane file manager for Windows in classic Norton Commander style, built in C# (.NET 11 WinForms) with direct integration for **Everything (`es.exe`)**.

![Screenshot of PLFileBrowser](example1.png)

## Features

* **Dual-pane keyboard navigation:** Switch panes with `Tab`, navigate with arrow keys, go up one level with `Backspace`, and open with `Enter`.
* **Editable path header:** Click the folder path at the top of either pane to type or paste a directory path and press `Enter` to jump directly to it (`Esc` cancels).
* **Blazing-fast search with Everything (`es.exe`):** Press `Ctrl+F` or `Alt+F7` to search within the current folder or across the entire PC.
* **Multi-selection:** Tag multiple files and folders using `Insert`, `Space`, `Ctrl+A`, or `Shift`/`Ctrl` + click.
* **Quick path copy:** Right-click any file, folder, or empty area in a pane to copy its full path to the clipboard.
* **File operations with real-time stats:** Rename (`F2`), copy (`F5`), move (`F6`), create folder (`F7`), and delete (`F8`) with progress bars showing percentage, MB/s, and cancellation via `Esc`.
* **Bilingual UI (English / Swedish):** Switch the entire interface language on the fly using the `EN` / `SV` button in the top bar.

## Prerequisites

* **Windows 10 / 11**
* **[.NET 11 SDK](https://microsoft.com)** (to build and run from source)
* **[Everything](https://voidtools.com)** running in the background and **`es.exe` (Everything CLI)** in your Windows `PATH` for search functionality.

## Getting Started (Build & Run)

1. **Clone the repository:**
   ```cmd
   git clone https://github.com/nonecoderunner/PLFileBrowser
   cd PLFileBrowser
   ```

2. **Run directly from the terminal:**
   ```cmd
   dotnet run
   ```

3. **Build a standalone `.exe` (optional):**
   ```cmd
   dotnet build -c Release
   ```
   The compiled executable will be located at `bin\Release\net11.0-windows\PLFileBrowser.exe`.

## Keyboard & Mouse Controls

| Control | Action |
| :--- | :--- |
| `Tab` | Switch active pane |
| `Enter` | Open folder or file |
| `Backspace` | Go up one folder level |
| `Click path header` | Type or paste a folder path and press `Enter` to navigate |
| `Right-click` | Copy full path of item (or current folder) to clipboard |
| `Insert` / `Space` | Tag/untag item and advance to next |
| `Ctrl + A` | Tag/untag all items in active pane |
| `F2` | Rename selected file or folder |
| `F5` | Copy selected/tagged items |
| `F6` | Move selected/tagged items |
| `F7` | Create new folder |
| `F8` / `Delete` | Delete selected/tagged items |
| `Ctrl + F` / `Alt + F7` | Search with Everything (`es.exe`) |
