# QuickDrop 快速上手

[English](../README.md) · [下載 QuickDrop.exe](https://github.com/request10hour/rustdesk-quickdrop/releases/latest/download/QuickDrop.exe)

QuickDrop 是一款非官方的 RustDesk 輔助工具，可透過現有連線收發檔案。使用時需要 Windows x64 和 .NET Framework 4.8。

## 選擇工作階段

請先在 RustDesk 確認對方已允許檔案傳輸，再開啟檔案傳輸視窗。如果同時連上多部裝置，請確認每個工作階段的顯示名稱都不同。

啟動 QuickDrop，從工作階段選單選取目標裝置。你也可以從這個選單切換介面語言。拖曳視窗的白色空白處，將 QuickDrop 移到旁邊，讓 RustDesk 的檔案傳輸視窗保持清楚可見。

## 從遠端裝置接收

貼上包含檔名的完整路徑，例如 `/home/demo/exports/cover.png`，再按一下 **接收**。第一次接收時，請選擇這台電腦上的儲存資料夾。將滑鼠指標移到資料夾按鈕上，即可查看完整的儲存路徑。

## 從這台電腦傳送

從檔案總管將檔案或資料夾拖放到 QuickDrop，再按一下 **傳送**。預設會傳到 RustDesk 遠端窗格中目前開啟的資料夾。如要更改目的地，請在 **傳送** 上按滑鼠右鍵，輸入遠端資料夾的路徑。

收發多個檔案或資料夾時，可以一次貼上多個路徑，每行一個。

## 確認進度

QuickDrop 顯示已送出要求時，檔案可能仍在傳輸中。請在 RustDesk 確認是否傳輸完成。目前僅在韓文介面的 RustDesk 1.5.5 上透過實際連線驗證了下載功能。
