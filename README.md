# 云港 CloudPort

云港是一个面向中国大陆区 iCloud 云盘（云上贵州）的 Windows 桌面客户端。你可以按需上传文件夹、下载选中的文件、整理云端目录。程序只执行你发起的操作，不会在后台同步整个云盘。

**0.3.1 深色预览版** · Windows 11 x64 · C# / WPF · MIT

![云港的云盘列表，使用界面测试生成的示例数据](docs/drive.png)

## 从源码运行

在 Windows 11 x64 上打开 PowerShell，进入仓库根目录。构建脚本使用系统的 .NET Framework 4.x 编译器、WPF 和 `curl.exe`，需要可用的桌面会话。

```powershell
.\build.ps1 -FetchEngine
.\build\CloudPort-Dark\CloudPort.exe
```

首次构建会从 [rclone 官方测试版目录](https://beta.rclone.org/v1.77.0-beta.10970.babfeb468/) 下载 Windows amd64 包，提取引擎并校验 SHA-256。后续可直接运行 `.\build.ps1`。离线构建时，将同一版本的 `rclone.exe` 保存为 `tools\rclone-cn.exe`。脚本会拒绝哈希不符的文件。

运行时请将 `CloudPort.exe` 与 `rclone-cn.exe` 放在同一目录。程序没有数字签名。云港是独立开发的第三方客户端，与 Apple 和云上贵州无隶属关系。

## 连接与使用

1. 点击连接，在 rclone 终端里选择 `drive`，按提示完成 Apple 账户登录和双重认证。连接后先用一个可丢弃的小文件测试。程序会清除传输子进程的代理环境变量，VPN 或 TUN 路由仍可能生效。
2. 双击进入文件夹，拖入本地文件或文件夹上传。下载时进入目录并选中文件。上传不会合并同名文件夹，也不接受符号链接和未下载的占位文件。0.3.1 修复了路径含全角冒号（`：`）时上传失败的问题。
3. 用右键菜单移动、重命名或删除选中项。覆盖同名文件会逐项询问。队列可在当前任务结束后暂停，关闭程序会丢弃待传队列。暂不支持单文件断点续传。

**删除云端文件夹会影响其全部内容和其他同步设备。** 覆盖云端文件需要额外空间，操作中断可能留下 `CloudPort-new-` 或 `CloudPort-old-` 开头的文件。先检查内容再清理。传输大小校验不能替代完整性校验，请另存重要文件的备份。

## 登录数据

默认构建使用 `%LOCALAPPDATA%\CloudPort\cn-v1`。不勾选“记住登录”时，程序会在正常关闭时尝试清理临时登录。勾选后，程序用 Windows 当前用户的 DPAPI 保护配置密钥。加密配置内含可恢复的凭据和令牌，只在可信的个人电脑上启用。退出登录可清除已保存的配置。

`-ProjectData` 仅用于已有本地安装。该构建从程序目录向上两级查找已有的 `private\CloudPort\cn-v1`，不会迁移登录数据。请勿上传或分享配置目录、密钥、验证码和真实云盘截图。

## 离线测试

```powershell
.\build.ps1 -Test
```

准备好引擎后运行。构建会用示例数据生成界面截图，测试在 `work\` 下创建独立的本地目录模拟云盘，无需 iCloud 账号。请预留至少 3 GiB 可用空间。测试覆盖 1,025 MiB 文件传输与回读哈希、中文路径、登录配置重开、同名冲突、移动、重命名和删除确认。测试结果不代表真实云端服务的可用性。

## 许可

云港源码采用 [MIT 许可证](LICENSE)。传输引擎 [rclone](https://github.com/rclone/rclone/tree/babfeb468) 单独下载，其版权及许可见 [rclone-LICENSE.txt](rclone-LICENSE.txt)。
