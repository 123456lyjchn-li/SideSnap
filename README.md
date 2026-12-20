# SideSnap — Windows 托盘截图工具

打开后常驻任务栏右下角通知区域，支持区域与全屏截图、自选保存位置、PNG/JPEG 和剪贴板。截图仅保存在本地，软件不联网、不上传图片。

## 下载

**[下载最新版本](https://github.com/123456lyjchn-li/SideSnap/releases/latest)**

在 Release 的 Assets 中下载 **SideSnap.exe**，或下载 **SideSnap-Windows-x64.zip** 后解压。双击 EXE 即可运行，无需单独安装 .NET 或管理员权限。首次启动会显示设置窗口，之后常驻托盘。

- 支持 Windows 10/11 **x64**。不支持 Linux、macOS 或 32 位 Windows；ARM64 未测试。
- 图标可能在右下角 **^ 隐藏图标**中，可将它拖到可见区域。
- 关闭设置窗口不会退出软件；要结束程序，请右键托盘图标 → **退出 SideSnap**。
- 程序未签名，Windows 可能提示未知发布者。请核对来源及随版本发布的 `SHA256SUMS.txt`，不要关闭系统安全防护。

## 使用

| 操作 | 快捷键或入口 |
|---|---|
| 拖选截图位置与范围 | `Ctrl + Alt + A`，或双击托盘图标 |
| 保存选区 | 松开鼠标后按 `Enter`，或点“保存” |
| 重新选择范围 | 在截图界面重新拖动鼠标 |
| 取消 | `Esc`、鼠标右键，或点“取消” |
| 截取鼠标所在显示器 | `Ctrl + Alt + F` |
| 截取所有显示器 | 托盘菜单 → 所有显示器 |
| 修改保存位置与格式 | `Ctrl + Alt + S`，或托盘菜单 → 设置 / 保存位置 |
| 打开图片和文件夹 | 托盘菜单 → 打开最近一张截图 / 打开截图文件夹 |

截图界面显示桌面的静态快照，遮罩和按钮不会出现在最终图片里。可以跨显示器选区，支持左侧负坐标显示器。低于 2 × 2 像素的选区不保存。

## 保存选项

1. 默认保存到系统“图片”文件夹下的 `SideSnap` 子目录；在设置中选择其他文件夹并点“保存设置”即可更改。
2. 可选 **PNG 无损**或 **JPEG（质量 92）**。
3. 勾选 **每次截图后询问保存位置**，即可逐次选择路径和格式；取消另存为不会保存或更改剪贴板。
4. 默认同时复制图片到剪贴板，可直接粘贴到聊天或文档。剪贴板被占用不影响本地保存。
5. 保存成功后可显示通知，点击通知打开最近保存的图片。

自动文件名包含时间、毫秒和随机后缀，不覆盖既有图片。只有在另存为对话框明确确认覆盖时才替换文件；先写入完整临时文件，再移动到目标路径。

设置保存在 `%LOCALAPPDATA%\SideSnap\settings.json`，重启后保留。软件不添加开机启动项，不自动采集屏幕。

## 验证与限制

- 提供 16 项自动化逻辑测试，覆盖选区方向、边界裁剪、负坐标、高分辨率及设置序列化。
- GitHub Actions 使用 Windows runner 构建自包含单文件 EXE，并运行逻辑测试；具体运行结果见 [Actions](https://github.com/123456lyjchn-li/SideSnap/actions)。
- 尚未在真实用户 Windows 桌面上完成托盘、快捷键、剪贴板及混合缩放多显示器的交互实测。
- 快捷键被其他软件占用时会提示冲突，仍可使用托盘菜单。
- 无法保证截取 DRM 受保护内容、UAC 安全桌面、锁屏或某些远程桌面会话。

## 从源码构建

安装 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)，在源码目录执行：

```powershell
dotnet run --project Tests/SideSnap.Tests.csproj -c Release
dotnet publish SideSnap.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:PublishReadyToRun=false -o publish
```

输出为 `publish/SideSnap.exe`。首次启动可能需要数秒解压本机运行库到系统临时目录。图标以 `Assets/SideSnap.ico.b64` 保存，构建时自动解码并嵌入 EXE 和托盘资源。

## 自动发布

推送到 `main`、推送 `v*` 标签，或手动运行 **Build Windows EXE**，会测试、编译并发布 EXE、便携 ZIP、源码 ZIP 与 SHA-256 校验文件。分支构建版本为 `v1.0.0-build.<运行序号>`。

## 许可

[MIT License](LICENSE)。
