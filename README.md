![QuickDrop for RustDesk. Paste the full path. Send or receive.](assets/hero.png)

<p align="center">
  <a href="https://github.com/request10hour/rustdesk-quickdrop/releases/latest/download/QuickDrop.exe"><strong>↓ Download QuickDrop.exe</strong></a> &nbsp; · &nbsp;
  <a href="https://github.com/request10hour/rustdesk-quickdrop/releases/latest">Release notes &amp; SHA-256</a> &nbsp; · &nbsp;
  <a href="#build-from-source">Build from source</a>
</p>

<p align="center">
  <a href="docs/ko.md">한국어</a> · <b>English</b> · <a href="docs/ja.md">日本語</a> · <a href="docs/zh-CN.md">简体中文</a> · <a href="docs/zh-TW.md">繁體中文</a> · <a href="docs/es.md">Español</a> · <a href="docs/fr.md">Français</a> · <a href="docs/de.md">Deutsch</a> · <a href="docs/pt-BR.md">Português</a>
</p>

**QuickDrop 2.0.0** is a compact, unofficial Windows companion for [RustDesk](https://github.com/rustdesk/rustdesk). Paste the entire path, including the filename, and transfer files directly from QuickDrop. You can leave RustDesk’s File Transfer window closed. QuickDrop uses no mouse or keyboard macros.

> **Compatibility** · Windows x64, .NET Framework 4.8 and the installed **RustDesk 1.5.5+73 Windows x64** client are required. QuickDrop accepts only the [tested core DLL](#compatibility-and-privacy). A different build with the same version label may fail this check.

## Your first transfer

1. Connect to the remote computer in RustDesk. Check that the session label shows a numeric ID, optionally followed by `@hostname`. Aliases are unsupported. “Studio PC” in the screenshots is a placeholder.
2. Run **QuickDrop.exe** on your Windows PC. Choose the device from the session menu at the top. The remote device needs no extra software.
3. Use **Receive** or **Send** below. QuickDrop opens a separate, authorized file-only connection. If prompted, complete RustDesk authentication or wait for approval on the remote device.

| Direction | Source | Destination |
| --- | --- | --- |
| **↓ Receive** | Paste a remote path such as `/home/demo/exports/cover.png` and click **Receive**. | Choose a local folder on the first download. QuickDrop remembers it across launches. The folder button shows the last folder name. Hover to see the full path or click to change it. |
| **↑ Send** | Paste a local path such as `C:\Work\cover.png`, or drag files and folders from Explorer into QuickDrop. | Click **Send** to reveal the remote folder field. Enter the full path of an existing folder, such as `/home/demo/inbox`, then click **Send** again. QuickDrop remembers it for that device until you exit. Right-click **Send** to change it. |

Watch progress in QuickDrop. Drag the white margin to move the window or use the pin to keep it on top.

## Files and folders in one batch

Paste **one full source path per line**. For example, paste these lines and click **Receive** for two files and a folder.

```text
/home/demo/exports/cover.png
/home/demo/exports/cover-final.png
/home/demo/exports/review notes/
```

- Folder transfers include nested files, hidden items and empty folders. Check the contents before sending.
- QuickDrop skips duplicate paths. It won’t overwrite files or merge folders. If names conflict, choose a different destination or transfer the items separately.
- Use absolute drive paths or remote Unix paths. Links, names that Windows cannot save, UNC shares and transfers of an entire root directory are unsupported.

| Shortcut | Action |
| --- | --- |
| <kbd>Ctrl</kbd> + <kbd>V</kbd> | Paste paths or items copied in Explorer. |
| <kbd>Ctrl</kbd> + <kbd>Enter</kbd> | Receive while the path field has focus. |
| <kbd>Esc</kbd> | Cancel the current transfer and stop the queue while QuickDrop has focus. |

Cancellation leaves completed items in place. Partial files or folders may remain on the remote device. Check the destination before retrying.

## Languages

QuickDrop follows the Windows display language and falls back to English. Choose **Language** in the session menu to change it.

![QuickDrop in Korean, English, Japanese, Simplified Chinese, Traditional Chinese, Spanish, French, German and Brazilian Portuguese](assets/languages.png)

## Compatibility and privacy

QuickDrop reads running RustDesk window and tab labels to identify the selected peer. It does not control RustDesk’s interface. Its own transfer connection requires file-transfer permission and can prompt for a password, a verification code or remote approval, even during an active desktop session.

RustDesk’s core can use a remembered login. QuickDrop does not read stored credentials or save passwords or verification codes. It stores the download folder and language under `%LOCALAPPDATA%\QuickDrop`. RustDesk manages its own settings and logs.

QuickDrop loads `librustdesk.dll` from your RustDesk installation. RustDesk is distributed separately. The [internal Flutter bridge](https://github.com/rustdesk/rustdesk/blob/1.5.5/src/flutter_ffi.rs) can change between builds. QuickDrop checks the DLL’s SHA-256 before loading it and stops if the digest differs.

| RustDesk component | Required SHA-256 |
| --- | --- |
| `librustdesk.dll` · 1.5.5+73 x64 | `0CD52912D9A428044627A2F74CFB8FE7E7D0BA05D48F1296428442F2F4DCF05E` |

## Build from source

Open PowerShell in the repository root on Windows x64 with .NET Framework 4.8 and run

```powershell
.\build.ps1 -Test
```

This creates `QuickDrop.exe` and runs the project tests. The portable executable is unsigned. To compare its own SHA-256 with the value on the [release page](https://github.com/request10hour/rustdesk-quickdrop/releases/latest), run

```powershell
Get-FileHash .\QuickDrop.exe -Algorithm SHA256
```

When [reporting a problem](https://github.com/request10hour/rustdesk-quickdrop/issues/new), include both software versions, the transfer direction and steps to reproduce. Remove device IDs, private paths and credentials from examples and screenshots.
