param([switch]$FetchEngine, [switch]$Test, [switch]$ProjectData)
$buildOptions=@()
if($ProjectData){$buildOptions+='/define:CLOUDPORT_PROJECT_DATA'}
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$fw="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$dest='build\CloudPort-Dark'
New-Item -ItemType Directory -Force $dest | Out-Null
$hash='5097229E540A7E6BF26FCDFC0AB1A124F9076575583927C94A226793B7CE8BB2'
if($FetchEngine -and !(Test-Path 'tools\rclone-cn.exe')){
  $package='rclone-v1.77.0-beta.10970.babfeb468-windows-amd64'
  $url="https://beta.rclone.org/v1.77.0-beta.10970.babfeb468/$package.zip"
  New-Item -ItemType Directory -Force tools | Out-Null
  Add-Type -AssemblyName System.IO.Compression.FileSystem
  $archive=Join-Path $dest "$package.zip"
  & "$env:SystemRoot\System32\curl.exe" --fail --location --proto '=https' --retry 2 --silent --show-error --output $archive $url
  if($LASTEXITCODE){throw 'Could not download the pinned rclone build'}
  $zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path $archive).Path)
  try {
    $entry=$zip.GetEntry("$package/rclone.exe")
    if(!$entry){throw 'Missing rclone.exe in archive'}
    $candidate=Join-Path $dest 'rclone.download'
    [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,(Join-Path $PSScriptRoot $candidate),$true)
    if((Get-FileHash $candidate).Hash -ne $hash){throw 'Downloaded engine mismatch'}
    Move-Item -LiteralPath $candidate -Destination 'tools\rclone-cn.exe'
  } finally { $zip.Dispose() }
}
if(!(Test-Path 'tools\rclone-cn.exe')){throw 'Run .\build.ps1 -FetchEngine or provide tools\rclone-cn.exe'}
if((Get-FileHash 'tools\rclone-cn.exe').Hash -ne $hash){throw 'engine mismatch'}
Copy-Item LICENSE,rclone-LICENSE.txt -Destination $dest -Force
if(!(Test-Path "$dest\rclone-cn.exe") -or (Get-FileHash "$dest\rclone-cn.exe").Hash -ne (Get-FileHash 'tools\rclone-cn.exe').Hash){Copy-Item tools\rclone-cn.exe $dest -Force}
& "$fw\csc.exe" @buildOptions /nologo /target:winexe /win32icon:src\CloudPort\app.ico /optimize+ /platform:x64 "/out:$dest\CloudPort.exe" /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.Xaml.dll /r:System.Windows.Forms.dll "/r:$fw\WPF\WindowsBase.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\PresentationFramework.dll" /resource:src\CloudPort\Main.xaml,Main.xaml src\CloudPort\Engine.cs src\CloudPort\App.cs src\CloudPort\Operations.cs src\CloudPort\Management.cs src\CloudPort\Night.cs
if($LASTEXITCODE){throw 'Compile failed'}
$p=Start-Process -FilePath "$dest\CloudPort.exe" -ArgumentList '--ui-check' -WindowStyle Hidden -PassThru
if(!$p.WaitForExit(35000)){throw 'UI timeout'}
if($p.ExitCode){Get-ChildItem $dest\preview-*.err | Sort-Object LastWriteTime | Select-Object -Last 1 | Get-Content;throw 'UI failed'}
Get-ChildItem -Directory "$dest\preview-*" | Sort-Object LastWriteTime | Select-Object -Last 1 -ExpandProperty FullName
if($Test){
  foreach($suite in 'Tests','OperationsTests'){
    & "$fw\csc.exe" @buildOptions /nologo /target:exe /platform:x64 "/out:$dest\$suite.exe" /r:System.Web.Extensions.dll /r:System.Security.dll src\CloudPort\Engine.cs src\CloudPort\Operations.cs "src\CloudPort\$suite.cs"
    if($LASTEXITCODE){throw "$suite compile failed"}
    & "$dest\$suite.exe"
    if($LASTEXITCODE){throw "$suite failed"}
  }
}
