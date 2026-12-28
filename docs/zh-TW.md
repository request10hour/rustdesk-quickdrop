# QuickDrop 2.0.0 快速上手

[English](../README.md) · [下載 QuickDrop.exe](https://github.com/request10hour/rustdesk-quickdrop/releases/latest/download/QuickDrop.exe)

QuickDrop 是一款非官方的 RustDesk 輔助工具。貼上包含檔名的完整路徑，即可直接在 QuickDrop 收發檔案。無須開啟 RustDesk 的檔案傳輸視窗，也不會使用滑鼠或鍵盤巨集。

> 需要 Windows x64、.NET Framework 4.8 和安裝版 **RustDesk 1.5.5+73 Windows x64**。僅支援 [DLL 的 SHA-256](../README.md#compatibility-and-privacy) 與測試版本相符的組建。

## 選擇工作階段

先用 RustDesk 連上遠端裝置，再從 QuickDrop 的工作階段選單選取該裝置。QuickDrop 只讀取 RustDesk 的視窗和分頁標題，透過數字 ID 識別裝置。支援 `ID@主機名稱` 格式，不支援別名。你也可以從這個選單的 **語言** 選項切換介面語言。拖曳白色空白處即可移動視窗。

QuickDrop 會另外建立一條檔案傳輸專用連線，需要對方允許傳輸。RustDesk 核心可能使用已記住的登入資訊，也可能要求輸入密碼、驗證碼或等候對方核准。QuickDrop 不會直接讀取已儲存的登入憑證，也不會儲存密碼或驗證碼。

## 從遠端裝置接收

貼上遠端檔案的完整路徑，例如 `/home/demo/exports/cover.png`，再按一下 **接收**。第一次選擇的本機儲存資料夾會保留到下次啟動。資料夾按鈕只顯示最後一層的資料夾名稱。將滑鼠指標移到按鈕上可查看完整路徑，按一下即可更改儲存位置。

## 從這台電腦傳送

從檔案總管拖入檔案或資料夾，也可以貼上本機的完整路徑。第一次按下 **傳送** 時，會顯示遠端資料夾輸入欄。輸入遠端裝置上現有資料夾的完整路徑，例如 `/home/demo/inbox`，再按一次 **傳送**。QuickDrop 會分別記住每台裝置的目的地，直到結束程式。如要更改，請在 **傳送** 上按滑鼠右鍵。

## 批次傳輸與取消

- 每行貼上一個路徑。傳輸資料夾時，也會包含所有子資料夾、隱藏項目和空白資料夾。
- 不會覆寫檔案或合併資料夾。目的地已有同名項目時，請更換儲存位置。不支援連結和 Windows 無法使用的名稱。
- 在 QuickDrop 查看進度。按 **Esc** 可取消目前和佇列中的傳輸。已完成的項目會保留，遠端裝置上也可能留下未傳完的資料。

## 相容性

QuickDrop 未隨附 RustDesk，使用的是已安裝的 `librustdesk.dll`。RustDesk 的 [內部 Flutter 介面](https://github.com/rustdesk/rustdesk/blob/1.5.5/src/flutter_ffi.rs) 可能隨組建版本變更，因此 QuickDrop 只會載入 SHA-256 與測試版本相符的 DLL。
