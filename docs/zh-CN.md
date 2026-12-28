# QuickDrop 2.0.0 快速入门

[English](../README.md) · [下载 QuickDrop.exe](https://github.com/request10hour/rustdesk-quickdrop/releases/latest/download/QuickDrop.exe)

QuickDrop 是一款非官方的 RustDesk 辅助工具。粘贴包含文件名的完整路径，即可直接在 QuickDrop 中收发文件。无需打开 RustDesk 文件传输窗口，也不使用鼠标或键盘宏。

> 需要 Windows x64、.NET Framework 4.8 和安装版 **RustDesk 1.5.5+73 Windows x64**。仅支持 [DLL 的 SHA-256](../README.md#compatibility-and-privacy) 与已验证版本一致的构建。

## 选择会话

用 RustDesk 连接远程设备，然后在 QuickDrop 的会话菜单中选择该设备。QuickDrop 只读取 RustDesk 的窗口和标签页标题，通过数字 ID 识别设备。支持 `ID@主机名` 格式，不支持别名。你可以在同一菜单的 **语言** 选项中切换界面语言。拖动白色空白区域可移动窗口。

QuickDrop 会另建一个专用于文件传输的连接，需要对方允许文件传输。RustDesk 核心可能使用已记住的登录信息，也可能要求输入密码、验证码或等待对方批准。QuickDrop 不直接读取已保存的登录凭据，也不保存密码或验证码。

## 从远程设备接收

粘贴远程文件的完整路径，例如 `/home/demo/exports/cover.png`，然后点击 **接收**。第一次选择的本地保存文件夹会在下次启动时保留。文件夹按钮只显示最后一级文件夹名称。将鼠标指针停在按钮上可查看完整路径，点击可更改保存位置。

## 从本机发送

从文件资源管理器拖入文件或文件夹，也可以粘贴本地完整路径。首次点击 **发送** 时，会显示远程文件夹输入框。输入远程设备上已有文件夹的完整路径，例如 `/home/demo/inbox`，再次点击 **发送**。QuickDrop 会按设备记住目标文件夹，直到退出应用。右键点击 **发送** 可更改目标位置。

## 批量传输和取消

- 每行粘贴一条路径。传输文件夹时会包含所有子文件夹、隐藏项和空文件夹。
- 不覆盖文件，也不合并文件夹。如果目标位置已有同名项，请更换保存位置。不支持链接和 Windows 无法使用的名称。
- 在 QuickDrop 中查看进度。按 **Esc** 可取消当前传输和排队中的任务。已传输的项目会保留，远程设备上也可能留下未传完的数据。

## 兼容性

QuickDrop 不附带 RustDesk，使用的是已安装的 `librustdesk.dll`。RustDesk 的 [内部 Flutter 接口](https://github.com/rustdesk/rustdesk/blob/1.5.5/src/flutter_ffi.rs) 可能随构建版本变化，因此 QuickDrop 只加载 SHA-256 与已验证版本一致的 DLL。
