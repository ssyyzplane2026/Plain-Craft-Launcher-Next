param(
    [switch]$SkipJava,
    [switch]$SkipTerracotta,
    [switch]$Build
)

# Plain Craft Launcher Next - 环境自动安装（基于 PCL 的二次创作）
# 所有运行时与工具均安装到本工作区的 tools 目录（默认 D:\Next Craft Launcher\tools）。

$ErrorActionPreference = "Stop"
try { Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force | Out-Null } catch { }

$Root = Split-Path -Parent $PSScriptRoot
$Tools = Join-Path $Root "tools"
$JavaRoot = Join-Path $Tools "java"
$TerracottaRoot = Join-Path $Tools "terracotta"
$NuGetRoot = Join-Path $Tools "nuget"
$DotNetExe = Join-Path $Tools "dotnet\dotnet.exe"
$RefAsm = Join-Path $NuGetRoot "microsoft.netframework.referenceassemblies.net48\1.0.3\build\.NETFramework\v4.8"

function Ensure-Dir([string]$Path) {
    if (-not (Test-Path $Path)) { New-Item -ItemType Directory -Path $Path -Force | Out-Null }
    return $Path
}

function Get-WebFile([string]$Url, [string]$Destination) {
    Ensure-Dir (Split-Path -Parent $Destination) | Out-Null
    $Temp = "$Destination.download"
    if (Test-Path $Temp) { Remove-Item $Temp -Force }
    $OldProtocol = [Net.ServicePointManager]::SecurityProtocol
    try {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Write-Host "  下载：$Url"
        Invoke-WebRequest -Uri $Url -OutFile $Temp -UseBasicParsing -TimeoutSec 900
        Move-Item $Temp $Destination -Force
    }
    finally {
        [Net.ServicePointManager]::SecurityProtocol = $OldProtocol
    }
}

Write-Host "工作区：$Root"
Ensure-Dir $Tools | Out-Null

# 1. .NET SDK（用于构建本启动器）
if (-not (Test-Path $DotNetExe)) {
    Write-Host "[1/4] 安装 .NET 8 SDK 到 D 盘……"
    $Installer = Join-Path $Tools "dotnet-install.ps1"
    Get-WebFile "https://dot.net/v1/dotnet-install.ps1" $Installer
    & $Installer -Channel 8.0 -InstallDir (Join-Path $Tools "dotnet") -NoPath
}
else {
    Write-Host "[1/4] .NET SDK 已存在：$DotNetExe"
}

# 2. .NET Framework 4.8 引用程序集（编译旧式 VB/WPF 项目必需）
if (-not (Test-Path $RefAsm)) {
    Write-Host "[2/4] 安装 .NET Framework 4.8 Reference Assemblies……"
    $Pkg = Join-Path $Tools "microsoft.netframework.referenceassemblies.net48.1.0.3.nupkg"
    Get-WebFile "https://api.nuget.org/v3-flatcontainer/microsoft.netframework.referenceassemblies.net48/1.0.3/microsoft.netframework.referenceassemblies.net48.1.0.3.nupkg" $Pkg
    $Zip = Join-Path $Tools "net48-ref.zip"
    Copy-Item $Pkg $Zip -Force
    $Target = Join-Path $NuGetRoot "microsoft.netframework.referenceassemblies.net48\1.0.3"
    Ensure-Dir $Target | Out-Null
    Expand-Archive -Path $Zip -DestinationPath $Target -Force
    Remove-Item $Zip -Force
}
else {
    Write-Host "[2/4] .NET Framework 4.8 引用程序集已存在"
}

# 3. Java 运行时（服务端与启动器共用，优先 D 盘）
if (-not $SkipJava) {
    $LocalJava = $null
    if (Test-Path $JavaRoot) {
        $LocalJava = Get-ChildItem $JavaRoot -Filter java.exe -Recurse -ErrorAction SilentlyContinue |
            Select-Object -First 1 -ExpandProperty FullName
    }
    if ($LocalJava) {
        Write-Host "[3/4] Java 已存在于 D 盘：$LocalJava"
    }
    else {
        Write-Host "[3/4] 安装 Temurin JRE 21 到 D 盘……"
        $Zip = Join-Path $JavaRoot "jre21.zip"
        Get-WebFile "https://api.adoptium.net/v3/binary/latest/21/ga/windows/x64/jre/hotspot/normal/eclipse" $Zip
        $Dest = Join-Path $JavaRoot "jre-21"
        Ensure-Dir $Dest | Out-Null
        Expand-Archive -Path $Zip -DestinationPath $Dest -Force
        Remove-Item $Zip -Force
        Write-Host "  Java 安装完成：$Dest"
    }
}
else {
    Write-Host "[3/4] 已跳过 Java 安装"
}

