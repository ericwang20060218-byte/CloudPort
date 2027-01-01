# 云港 CloudPort

**在 Windows 上把大文件传到 iCloud 云盘，无需把整个云盘接入文件资源管理器。**

云港是面向中国大陆区 iCloud 云盘（云上贵州）的图形化桌面客户端。选好云端目录，把视频、照片或项目压缩包拖进窗口，确认后就能上传。原文件留在电脑，云端其他文件不会跟着下载。

### [⬇ 直接下载 Windows x64 免安装版](https://github.com/ericwang20060218-byte/CloudPort/releases/latest/download/CloudPort-Windows-x64.zip)

**v0.3.2** · Windows 11 x64 · 中文深色界面 · [更新说明](https://github.com/ericwang20060218-byte/CloudPort/releases/latest) · [SHA-256 校验文件](https://github.com/ericwang20060218-byte/CloudPort/releases/latest/download/CloudPort-Windows-x64.zip.sha256) · [MIT 开源](LICENSE)

完整解压 ZIP，双击 **`CloudPort.exe`**。压缩包已包含传输引擎，请保留同目录的 `rclone-cn.exe`。无需编译或另装 iCloud 客户端。

## 注意事项

**建议使用中国大陆出口 IP 直连云上贵州。** 请尽量避免让云港流量经过 VPN 或代理。它们可能改变网络出口或延长传输路径，导致登录或传输超时。若遇到超时，请先确认云港流量走直连线路，再重试。

![云港传输列表，展示上传进度、速度、预计剩余时间和等待中的文件](docs/queue.png)

## 为什么用云港

| 你想做的事 | 云港怎么做 |
| --- | --- |
| 从 Windows 上传大视频 | 拖入文件，查看已传大小、速度、百分比和预计剩余时间。传完核对云端大小，核对通过才显示 100%。 |
| 只把选中的内容传上去 | 每次上传都是单向复制。源文件保留，不自动同步后续修改，也不会把云端目录回传到本机。 |
| 不在文件资源管理器里展示网盘 | 云港不挂载盘符，不创建网盘快捷方式、符号链接或占位文件。登录后在云港窗口里浏览目录。 |
| 用图形界面管理文件 | 双击进入目录，拖放上传，右键重命名或移动。删除和覆盖前会询问。首次登录需要在独立的 rclone 窗口完成验证。 |

**单向上传的范围**　云港仍支持你主动下载文件、移动或删除云端项目。手动下载的副本和本机原件会出现在文件资源管理器中。如果其他软件已经同步或挂载 iCloud，云港不会隐藏或移除那些入口。

**大文件实测**　项目曾在 Windows 11 上使用同一版本的 rclone，向云上贵州 iCloud 云盘上传一个 1,025 MiB 的合成文件，云端返回的大小与本地一致。该次测试未从云端回读，也不代表单文件上限。当前版本另有本地模拟传输和 SHA-256 回读测试。实际上传受网络、剩余空间和服务限制影响。

## 第一次上传

1. **连接云盘。** 点击“连接 iCloud 云盘”，按首页提示在 rclone 窗口中选择 `drive`，完成 Apple 账户登录和双重认证。请勿分享密码或验证码。
2. **选择目标。** 双击进入云端文件夹，把本地文件或文件夹拖进窗口，也可以点击“上传文件”。先用小文件试传，确认目标目录正确。
3. **查看进度。** 在“传输列表”查看状态。单文件有可用的大小和速度信息时会估算剩余时间。需要暂停时，可选择在当前任务结束后暂停后续队列。
4. **核对结果。** 等待“已完成 · 大小匹配”。大小相同不能代替内容校验，重要文件请另留备份。

![云港图形化文件管理界面，展示云盘目录和上传、下载、移动等操作](docs/drive.png)

<details>
<summary>查看登录界面和登录数据说明</summary>

![云港登录页与 rclone 验证步骤](docs/welcome.png)

默认使用 `%LOCALAPPDATA%\CloudPort\cn-v1` 存放本机数据。未勾选“记住登录”时，程序正常关闭会尝试清理临时登录。勾选后，程序用 Windows 当前用户的 DPAPI 保护配置密钥。配置含可恢复的凭据和令牌，只在可信的个人电脑上启用。点击“退出登录”可清除保存的登录配置。

云港会清除传输子进程的代理环境变量，不修改系统代理。VPN 或 TUN 路由仍可能生效。程序没有数字签名。云港为独立开发的第三方客户端，与 Apple 和云上贵州无隶属关系。

</details>

## 传输限制与文件保护

- 暂不支持单文件断点续传，关闭程序会丢弃待传队列。传输大文件时，请保持电脑唤醒和网络连接。
- 不合并同名文件夹，不上传符号链接或未下载的占位文件。下载时请打开云端目录并选择文件。
- 删除云端文件夹会影响全部子项和其他同步设备。覆盖需要额外空间，中断可能留下 `CloudPort-new-` 或 `CloudPort-old-` 开头的文件，请核实内容后再处理。

## 开发者接入

**[CloudPort.Core](src/CloudPort.Core/README.md)** 将云港的传输与文件管理功能封装成 NuGet 包，适用于 Windows x64 上的 .NET Framework 4.8 项目。支持单向上传、下载、进度回调、目录浏览、移动、重命名与删除确认。各会话使用独立配置。

[**下载 CloudPort.Core 0.3.2 (.nupkg)**](https://github.com/ericwang20060218-byte/CloudPort/releases/download/v0.3.2/CloudPort.Core.0.3.2.nupkg) · [GitHub Packages](https://github.com/users/ericwang20060218-byte/packages/nuget/package/CloudPort.Core) · [API 文档](src/CloudPort.Core/README.md) · [本地沙盒示例](samples/CoreDemo)

无需登录 GitHub 即可使用上方下载链接。把 `.nupkg` 原样放到项目的 `packages-local` 文件夹，在目标框架为 `net48` 的项目目录中运行以下命令。

```powershell
dotnet add package CloudPort.Core --version 0.3.2 --source .\packages-local
```

从上方 Windows 免安装版中取出 `rclone-cn.exe` 放到调用程序的 EXE 旁。先用 `CloudPortClient.OpenSandbox()` 离线试跑，再用 `CloudPortClient.Connect()` 连接真实云盘。

## 复制、修改和商用

任何人都可以免费下载、使用、复制、修改、分发和商用云港，无需另行申请。按 [MIT 许可证](LICENSE)，复制或分发软件及其重要部分时，请保留版权和许可声明。随包附带的 [rclone](https://github.com/rclone/rclone/tree/babfeb468) 另附[版权与许可声明](rclone-LICENSE.txt)。

[下载源码 ZIP](https://github.com/ericwang20060218-byte/CloudPort/archive/refs/heads/main.zip) · [Fork 到自己的 GitHub 账号](https://github.com/ericwang20060218-byte/CloudPort/fork)

<details>
<summary>从源码构建、测试和打包</summary>

在 Windows 11 x64 的 PowerShell 中运行。需要系统的 .NET Framework 4.x 编译器、WPF、`curl.exe` 和可用桌面会话。

```powershell
git clone https://github.com/ericwang20060218-byte/CloudPort.git
cd CloudPort
.\build.ps1 -FetchEngine
.\build\CloudPort-Dark\CloudPort.exe
```

首次构建从 [rclone 官方测试版目录](https://beta.rclone.org/v1.77.0-beta.10970.babfeb468/) 下载固定版本的 Windows amd64 包，提取引擎并校验 SHA-256。离线构建可将同一版本的 `rclone.exe` 放到 `tools\rclone-cn.exe`。

- `.\build.ps1 -Test` 在 `work\` 下模拟云盘，生成示例截图并测试大文件回读、中文路径、进度估算、登录配置重开、覆盖、移动和删除。无需 iCloud 账户，建议预留 3 GiB 空间。
- `.\package.ps1 -Test` 重新编译通用版并测试，在 `releases\v版本号\` 生成 ZIP 和 SHA-256 校验文件。
- `-ProjectData` 仅供已有本地安装使用，从程序目录向上两级定位已有的 `private\CloudPort\cn-v1`。不要分享配置目录和真实云盘截图。

</details>

---

## 致谢

感谢 **OpenAI Codex** 协助开发云港的传输进度和剩余时间显示功能，编写并运行离线测试，整理使用文档，以及制作和验证 Windows 免安装包。

## 下载云港

**[⬇ 下载 Windows x64 免安装版 ZIP](https://github.com/ericwang20060218-byte/CloudPort/releases/latest/download/CloudPort-Windows-x64.zip)**　·　[所有版本](https://github.com/ericwang20060218-byte/CloudPort/releases)　·　[校验文件](https://github.com/ericwang20060218-byte/CloudPort/releases/latest/download/CloudPort-Windows-x64.zip.sha256)

下载后完整解压，打开 `CloudPort.exe`。GitHub 自动生成的 “Source code” 压缩包仅含源码。

[遇到问题？请在 GitHub Issues 反馈](https://github.com/ericwang20060218-byte/CloudPort/issues)。请勿公开账户信息、验证码、配置文件或真实云盘截图。
