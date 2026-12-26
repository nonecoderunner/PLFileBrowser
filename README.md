# PLFileBrowser

**English** | [Svenska](README.sv.md)

A fast, dual-pane file manager for Windows in classic Norton Commander style, built in C# (.NET 11 WinForms) with direct integration for **Everything (`es.exe`)** and built-in side-by-side media preview.

![Screenshot of PLFileBrowser](example1.png)
![Screenshot of PLFileBrowser](example2.png)

## Features

* **Dual-pane keyboard navigation:** Switch panes with `Tab`, navigate with arrow keys, go up one level with `Backspace`, and open with `Enter`.
* **4-pane split media preview (`Preview` checkbox):** Split the window into a 2×2 layout with independent image, video, and audio previews underneath both the left and right file panes without locking files on disk.
* **Fullscreen media viewer (`F`):** Press `F` when preview is enabled to view images or videos in borderless fullscreen, seek videos (`Left` / `Right` or `Ctrl + Left/Right`), pause (`Space`), and step through files (`Up` / `Down`).
* **Editable path header:** Click the folder path at the top of either pane to type or paste a directory path and press `Enter` to jump directly to it (`Esc` cancels).
* **Blazing-fast search with Everything (`es.exe`):** Press `Ctrl+F` or `Alt+F7` to search within the current folder or across the entire PC.
* **Multi-selection:** Tag multiple files and folders using `Insert`, `Space`, `Ctrl+A`, or `Shift`/`Ctrl` + click.
* **Quick path copy:** Right-click any file, folder, or empty area in a pane to copy its full path to the clipboard.
* **File operations with real-time stats:** Rename (`F2`), copy (`F5`), move (`F6`), create folder (`F7`), and delete (`F8`) with progress bars showing percentage, MB/s, and cancellation via `Esc`.
* **Bilingual UI (English / Swedish):** Switch the entire interface language on the fly using the `EN` / `SV` button in the top bar.

## Prerequisites

* **Windows 10 / 11**
* **[.NET 11 SDK](https://microsoft.com/download/dotnet/)** (to build and run from source)
* **[Everything](https://voidtools.com/downloads/)** running in the background and **`es.exe` (Everything CLI)** in your Windows `PATH` for search functionality.
* *(Optional)* **[K-Lite Codec Pack Basic](https://codecguide.com/download_kl.htm)** for extra format support (such as `.webm`, `.mkv`, and HEVC) in the built-in media player.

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

## Download (Pre-built Release)

Don't want to build from source? Download the pre-built Windows release directly:

* **[Download PLFileBrowser Releases](https://github.com/nonecoderunner/PLFileBrowser/blob/main/Release/)** — download `PLFileBrowser-win-x64.zip`, extract, and run `PLFileBrowser.exe` *(requires [.NET 11 Desktop Runtime](https://microsoft.com/download/dotnet/)*.


## Keyboard & Mouse Controls

| Control | Action |
| :--- | :--- |
| `Tab` | Switch active pane |
| `Enter` | Open folder or file |
| `Backspace` | Go up one folder level (re-selects exited folder) |
| `Type letters` | Quick type-ahead jump across both folders and files |
| `Click column header` | Sort by Name, Size, or Modified date |
| `Click path header` | Type or paste a folder path and press `Enter` to navigate |
| `Right-click` | Copy full path of item (or current folder) to clipboard |
| `Insert` / `Space` | Tag/untag item and advance to next |
| `Ctrl + A` | Tag/untag all items in active pane |
| `Ctrl + O` | Focus/unfocus the bottom NC command line (`d:`, `cd ..`, or any `cmd.exe` command) |
| `Ctrl + Z` | Undo folder navigation (`Backspace`, `Ctrl+E`, `Ctrl+U`, `Ctrl+J`, `cd`, drive switch) |
| `Ctrl + E` | Open active folder in the opposite pane (Equalize panels) |
| `Ctrl + U` | Swap left and right panes |
| `Ctrl + R` | Refresh both panes and previews |
| `Ctrl + T` / `CMD` | Open external Command Prompt (`cmd.exe`) in active folder |
| `Ctrl + J` | Jump to selected search hit's folder on any drive |
| `F` *(with Preview on)* | Toggle borderless fullscreen for active preview (image, video, text/NFO) |
| `Left` / `Right` *(video)* | Seek video -5s / +5s (`Ctrl + Left/Right` for -30s / +30s) |
| `Up` / `Down` *(fullscreen)* | Next / previous image, media, or text/NFO file |
| `Space` *(fullscreen video)* | Pause / play video |
| `F` / `Esc` *(fullscreen)* | Exit fullscreen |
| `F2` | Rename selected file or folder |
| `F5` | Copy selected/tagged items |
| `F6` | Move selected/tagged items |
| `F7` | Create new folder |
| `F8` / `Delete` | Delete selected/tagged items (keeps cursor position) |
| `Ctrl + F` / `Alt + F7` | Search with Everything (`es.exe`) |
