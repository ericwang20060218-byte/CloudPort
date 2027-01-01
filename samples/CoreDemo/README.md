# CloudPort.Core 离线示例

此示例引用已发布的 NuGet 包。它在本机创建临时目录，模拟上传、列目录、移动、下载、拒绝覆盖和确认删除，不会登录 iCloud。

在 Windows 11 x64 上安装 .NET SDK 与 .NET Framework 4.8 开发包，克隆仓库后，在**仓库根目录**运行下列 PowerShell 命令。脚本会把开发包下载到本地源。请先从 [Windows ZIP](https://github.com/ericwang20060218-byte/CloudPort/releases/download/v0.3.2/CloudPort-Windows-x64.zip) 解压出 `rclone-cn.exe` 放到仓库的 `tools` 目录中。

```powershell
New-Item -ItemType Directory -Force build/feed | Out-Null
$url = 'https://github.com/ericwang20060218-byte/CloudPort/releases/download/v0.3.2/CloudPort.Core.0.3.2.nupkg'
$pkg = 'build/feed/CloudPort.Core.0.3.2.nupkg'
Invoke-WebRequest -Uri $url -OutFile $pkg
if ((Get-FileHash $pkg).Hash -ne '2E2CA2AE8378B1083E24F379D5B951CE916C412A1CA32A6204C121AA0B64D663') { throw 'Unexpected package' }
dotnet restore samples/CoreDemo/CoreDemo.csproj --source "$PWD/build/feed"
dotnet run --project samples/CoreDemo/CoreDemo.csproj -c Release --no-restore
```

成功后最后一行显示 `PASS disposed session`。真实云盘接入请查看 [CloudPort.Core 文档](../../src/CloudPort.Core/README.md)。请勿将示例中仅供临时沙盒使用的自动删除确认逻辑用于真实数据。