# 4. Terracotta 联机模块（首次开房时启动器也会自动下载）
if (-not $SkipTerracotta) {
    $Exe = Join-Path $TerracottaRoot "terracotta.exe"
    if (Test-Path $Exe) {
        Write-Host "[4/4] Terracotta 已存在：$Exe"
    }
    else {
        Write-Host "[4/4] 安装 Terracotta 联机模块到 D 盘……"
        $Release = Invoke-RestMethod -Uri "https://api.github.com/repos/burningtnt/Terracotta/releases/latest" -UseBasicParsing -TimeoutSec 120
        $Asset = $Release.assets | Where-Object { $_.name -like "*windows-x86_64-pkg.tar.gz" } | Select-Object -First 1
        if (-not $Asset) { throw "Terracotta 最新版本没有 Windows x64 安装包" }
        $Archive = Join-Path $TerracottaRoot "terracotta.tar.gz"
        Get-WebFile $Asset.browser_download_url $Archive
        Ensure-Dir $TerracottaRoot | Out-Null
        Push-Location $TerracottaRoot
        try { tar -xzf $Archive } finally { Pop-Location }
        if (-not (Test-Path $Exe)) {
            $Found = Get-ChildItem $TerracottaRoot -Filter "terracotta*.exe" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($Found) { Copy-Item $Found.FullName $Exe -Force }
        }
        if (-not (Test-Path $Exe)) { throw "Terracotta 解压后未找到 terracotta.exe" }
        Remove-Item $Archive -Force
        Write-Host "  Terracotta 安装完成：$Exe"
    }
}
else {
    Write-Host "[4/4] 已跳过 Terracotta 安装"
}

# 5. EasyTier（PCL CE 风格全地区联机模块）
$EasyTierRoot = Join-Path $Tools "easytier\2.6.4"
$EasyTierCore = Join-Path $EasyTierRoot "easytier-core.exe"
$EasyTierCli = Join-Path $EasyTierRoot "easytier-cli.exe"
if ((Test-Path $EasyTierCore) -and (Test-Path $EasyTierCli)) {
    Write-Host "[5/5] EasyTier 已存在：$EasyTierCore"
}
else {
    Write-Host "[5/5] 安装 EasyTier 2.6.4 到 D 盘……"
    $ArchiveName = "easytier-windows-x86_64-v2.6.4.zip"
    $WorkRoot = Join-Path $Tools "easytier"
    Ensure-Dir $WorkRoot | Out-Null
    $Archive = Join-Path $WorkRoot $ArchiveName
    $Urls = @(
        "https://staticassets.naids.com/resources/pclce/static/easytier/$ArchiveName",
        "https://s3.pysio.online/pcl2-ce/static/easytier/$ArchiveName",
        "https://github.com/EasyTier/EasyTier/releases/download/v2.6.4/$ArchiveName"
    )
    $Ok = $false
    foreach ($Url in $Urls) {
        try {
            Get-WebFile $Url $Archive
            $Ok = $true
            break
        }
        catch {
            Write-Host "  下载失败，尝试下一个源：$Url"
        }
    }
    if (-not $Ok) { throw "EasyTier 所有下载源均不可用" }
    if (Test-Path $EasyTierRoot) { Remove-Item $EasyTierRoot -Recurse -Force }
    Expand-Archive -Path $Archive -DestinationPath $EasyTierRoot -Force
    if (-not (Test-Path $EasyTierCore)) {
        $Found = Get-ChildItem $EasyTierRoot -Filter "easytier-core.exe" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($Found) { Copy-Item $Found.FullName $EasyTierCore -Force }
    }
    if (-not (Test-Path $EasyTierCli)) {
        $Found = Get-ChildItem $EasyTierRoot -Filter "easytier-cli.exe" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($Found) { Copy-Item $Found.FullName $EasyTierCli -Force }
    }
    if (-not ((Test-Path $EasyTierCore) -and (Test-Path $EasyTierCli))) { throw "EasyTier 解压后缺少可执行文件" }
    $Packet = Get-ChildItem $EasyTierRoot -Filter "Packet.dll" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($Packet -and -not (Test-Path (Join-Path $EasyTierRoot "Packet.dll"))) { Copy-Item $Packet.FullName (Join-Path $EasyTierRoot "Packet.dll") -Force }
    Remove-Item $Archive -Force
    Write-Host "  EasyTier 安装完成：$EasyTierCore"
}

if ($Build) {
    Write-Host "正在构建启动器……"
    $Project = Join-Path $PSScriptRoot "Plain Craft Launcher 2\Plain Craft Launcher 2 SDK.vbproj"
    & $DotNetExe build $Project -c Release -v minimal "-p:FrameworkPathOverride=$RefAsm"
    if ($LASTEXITCODE -ne 0) { throw "启动器构建失败" }
    Write-Host "构建完成：$PSScriptRoot\Plain Craft Launcher 2\bin\Release\Plain Craft Launcher Next.exe"
}

Write-Host "环境准备完成。所有运行时与工具均位于：$Tools"
