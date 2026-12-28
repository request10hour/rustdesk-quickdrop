# QuickDrop 快速入门

[English](../README.md) · [下载 QuickDrop.exe](https://github.com/request10hour/rustdesk-quickdrop/releases/latest/download/QuickDrop.exe)

QuickDrop 是一款非官方的 RustDesk 辅助工具，可以通过已连接的会话收发文件。运行环境为 Windows x64 和 .NET Framework 4.8。

## 选择会话

在 RustDesk 中确认对方已允许文件传输，然后打开文件传输窗口。如果同时连接了多台设备，请确保各个会话的显示名称互不相同。

启动 QuickDrop，在会话菜单中选择目标设备。你也可以在这个菜单中切换界面语言。拖动窗口的白色空白区域，把 QuickDrop 移到旁边，让 RustDesk 的文件传输窗口保持可见。

## 从远程设备接收

粘贴包含文件名的完整路径，例如 `/home/demo/exports/cover.png`，然后点击 **接收**。首次接收时，选择本机的保存文件夹。将鼠标指针停在文件夹按钮上，即可查看完整的保存路径。

## 从本机发送

将文件或文件夹从文件资源管理器拖放到 QuickDrop，然后点击 **发送**。默认会发送到 RustDesk 远程窗格中当前打开的文件夹。要更改目标位置，请右键点击 **发送** 并输入远程文件夹路径。

收发多个文件或文件夹时，可以一次粘贴多条路径，每行一条。

## 确认进度

QuickDrop 显示已提交请求时，文件可能仍在传输中。请在 RustDesk 中确认传输是否完成。目前仅在韩语界面的 RustDesk 1.5.5 上通过实际连接验证了下载功能。
