# QuickDrop 2.1.0 快速入门

[English](../README.md) · [**下载**](https://request10hour.github.io/rustdesk-quickdrop/zh-cn/#downloads) · [兼容性与测试](compatibility.md)

QuickDrop 是一款非官方的 RustDesk 辅助工具。粘贴包含文件名的完整路径，即可直接在 QuickDrop 中收发文件。无需打开 RustDesk 文件传输窗口，也不使用鼠标或键盘宏。

> 需要安装匹配的官方 RustDesk 1.5.5 桌面版。连接前会校验已安装的核心库。 [发布说明](https://github.com/request10hour/rustdesk-quickdrop/releases/tag/v2.1.0)

## 使用前的准备

- **Windows** · 直接运行 EXE 或使用 MSI 为当前用户安装。请选择与 RustDesk 架构一致的版本。x64 需要 .NET Framework 4.8，ARM64 需要 4.8.1。
- **Linux** · 安装适合发行版的软件包，然后运行 quickdrop。压缩包请解压后运行 ./QuickDrop/quickdrop。需要 Python 3.9 及以上版本与 Tk 8.6 及以上版本。运行 quickdrop --doctor 检查兼容性。
- **macOS** · Intel 和 Apple Silicon 共用一个 ZIP。将 RustDesk 放在“应用程序”中，在 python.org 安装适合当前架构且带有 Tk 的 Python。尚未在 Mac 上运行测试。未经签名和公证，macOS 可能阻止启动。

下载文件未签名，打开前请核对 SHA-256。 [SHA-256](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/SHA256SUMS.txt)

## 选择会话

在 QuickDrop 中选择会话。如果 Linux 或 macOS 隐藏了会话标题，可以输入 RustDesk 数字 ID。

用 RustDesk 连接远程设备，然后在 QuickDrop 的会话菜单中选择该设备。QuickDrop 只读取 RustDesk 的窗口和标签页标题，通过数字 ID 识别设备。支持 `ID@主机名` 格式，不支持别名。你可以在同一菜单的 **语言** 选项中切换界面语言。拖动白色空白区域可移动窗口。

QuickDrop 会另建一个专用于文件传输的连接，需要对方允许文件传输。RustDesk 核心可能使用已记住的登录信息，也可能要求输入密码、验证码或等待对方批准。QuickDrop 不直接读取已保存的登录凭据，也不保存密码或验证码。

## 从远程设备接收

粘贴远程文件的完整路径，例如 `/home/demo/exports/cover.png`，然后点击 **接收**。第一次选择的本地保存文件夹会在下次启动时保留。文件夹按钮只显示最后一级文件夹名称。将鼠标指针停在按钮上可查看完整路径，点击可更改保存位置。

## 从本机发送

Windows 可从资源管理器拖放。Linux 和 macOS 可右键点击路径栏来选择文件或文件夹。 首次点击 **发送** 时，会显示远程文件夹输入框。输入远程设备上已有文件夹的完整路径，例如 `/home/demo/inbox`，再次点击 **发送**。QuickDrop 会按设备记住目标文件夹，直到退出应用。右键点击 **发送** 可更改目标位置。

## 批量传输和取消

- 每行粘贴一条路径。传输文件夹时会包含所有子文件夹、隐藏项和空文件夹。
- 不覆盖文件，也不合并文件夹。如果目标位置已有同名项，请更换保存位置。不支持链接和 Windows 无法使用的名称。
- 在 QuickDrop 中查看进度。按 **Esc** 可取消当前传输和排队中的任务。已传输的项目会保留，远程设备上也可能留下未传完的数据。

## 兼容性

本项目由第三方独立开发，与 RustDesk 官方无关。 需要安装匹配的官方 RustDesk 1.5.5 桌面版。连接前会校验已安装的核心库。 [RustDesk 1.5.5](https://github.com/rustdesk/rustdesk/releases/tag/1.5.5) · [SHA-256](compatibility.md)
