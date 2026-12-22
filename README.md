\# PLFileBrowser



\*\*English\*\* | \[Svenska](README.sv.md)



A fast, dual-pane file manager for Windows in classic Norton Commander style, built in C# (.NET 11 WinForms) with direct integration for \*\*Everything (`es.exe`)\*\*.



!\[Screenshot of PLFileBrowser](example1.png)



\## Features



\* \*\*Dual-pane keyboard navigation:\*\* Switch panes with `Tab`, navigate with arrow keys, go up one level with `Backspace`, and open with `Enter`.

\* \*\*Blazing-fast search with Everything (`es.exe`):\*\* Press `Ctrl+F` or `Alt+F7` to search within the current folder or across the entire PC.

\* \*\*Multi-selection:\*\* Tag multiple files and folders using `Insert`, `Space`, `Ctrl+A`, or `Shift`/`Ctrl` + click.

\* \*\*File operations with real-time stats:\*\* Rename (`F2`), copy (`F5`), move (`F6`), create folder (`F7`), and delete (`F8`) with progress bars showing percentage, MB/s, and cancellation via `Esc`.

\* \*\*Bilingual UI (English / Swedish):\*\* Switch the entire interface language on the fly using the `EN` / `SV` button in the top bar.



\## Prerequisites



\* \*\*Windows 10 / 11\*\*

\* \*\*\[.NET 11 SDK](https://microsoft.com)\*\* (to build and run from source)

\* \*\*\[Everything](https://voidtools.com)\*\* running in the background and \*\*`es.exe` (Everything CLI)\*\* in your Windows `PATH` for search functionality.



\## Getting Started (Build \& Run)



1\. \*\*Clone the repository:\*\*

&#x20;  ```cmd

&#x20;  git clone https://github.com/nonecoderunner/PLFileBrowser

&#x20;  cd PLFileBrowser

&#x20;  ```



2\. \*\*Run directly from the terminal:\*\*

&#x20;  ```cmd

&#x20;  dotnet run

&#x20;  ```



3\. \*\*Build a standalone `.exe` (optional):\*\*

&#x20;  ```cmd

&#x20;  dotnet build -c Release

&#x20;  ```

&#x20;  The compiled executable will be located at `bin\\Release\\net11.0-windows\\PLFileBrowser.exe`.



\## Keyboard Shortcuts



| Key | Action |

| :--- | :--- |

| `Tab` | Switch active pane |

| `Enter` | Open folder or file |

| `Backspace` | Go up one folder level |

| `Insert` / `Space` | Tag/untag item and advance to next |

| `Ctrl + A` | Tag/untag all items in active pane |

| `F2` | Rename selected file or folder |

| `F5` | Copy selected/tagged items |

| `F6` | Move selected/tagged items |

| `F7` | Create new folder |

| `F8` / `Delete` | Delete selected/tagged items |

| `Ctrl + F` / `Alt + F7` | Search with Everything (`es.exe`) |



