# CloudPort.Core

在 Windows x64 程序里使用云港的 iCloud 云盘传输和文件管理功能。面向 **.NET Framework 4.8**，与云港桌面版共用引擎代码，无需引用 WPF。

## 安装 0.3.2

**免登录下载**　将 [CloudPort.Core.0.3.2.nupkg](https://github.com/ericwang20060218-byte/CloudPort/releases/download/v0.3.2/CloudPort.Core.0.3.2.nupkg) 原样放入项目下的 `packages-local` 目录。在项目目录运行以下命令。

```powershell
dotnet add package CloudPort.Core --version 0.3.2 --source .\packages-local
```

**通过 [GitHub Packages](https://github.com/users/ericwang20060218-byte/packages/nuget/package/CloudPort.Core) 安装**　先按 [GitHub NuGet 身份验证说明](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry) 配置包源 `https://nuget.pkg.github.com/ericwang20060218-byte/index.json`。即使包已公开，使用该源仍需认证。请勿将令牌提交到代码仓库。

```powershell
dotnet add package CloudPort.Core --version 0.3.2
```

## 运行条件

1. 目标框架设为 `net48`，平台设为 x64。
2. 从 [云港 v0.3.2 免安装包](https://github.com/ericwang20060218-byte/CloudPort/releases/download/v0.3.2/CloudPort-Windows-x64.zip) 中取出 `rclone-cn.exe`，放在**调用程序的 EXE 旁边**。NuGet 包不捆绑该引擎。分发时保留 `rclone-LICENSE.txt`。
3. 仅支持固定版本的 rclone（`v1.77.0-beta.10970.babfeb468`）。库在启动时校验 SHA-256，值为 `5097229E540A7E6BF26FCDFC0AB1A124F9076575583927C94A226793B7CE8BB2`。

## 先用本地沙盒试跑

```csharp
using System;
using CloudPort.Core;

class Demo
{
    static void Main()
    {
        using (var drive = CloudPortClient.OpenSandbox())
        {
            drive.CreateFolder("", "旅行");
            foreach (var item in drive.List())
                Console.WriteLine(item.Name);
        }
    }
}
```

`OpenSandbox()` 创建一个空的、仅在本机使用的临时云盘，无需 Apple 账户。释放会话会删除该临时目录及其中的测试内容。可运行[完整离线示例](https://github.com/ericwang20060218-byte/CloudPort/tree/main/samples/CoreDemo)验证传输、重命名和删除保护。

## 连接真实云盘

建议使用中国大陆出口 IP 直连云上贵州。VPN 或代理如果改变出口或绕路，可能导致登录或传输超时。

```csharp
using (var drive = CloudPortClient.Connect())
{
    foreach (var item in drive.List())
        Console.WriteLine(item.Name);

    // 取消注释后，会把指定文件上传至云盘根目录。
    // drive.Upload(@"D:\Videos\trip.mp4", "",
    //     (bytes, total, rate) => Console.WriteLine($"{bytes}/{total}  {rate:F0} B/s"));
}
```

`Connect()` 会打开 rclone 交互式登录窗口。选择 `drive`，完成 Apple 账户与双重认证。需要可交互的 Windows 桌面，不适合无人值守服务。每次会话使用独立的临时配置，不读取云港桌面版的登录信息。始终用 `using` 释放会话；进程异常退出可能留下 `%LOCALAPPDATA%\CloudPort\CoreSessions` 下的临时文件，请勿分享。

## 常用调用

云端路径相对根目录书写，用 `/` 分隔。根目录为 `""`。方法是同步的，请在同一会话中串行调用，在图形应用中避免阻塞界面线程。

| 调用 | 行为 |
| --- | --- |
| `drive.List("旅行")` | 返回当前目录的文件和文件夹快照 |
| `drive.CreateFolder("", "旅行")` | 在根目录新建文件夹 |
| `drive.Upload(localPath, "旅行")` | 单向复制文件或文件夹，保留本地原件，不合并同名文件夹 |
| `drive.Download("旅行/a.mp4", localFile)` | 下载一个文件，传入完整本地文件名和已存在的父目录 |
| `drive.Move("旅行", entry, "", "b.mp4")` | 将列表中的项目移动至根目录并改名，原地改名时两个目录相同 |
| `drive.Delete("旅行", new[] { entry }, confirm)` | 确认后删除，删除目录包含全部子项 |

上传、下载的 `progress` 回调在工作线程中报告已传字节、总字节和每秒字节数。总量未知时不要计算百分比。传输完成以方法正常返回为准，核对大小不等于内容校验。

覆盖和删除通过 `Func<string, bool>` 确认。请向用户显示提示并返回其选择。未传覆盖回调或明确拒绝会抛出 `OperationCanceledException`。移动和删除前请重新获取列表，避免使用过期快照。批量操作可能部分完成，重要文件请另留备份。

[项目主页](https://github.com/ericwang20060218-byte/CloudPort) · [反馈问题](https://github.com/ericwang20060218-byte/CloudPort/issues) · [MIT 许可证](https://github.com/ericwang20060218-byte/CloudPort/blob/main/LICENSE)
