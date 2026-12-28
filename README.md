![QuickDrop for RustDesk. Paste the full path. Send or receive.](assets/hero.png)

<p align="center">
  <a href="https://github.com/request10hour/rustdesk-quickdrop/releases/latest/download/QuickDrop.exe"><strong>↓ Download QuickDrop.exe</strong></a> &nbsp; · &nbsp;
  <a href="https://github.com/request10hour/rustdesk-quickdrop/releases/latest">Release notes &amp; SHA-256</a> &nbsp; · &nbsp;
  <a href="#build-from-source">Build from source</a>
</p>

<p align="center">
  <a href="docs/ko.md">한국어</a> · <b>English</b> · <a href="docs/ja.md">日本語</a> · <a href="docs/zh-CN.md">简体中文</a> · <a href="docs/zh-TW.md">繁體中文</a> · <a href="docs/es.md">Español</a> · <a href="docs/fr.md">Français</a> · <a href="docs/de.md">Deutsch</a> · <a href="docs/pt-BR.md">Português</a>
</p>

**QuickDrop** is a small Windows companion for [RustDesk](https://github.com/rustdesk/rustdesk). If you already have a path like `/home/demo/exports/cover.png`, paste the whole thing. QuickDrop opens the folder in RustDesk, checks the full filename and requests the transfer. Even a long filename can stay exactly as you copied it.

**Windows x64** · .NET Framework 4.8 · Portable EXE · 9 interface languages · Unofficial project

## Your first transfer

1. Connect to the remote computer with RustDesk. Make sure the session allows file transfers.
2. Run **QuickDrop.exe** on the Windows computer you control. Check the session name at the top. Click it to switch devices.
3. Paste one or more full paths and choose a direction.

| Direction | What to paste or drop | Where it goes |
| --- | --- | --- |
| **↓ Receive** | A remote path such as `/home/demo/exports/cover.png` | Choose a folder on the first download. QuickDrop remembers it. |
| **↑ Send** | A local path such as `C:\Work\cover.png`, or files and folders from Explorer | The folder open in RustDesk’s remote pane. Right-click **Send** to specify another existing folder. |

Hover over the folder button to see the full download location. Click it to change folders. Drag the white margin to move the window, or use the pin to keep it on top.

> **Keep RustDesk visible while QuickDrop selects an item.** The File Transfer window may come to the front. Leave its tabs, search fields and selection alone until the request is submitted. Use RustDesk to monitor progress, resolve conflicts or cancel a running transfer.

## Files and folders in one batch

Paste one source path per line. For example, to receive two files and a directory together, paste these lines and click **Receive**.

```text
/home/demo/exports/cover.png
/home/demo/exports/cover-final.png
/home/demo/exports/review notes/
```

QuickDrop queues each distinct path in order. A folder uses RustDesk’s directory transfer. If a download name already exists, choose another destination. Items from different folders with the same name should be transferred separately.

| Shortcut | Action |
| --- | --- |
| <kbd>Ctrl</kbd> + <kbd>V</kbd> | Paste paths or copied Explorer items |
| <kbd>Ctrl</kbd> + <kbd>Enter</kbd> | Receive from the path field |
| <kbd>Esc</kbd> | Stop submitting more items while QuickDrop has focus. Existing jobs stay in RustDesk. |

## Languages

QuickDrop follows the Windows display language and falls back to English. Open the session menu and select **Language** to override it. You can use a different language in RustDesk.

![The same QuickDrop window in Korean, English, Japanese, Simplified Chinese, Traditional Chinese, Spanish, French, German and Brazilian Portuguese](assets/languages.png)

## Compatibility and privacy

- **How it works.** QuickDrop reads the Windows accessibility labels of the [RustDesk file manager](https://github.com/rustdesk/rustdesk/blob/1.5.5/flutter/lib/desktop/pages/file_manager_page.dart), navigates to the folder, checks the exact match and verifies the selection highlight. RustDesk handles authentication, permissions and file transport. No extra software is installed on the remote computer.
- **Tested setup.** A Windows x64 client running RustDesk 1.5.5 in Korean received a file from a Linux computer. Multi-item selection and folder matching were checked in both directions. Uploads and recursive folder transfers still need end-to-end testing. RustDesk layout, theme or language changes can affect recognition.
- **Session choice.** Give connected devices distinct display names. If a session uses an alias or needs authentication, open its File Transfer tab in RustDesk first. Check the destination before sending.
- **Paths.** Use absolute Windows drive paths or remote Unix paths. Root transfers, UNC shares and relative paths are unsupported. Hidden files follow RustDesk settings.
- **Local settings.** QuickDrop stores the download folder and language under `%LOCALAPPDATA%\QuickDrop`. It does not read RustDesk passwords or keep a transfer history. RustDesk manages its own history and logs.

## Build from source

On Windows x64 with .NET Framework 4.8, open PowerShell in the repository root and run

```powershell
.\build.ps1 -Test
```

This builds the icon, embeds the UI and translations, creates `QuickDrop.exe`, and runs the path and language tests. The tests do not connect to a remote computer.

The portable binary is unsigned. To compare its digest with the one on the [release page](https://github.com/request10hour/rustdesk-quickdrop/releases/latest), run

```powershell
Get-FileHash .\QuickDrop.exe -Algorithm SHA256
```

Found a problem? [Open an issue](https://github.com/request10hour/rustdesk-quickdrop/issues/new) with the RustDesk version, interface language, display scaling and steps to reproduce. Remove real device IDs, filenames and private paths from screenshots.

QuickDrop is an independent community project. It is not affiliated with the RustDesk team.
