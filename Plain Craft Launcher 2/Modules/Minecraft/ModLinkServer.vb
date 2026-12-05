'======================================================================
' Plain Craft Launcher (PCL) 联机开服增强版
' 联机与一键开服模块
'
' 基于 PCL 的 UI 与下载体系，参考 Axolotl Launcher 的功能设计：
' - 联机：Terracotta 房间（U/XXXX-XXXX-XXXX-XXXX）与 Minecraft 局域网广播
' - 一键开服：原版 / Fabric / Paper / Forge / NeoForge 服务端
'
' 注意：本文件是第三方二次创作代码，不属于 PCL 官方实现。
'======================================================================

Imports Newtonsoft.Json.Linq
Imports System.Net.Sockets

Public Module ModLinkServer

    Public Const BrandName As String = "Plain Craft Launcher Next"
    Public Const DefaultPublicNode As String = "wss://center.node.1tmc.top"

    Private ReadOnly HttpClientInstance As New HttpClient() With {.Timeout = TimeSpan.FromSeconds(60)}
    Private ServerListCache As List(Of ServerEntry) = Nothing
    Private ReadOnly RunningProcesses As New Dictionary(Of String, Process)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly ProcessLocks As New Object()

#Region "路径与工具"

    ''' <summary>工作区根目录（D:\Next Craft Launcher），从程序目录向上查找。</summary>
    Public Function WorkspaceRoot() As String
        Dim Dir = New DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory)
        For i = 1 To 8
            If Dir Is Nothing Then Exit For
            Dim Tools = Path.Combine(Dir.FullName, "tools")
            If Directory.Exists(Tools) Then Return Dir.FullName
            Dim Up = Dir.Parent
            If Up Is Nothing Then Exit For
            Dir = Up
        Next
        Return AppDomain.CurrentDomain.BaseDirectory
    End Function

    Public Function DataRoot() As String
        Return Path.Combine(WorkspaceRoot(), "PCL-LinkServer")
    End Function

    Public Function ServerRoot() As String
        Return Path.Combine(DataRoot(), "Servers")
    End Function

    Public Function ToolsRoot() As String
        Return Path.Combine(WorkspaceRoot(), "tools")
    End Function

    Public Function TerracottaRoot() As String
        Return Path.Combine(ToolsRoot(), "terracotta")
    End Function

    Public Function EnsureDirectory(PathValue As String) As String
        If Not Directory.Exists(PathValue) Then Directory.CreateDirectory(PathValue)
        Return PathValue
    End Function

    Public Function SafeFileName(Name As String) As String
        Dim Invalid = Path.GetInvalidFileNameChars()
        Dim Result As New StringBuilder()
        For Each C In Name.Trim
            If Invalid.Contains(C) OrElse C = " "c Then
                Result.Append("_")
            Else
                Result.Append(C)
            End If
        Next
        Dim R = Result.ToString()
        If String.IsNullOrWhiteSpace(R) Then R = "MC服务器"
        Return R
    End Function

    Public Function FetchString(Url As String, Optional TimeoutSeconds As Integer = 60) As String
        'PCL CE 风格多源回退：官方源不可用时自动尝试 BMCLAPI / MirrorZ / MCIM。
        Return ModCEFeatures.GlobalFetchString({Url}, TimeoutSeconds)
    End Function

    Public Sub DownloadFile(Url As String, LocalPath As String)
        EnsureDirectory(Path.GetDirectoryName(LocalPath))
        Dim Temp = LocalPath & ".download"
        If File.Exists(Temp) Then File.Delete(Temp)
        Dim LastError As Exception = Nothing
        For Each Candidate In ModCEFeatures.GlobalUrls(Url)
            Try
                Using Response = HttpClientInstance.GetAsync(Candidate, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult()
                    Response.EnsureSuccessStatusCode()
                    Using Stream = Response.Content.ReadAsStreamAsync().GetAwaiter().GetResult()
                        Using Output = New FileStream(Temp, FileMode.Create, FileAccess.Write, FileShare.None, 81920, True)
                            Stream.CopyToAsync(Output).GetAwaiter().GetResult()
                        End Using
                    End Using
                End Using
                If File.Exists(LocalPath) Then File.Delete(LocalPath)
                File.Move(Temp, LocalPath)
                Return
            Catch ex As Exception
                LastError = ex
                If File.Exists(Temp) Then
                    Try : File.Delete(Temp) : Catch : End Try
                End If
            End Try
        Next
        Throw New Exception("所有下载源均失败：" & If(LastError Is Nothing, "未知错误", LastError.Message))
    End Sub

    Public Function FreePort(Optional Preferred As Integer = 25565) As Integer
        If Preferred > 1024 AndAlso IsPortFree(Preferred) Then Return Preferred
        Dim Listener As New TcpListener(IPAddress.Loopback, 0)
        Listener.Start()
        Dim Port = CType(Listener.LocalEndpoint, IPEndPoint).Port
        Listener.Stop()
        Return Port
    End Function

    Private Function IsPortFree(Port As Integer) As Boolean
        Try
            Dim Listener As New TcpListener(IPAddress.Any, Port)
            Listener.Start()
            Listener.Stop()
            Return True
        Catch
            Return False
        End Try
    End Function

    Public Function RequiredJavaMajor(GameVersion As String) As Integer
        If String.IsNullOrEmpty(GameVersion) Then Return 17
        Dim Snap = System.Text.RegularExpressions.Regex.Match(GameVersion, "^(\d{2})w")
        If Snap.Success Then Return If(CInt(Snap.Groups(1).Value) >= 26, 25, 21)
        Dim M = System.Text.RegularExpressions.Regex.Match(GameVersion, "^(\d+)(?:\.(\d+))?(?:\.(\d+))?")
        If Not M.Success Then Return 25
        Dim Major = CInt(M.Groups(1).Value)
        Dim Minor = If(M.Groups(2).Success, CInt(M.Groups(2).Value), 0)
        Dim Patch = If(M.Groups(3).Success, CInt(M.Groups(3).Value), 0)
        If Major >= 21 Then Return 25
        If Major = 1 Then
            If Minor > 20 OrElse (Minor = 20 AndAlso Patch >= 5) Then Return 21
            If Minor >= 17 Then Return 17
            Return 8
        End If
        Return 25
    End Function

    ''' <summary>优先使用 D 盘自动安装的 Java，其次使用用户指定路径或 PATH。</summary>
    Public Function FindJava(Optional ExplicitPath As String = Nothing, Optional GameVersion As String = Nothing) As String
        If Not String.IsNullOrEmpty(ExplicitPath) AndAlso File.Exists(ExplicitPath) Then Return ExplicitPath
        Dim JavaDir = Path.Combine(ToolsRoot(), "java")
        If Directory.Exists(JavaDir) Then
            Dim Candidates = Directory.GetFiles(JavaDir, "java.exe", SearchOption.AllDirectories).OrderByDescending(Function(x) x).ToList()
            If Candidates.Any Then Return Candidates.First
        End If
        Return "java"
    End Function

#End Region

#Region "服务端数据"

    Public Class ServerEntry
        Public Property Id As String = ""
        Public Property Name As String = ""
        Public Property GameVersion As String = ""
        Public Property ServerType As String = "vanilla"
        Public Property LoaderVersion As String = ""
        Public Property JarFile As String = "server.jar"
        Public Property JavaPath As String = "java"
        Public Property MemoryMb As Integer = 2048
        Public Property Port As Integer = 25565
        Public Property OnlineMode As Boolean = True
        Public Property EulaAccepted As Boolean = False
        Public Property Directory As String = ""
        Public Property CreatedAt As String = ""
    End Class

    Private Function ConfigFile() As String
        Return Path.Combine(EnsureDirectory(DataRoot()), "servers.json")
    End Function

    Public Function LoadServers() As List(Of ServerEntry)
        If ServerListCache IsNot Nothing Then Return ServerListCache
        Dim Result As New List(Of ServerEntry)()
        Try
            If File.Exists(ConfigFile()) Then
                Dim Json = JArray.Parse(File.ReadAllText(ConfigFile()))
                For Each Token In Json
                    Result.Add(Token.ToObject(Of ServerEntry)())
                Next
            End If
        Catch ex As Exception
            Logger.Warn(ex, "读取服务器列表失败，将使用空列表")
        End Try
        ServerListCache = Result
        Return Result
    End Function

    Public Sub SaveServers(List As List(Of ServerEntry))
        ServerListCache = List
        File.WriteAllText(ConfigFile(), JArray.FromObject(List).ToString(Newtonsoft.Json.Formatting.Indented))
    End Sub

    Public Function IsServerRunning(Id As String) As Boolean
        SyncLock ProcessLocks
            If Not RunningProcesses.ContainsKey(Id) Then Return False
            Dim P = RunningProcesses(Id)
            Return Not P.HasExited
        End SyncLock
    End Function

#End Region

#Region "服务端下载源解析"

    Public Function GameVersionList(Optional Limit As Integer = 40) As List(Of String)
        Dim Manifest = JObject.Parse(FetchString("https://piston-meta.mojang.com/mc/game/version_manifest_v2.json"))
        Return Manifest("versions").Children().Where(Function(v) v("type").ToString() = "release") _
            .Select(Function(v) v("id").ToString()).Take(Limit).ToList()
    End Function

    Private Function VanillaServerUrl(Version As String) As String
        Dim Manifest = JObject.Parse(FetchString("https://piston-meta.mojang.com/mc/game/version_manifest_v2.json"))
        Dim Entry = Manifest("versions").Children().FirstOrDefault(Function(v) v("id").ToString() = Version)
        If Entry Is Nothing Then Throw New Exception($"找不到 Minecraft 版本 {Version}")
        Dim Info = JObject.Parse(FetchString(Entry("url").ToString()))
        Dim Download = Info("downloads")("server")
        If Download Is Nothing Then Throw New Exception($"版本 {Version} 没有提供服务端文件")
        Return Download("url").ToString()
    End Function

    Private Function FabricServerUrl(Version As String, Optional Loader As String = Nothing) As String
        Dim Loaders = JArray.Parse(FetchString($"https://meta.fabricmc.net/v2/versions/loader/{Version}"))
        If Loaders.Count = 0 Then Throw New Exception($"{Version} 暂无 Fabric 服务端")
        Dim LoaderId = If(String.IsNullOrEmpty(Loader), Loaders(0)("loader")("version").ToString(), Loader)
        Dim Installers = JArray.Parse(FetchString("https://meta.fabricmc.net/v2/versions/installer"))
        Dim Installer = Installers(0)("version").ToString()
        Return $"https://meta.fabricmc.net/v2/versions/loader/{Version}/{LoaderId}/{Installer}/server/jar"
    End Function

    Private Function PaperServerUrl(Version As String) As String
        Dim Builds = JArray.Parse(FetchString($"https://fill.papermc.io/v3/projects/paper/versions/{Version}/builds"))
        Dim Stable = Builds.FirstOrDefault(Function(b) b("channel").ToString() = "STABLE")
        If Stable Is Nothing Then Throw New Exception($"{Version} 暂无稳定的 Paper 构建")
        Return Stable("downloads")("server:default")("url").ToString()
    End Function

    Private Function ForgeInstallerUrl(Version As String) As String
        Dim Promotions = JObject.Parse(FetchString("https://files.minecraftforge.net/net/minecraftforge/forge/promotions_slim.json"))
        Dim Promo = Promotions("promos")(Version & "-recommended")
        If Promo Is Nothing Then Promo = Promotions("promos")(Version & "-latest")
        If Promo Is Nothing Then Throw New Exception($"{Version} 暂无 Forge 推荐版本")
        Dim Full = $"{Version}-{Promo}"
        Return $"https://maven.minecraftforge.net/net/minecraftforge/forge/{Full}/forge-{Full}-installer.jar"
    End Function

    Private Function NeoForgeInstallerUrl(Version As String) As String
        Dim Artifact = If(Version = "1.20.1", "forge", "neoforge")
        Dim Xml = FetchString($"https://maven.neoforged.net/releases/net/neoforged/{Artifact}/maven-metadata.xml")
        Dim Doc = XDocument.Parse(Xml)
        Dim Versions = Doc.Descendants("version").Select(Function(x) x.Value).Where(Function(v) v.StartsWith(Version)).ToList()
        If Versions.Count = 0 Then Throw New Exception($"{Version} 暂无 NeoForge 版本")
        Dim Latest = Versions.Last()
        ' NeoForge 1.20.1 仍使用 forge artifact，元数据里已经是完整的 1.20.1-xx.x.x 版本号。
        Dim Full As String
        If Version = "1.20.1" AndAlso Not Latest.StartsWith(Version & "-") Then
            Full = Version & "-" & Latest
        Else
            Full = Latest
        End If
        Return $"https://maven.neoforged.net/releases/net/neoforged/{Artifact}/{Full}/{Artifact}-{Full}-installer.jar"
    End Function

    Public Enum ServerKind
        Vanilla
        Fabric
        Paper
        Forge
        NeoForge
    End Enum

    Public Function ParseServerKind(Text As String) As ServerKind
        Select Case Text.ToLowerInvariant()
            Case "fabric" : Return ServerKind.Fabric
            Case "paper" : Return ServerKind.Paper
            Case "forge" : Return ServerKind.Forge
            Case "neoforge" : Return ServerKind.NeoForge
            Case Else : Return ServerKind.Vanilla
        End Select
    End Function

    Public Function ServerKindText(Kind As ServerKind) As String
        Select Case Kind
            Case ServerKind.Fabric : Return "fabric"
            Case ServerKind.Paper : Return "paper"
            Case ServerKind.Forge : Return "forge"
            Case ServerKind.NeoForge : Return "neoforge"
            Case Else : Return "vanilla"
        End Select
    End Function

#End Region

#Region "服务端创建与运行"

    ''' <summary>创建服务端；返回创建结果。下载使用 PCL 的下载任务体系。</summary>
    Public Function CreateServer(DisplayName As String, Version As String, Kind As ServerKind,
                                 MemoryMb As Integer, Port As Integer, OnlineMode As Boolean,
                                 Optional JavaPath As String = Nothing, Optional Loader As String = Nothing) As ServerEntry
        Dim Name = SafeFileName(DisplayName)
        Dim Dir = Path.Combine(EnsureDirectory(ServerRoot()), Name)
        If Directory.Exists(Dir) AndAlso Directory.GetFileSystemEntries(Dir).Any Then
            Throw New Exception($"服务器目录已存在且不为空：{Dir}")
        End If
        EnsureDirectory(Dir)

        Dim Java = FindJava(JavaPath, Version)
        Dim JarName As String = "server.jar"
        Dim DownloadUrl As String = Nothing
        Dim InstallerUrl As String = Nothing

        Select Case Kind
            Case ServerKind.Vanilla
                DownloadUrl = VanillaServerUrl(Version)
            Case ServerKind.Fabric
                DownloadUrl = FabricServerUrl(Version, Loader)
                JarName = "fabric-server.jar"
            Case ServerKind.Paper
                DownloadUrl = PaperServerUrl(Version)
            Case ServerKind.Forge
                InstallerUrl = ForgeInstallerUrl(Version)
            Case ServerKind.NeoForge
                InstallerUrl = NeoForgeInstallerUrl(Version)
        End Select

        If DownloadUrl IsNot Nothing Then
            NetDownloadByLoader({DownloadUrl}, Path.Combine(Dir, JarName))
        Else
            Dim InstallerPath = Path.Combine(Dir, "installer.jar")
            NetDownloadByLoader({InstallerUrl}, InstallerPath)
            RunJavaJar(Java, InstallerPath, Dir, "--installServer """ & Dir & """")
            Dim Candidates = Directory.GetFiles(Dir, "*.jar").Where(Function(f) Not Path.GetFileName(f).StartsWith("installer")).ToList()
            If Candidates.Count = 0 Then Throw New Exception("安装器未生成服务端 jar，请查看控制台输出")
            JarName = Path.GetFileName(Candidates.OrderByDescending(Function(f) New FileInfo(f).Length).First)
        End If

        File.WriteAllText(Path.Combine(Dir, "eula.txt"), "# 请在启动前阅读并同意 Minecraft EULA" & vbCrLf &
                          "# https://aka.ms/MinecraftEULA" & vbCrLf & "eula=false" & vbCrLf, Encoding.UTF8)

        Dim Props As New StringBuilder()
        Props.AppendLine("# Minecraft 服务端配置 - 由 PCL 联机开服增强版生成")
        Props.AppendLine("server-port=" & Port)
        Props.AppendLine("online-mode=" & If(OnlineMode, "true", "false"))
        Props.AppendLine("motd=" & Name & " - PCL LinkServer")
        Props.AppendLine("level-type=normal")
        Props.AppendLine("difficulty=easy")
        Props.AppendLine("max-players=20")
        Props.AppendLine("view-distance=10")
        Props.AppendLine("enable-query=true")
        File.WriteAllText(Path.Combine(Dir, "server.properties"), Props.ToString(), Encoding.UTF8)

        Dim Entry As New ServerEntry With {
            .Id = GetUuid(), .Name = DisplayName, .GameVersion = Version,
            .ServerType = ServerKindText(Kind), .LoaderVersion = If(Loader, ""),
            .JarFile = JarName, .JavaPath = Java, .MemoryMb = MemoryMb,
            .Port = Port, .OnlineMode = OnlineMode, .EulaAccepted = False,
            .Directory = Dir, .CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        }
        Dim List = LoadServers()
        List.Add(Entry)
        SaveServers(List)
        Return Entry
    End Function

    Private Sub RunJavaJar(Java As String, Jar As String, WorkingDir As String, Arguments As String)
        Dim StartInfo As New ProcessStartInfo(Java) With {
            .WorkingDirectory = WorkingDir,
            .UseShellExecute = False,
            .RedirectStandardOutput = True,
            .RedirectStandardError = True,
            .CreateNoWindow = True
        }
        StartInfo.Arguments = "-jar """ & Jar & """"
        If Not String.IsNullOrEmpty(Arguments) Then StartInfo.Arguments &= " " & Arguments
        Using P = Process.Start(StartInfo)
            AddHandler P.OutputDataReceived,
                Sub(sender As Object, args As DataReceivedEventArgs)
                    If Not String.IsNullOrEmpty(args.Data) Then Logger.Info("[ServerInstaller] " & args.Data)
                End Sub
            AddHandler P.ErrorDataReceived,
                Sub(sender As Object, args As DataReceivedEventArgs)
                    If Not String.IsNullOrEmpty(args.Data) Then Logger.Warn("[ServerInstaller] " & args.Data)
                End Sub
            P.BeginOutputReadLine()
            P.BeginErrorReadLine()
            If Not P.WaitForExit(10 * 60 * 1000) Then Throw New Exception("服务端安装器超时")
        End Using
    End Sub

    Public Sub AcceptEula(Entry As ServerEntry)
        If Entry Is Nothing Then Return
        File.WriteAllText(Path.Combine(Entry.Directory, "eula.txt"), "# 已通过启动器同意 Minecraft EULA" & vbCrLf &
                          "# https://aka.ms/MinecraftEULA" & vbCrLf & "eula=true" & vbCrLf, Encoding.UTF8)
        Entry.EulaAccepted = True
        SaveServers(LoadServers())
    End Sub

    Public Sub StartServer(Entry As ServerEntry, Optional LogCallback As Action(Of String) = Nothing)
        If Entry Is Nothing Then Return
        If IsServerRunning(Entry.Id) Then Throw New Exception("该服务器已在运行")
        Dim Eula = Path.Combine(Entry.Directory, "eula.txt")
        If Not File.Exists(Eula) OrElse Not File.ReadAllText(Eula).Contains("eula=true") Then
            Throw New Exception("请先在设置中同意 Minecraft EULA 后再启动服务器")
        End If
        Dim Java = FindJava(Entry.JavaPath, Entry.GameVersion)
        Dim StartInfo As New ProcessStartInfo(Java) With {
            .WorkingDirectory = Entry.Directory,
            .UseShellExecute = False,
            .RedirectStandardInput = True,
            .RedirectStandardOutput = True,
            .RedirectStandardError = True,
            .CreateNoWindow = True,
            .StandardOutputEncoding = Encoding.UTF8,
            .StandardErrorEncoding = Encoding.UTF8
        }
        StartInfo.Arguments = $"-Xmx{Entry.MemoryMb}M -jar ""{Entry.JarFile}"" nogui"
        Dim P = Process.Start(StartInfo)
        AddHandler P.OutputDataReceived,
            Sub(sender As Object, args As DataReceivedEventArgs)
                If String.IsNullOrEmpty(args.Data) Then Return
                Logger.Info("[Server] " & args.Data)
                If LogCallback IsNot Nothing Then LogCallback(args.Data)
            End Sub
        AddHandler P.ErrorDataReceived,
            Sub(sender As Object, args As DataReceivedEventArgs)
                If String.IsNullOrEmpty(args.Data) Then Return
                Logger.Warn("[Server] " & args.Data)
                If LogCallback IsNot Nothing Then LogCallback("[错误] " & args.Data)
            End Sub
        P.BeginOutputReadLine()
        P.BeginErrorReadLine()
        SyncLock ProcessLocks
            RunningProcesses(Entry.Id) = P
        End SyncLock
    End Sub

    Public Sub StopServer(Id As String)
        SyncLock ProcessLocks
            If Not RunningProcesses.ContainsKey(Id) Then Return
            Dim P = RunningProcesses(Id)
            Try
                If Not P.HasExited Then
                    P.StandardInput.WriteLine("stop")
                    P.StandardInput.Flush()
                    If Not P.WaitForExit(8000) Then P.Kill()
                End If
            Catch
                Try : P.Kill() : Catch : End Try
            Finally
                RunningProcesses.Remove(Id)
            End Try
        End SyncLock
    End Sub

    Public Function ServerAddress(Entry As ServerEntry) As String
        If Entry Is Nothing Then Return ""
        Return "127.0.0.1:" & Entry.Port
    End Function

#End Region

#Region "Terracotta 联机"

    Public Class TerracottaStatus
        Public Property HttpPort As Integer = 0
        Public Property RoomCode As String = ""
        Public Property ServerPort As Integer = 0
        Public Property State As String = ""
        Public Property PlayerCount As Integer = 0
    End Class

    Private TerracottaProcess As Process = Nothing
    Private TerracottaPort As Integer = 0
    Private TerracottaStatusCache As New TerracottaStatus()
    Private LanAnnouncer As Thread = Nothing
    Private LanAnnouncerStop As Boolean = False

    Public Function TerracottaExe() As String
        Return Path.Combine(EnsureDirectory(TerracottaRoot()), "terracotta.exe")
    End Function

    Public Sub EnsureTerracotta(Optional Progress As Action(Of String) = Nothing)
        If File.Exists(TerracottaExe()) Then Return
        If Progress IsNot Nothing Then Progress("正在获取 Terracotta 版本信息……")
        Dim Release = JObject.Parse(FetchString("https://api.github.com/repos/burningtnt/Terracotta/releases/latest"))
        Dim Version = Release("tag_name").ToString().TrimStart("v"c)
        Dim Asset = Release("assets").Children().FirstOrDefault(Function(a) a("name").ToString().Contains("windows-x86_64-pkg.tar.gz"))
        If Asset Is Nothing Then Throw New Exception("Terracotta 最新版本没有 Windows x64 安装包")
        Dim Url = Asset("browser_download_url").ToString()
        If Progress IsNot Nothing Then Progress("正在下载 Terracotta " & Version & "……")
        Dim Archive = Path.Combine(TerracottaRoot(), "terracotta.tar.gz")
        DownloadFile(Url, Archive)
        If Progress IsNot Nothing Then Progress("正在解压 Terracotta……")
        ExtractTarGz(Archive, TerracottaRoot())
        If Not File.Exists(TerracottaExe()) Then
            Dim Found = Directory.GetFiles(TerracottaRoot(), "terracotta*.exe", SearchOption.AllDirectories).FirstOrDefault()
            If Found IsNot Nothing Then File.Copy(Found, TerracottaExe(), True)
        End If
        If Not File.Exists(TerracottaExe()) Then Throw New Exception("Terracotta 解压后未找到 terracotta.exe")
        Try : File.Delete(Archive) : Catch : End Try
    End Sub

    Private Sub ExtractTarGz(Archive As String, Destination As String)
        Using FileStream = New FileStream(Archive, FileMode.Open, FileAccess.Read)
            Using Gzip = New GZipStream(FileStream, CompressionMode.Decompress)
                Using Reader = New BinaryReader(Gzip)
                    Do While True
                        Dim Header = Reader.ReadBytes(512)
                        If Header.Length < 512 Then Exit Do
                        If Header.All(Function(b) b = 0) Then Exit Do
                        Dim Name = Encoding.UTF8.GetString(Header, 0, 100).TrimEnd(ChrW(0)).Replace("\"c, "/").TrimStart("/"c)
                        If String.IsNullOrEmpty(Name) OrElse Name.Contains("..") Then Continue Do
                        Dim SizeField = Encoding.ASCII.GetString(Header, 124, 12).TrimEnd(ChrW(0), " "c)
                        Dim Size As Long = 0
                        Try
                            If Not String.IsNullOrEmpty(SizeField) Then Size = Convert.ToInt64(SizeField, 8)
                        Catch
                            Size = 0
                        End Try
                        Dim TypeFlag = Header(156)
                        Dim Target = Path.GetFullPath(Path.Combine(Destination, Name))
                        If Not Target.StartsWith(Path.GetFullPath(Destination), StringComparison.OrdinalIgnoreCase) Then Continue Do
                        If TypeFlag = 53 Then ' USTAR 长文件名前缀
                            Dim Prefix = Encoding.UTF8.GetString(Header, 345, 155).TrimEnd(ChrW(0))
                            Target = Path.GetFullPath(Path.Combine(Destination, Prefix & "/" & Name))
                        End If
                        If TypeFlag = 48 OrElse TypeFlag = 0 Then
                            EnsureDirectory(Path.GetDirectoryName(Target))
                            Using Output = New FileStream(Target, FileMode.Create, FileAccess.Write)
                                Dim Remaining = Size
                                While Remaining > 0
                                    Dim Buffer = Reader.ReadBytes(CInt(Math.Min(81920, Remaining)))
                                    If Buffer.Length = 0 Then Exit While
                                    Output.Write(Buffer, 0, Buffer.Length)
                                    Remaining -= Buffer.Length
                                End While
                            End Using
                        Else
                            Dim Skip = Size
                            While Skip > 0
                                Dim Buffer = Reader.ReadBytes(CInt(Math.Min(81920, Skip)))
                                If Buffer.Length = 0 Then Exit While
                                Skip -= Buffer.Length
                            End While
                        End If
                        Dim Padding = (512 - (Size Mod 512)) Mod 512
                        If Padding > 0 Then Reader.ReadBytes(CInt(Padding))
                    Loop
                End Using
            End Using
        End Using
    End Sub

    Public Function StartTerracotta(Optional Progress As Action(Of String) = Nothing) As Integer
        If TerracottaPort > 0 AndAlso TerracottaProcess IsNot Nothing AndAlso Not TerracottaProcess.HasExited Then Return TerracottaPort
        EnsureTerracotta(Progress)
        If Progress IsNot Nothing Then Progress("正在启动 Terracotta 联机模块……")
        Dim StartInfo As New ProcessStartInfo(TerracottaExe()) With {
            .WorkingDirectory = TerracottaRoot(),
            .UseShellExecute = False,
            .RedirectStandardOutput = True,
            .RedirectStandardError = True,
            .CreateNoWindow = True,
            .StandardOutputEncoding = Encoding.UTF8,
            .StandardErrorEncoding = Encoding.UTF8
        }
        Dim FoundPort As Integer = 0
        Dim PortLock As New Object()
        Dim P = Process.Start(StartInfo)
        Dim Handler As DataReceivedEventHandler =
            Sub(sender As Object, e As DataReceivedEventArgs)
                If e.Data Is Nothing Then Return
                Logger.Info("[Terracotta] " & e.Data)
                If e.Data.Contains("port = ") Then
                    Dim Value = e.Data.Substring(e.Data.LastIndexOf("port = ") + 7).Trim()
                    Dim Parsed As Integer = 0
                    If Integer.TryParse(Value, Parsed) AndAlso Parsed > 0 Then
                        SyncLock PortLock
                            FoundPort = Parsed
                        End SyncLock
                    End If
                End If
            End Sub
        AddHandler P.OutputDataReceived, Handler
        AddHandler P.ErrorDataReceived, Handler
        P.BeginOutputReadLine()
        P.BeginErrorReadLine()
        TerracottaProcess = P
        For i = 1 To 120
            SyncLock PortLock
                If FoundPort > 0 Then Exit For
            End SyncLock
            If P.HasExited Then Throw New Exception("Terracotta 启动失败，进程已退出")
            Thread.Sleep(250)
        Next
        SyncLock PortLock
            TerracottaPort = FoundPort
        End SyncLock
        If TerracottaPort = 0 Then
            StopTerracotta()
            Throw New Exception("无法获取 Terracotta HTTP 端口，请检查防火墙或代理设置")
        End If
        TerracottaStatusCache.HttpPort = TerracottaPort
        Return TerracottaPort
    End Function

    Public Sub StopTerracotta()
        StopLanAnnouncer()
        If TerracottaProcess IsNot Nothing AndAlso Not TerracottaProcess.HasExited Then
            Try
                TerracottaProcess.Kill()
                TerracottaProcess.WaitForExit(3000)
            Catch
            End Try
        End If
        TerracottaProcess = Nothing
        TerracottaPort = 0
        TerracottaStatusCache = New TerracottaStatus()
    End Sub

    Private Function TerracottaGet(PathValue As String) As JObject
        If TerracottaPort = 0 Then Throw New Exception("Terracotta 尚未启动")
        Dim Url = $"http://127.0.0.1:{TerracottaPort}{PathValue}"
        Dim Body = FetchString(Url, 10)
        Return JObject.Parse(Body)
    End Function

    Private Function BuildRoomUrl(PathValue As String, Room As String, PlayerName As String, PublicNodes As String) As String
        Dim Url = $"http://127.0.0.1:{TerracottaPort}{PathValue}?room={Uri.EscapeDataString(Room)}&player={Uri.EscapeDataString(PlayerName)}"
        For Each Node In PublicNodes.Split({","c, ";"c, vbLf}, StringSplitOptions.RemoveEmptyEntries)
            Url &= "&public_nodes=" & Uri.EscapeDataString(Node.Trim)
        Next
        Return Url
    End Function

    ''' <summary>安全读取联机设置；设置服务尚未初始化时返回默认值。</summary>
    Public Function LinkSetting(Key As String, Fallback As String) As String
        Try
            Dim Value = Settings.Get(Key)
            If Value Is Nothing Then Return Fallback
            Dim Text = Value.ToString()
            Return If(String.IsNullOrWhiteSpace(Text), Fallback, Text)
        Catch ex As Exception
            Return Fallback
        End Try
    End Function

    ''' <summary>默认玩家名。</summary>
    Public Function LinkPlayerName() As String
        Return LinkSetting("LinkPlayerName", "Steve")
    End Function

    ''' <summary>默认公共节点（自定义节点优先）。</summary>
    Public Function LinkDefaultNodes() As String
        Dim Custom = LinkSetting("LinkCustomPeer", "")
        If Not String.IsNullOrWhiteSpace(Custom) Then Return Custom
        Dim Extra = LinkSetting("LinkPublicNodes", "")
        If Not String.IsNullOrWhiteSpace(Extra) Then Return DefaultPublicNode & "," & Extra
        Return DefaultPublicNode
    End Function

    ''' <summary>默认 Minecraft 局域网端口。</summary>
    Public Function LinkDefaultPort() As String
        Return LinkSetting("LinkMinecraftPort", "25565")
    End Function

    Private Function NormalizeNodeList(Nodes As String) As String
        If Not String.IsNullOrWhiteSpace(Nodes) Then Return Nodes
        Return LinkDefaultNodes()
    End Function

    Public Function ValidateTerracottaRoom(Code As String) As String
        If String.IsNullOrWhiteSpace(Code) Then Return "房间码不能为空"
        If Not System.Text.RegularExpressions.Regex.IsMatch(Code.Trim(), "^U/[A-Z0-9]{4}(-[A-Z0-9]{4}){3}$",
                                                             System.Text.RegularExpressions.RegexOptions.IgnoreCase) Then
            Return "Terracotta 房间码格式应为 U/XXXX-XXXX-XXXX-XXXX"
        End If
        Return Nothing
    End Function

    ''' <summary>创建 Terracotta 房间，返回邀请码。</summary>
    Public Function TerracottaHost(PlayerName As String, Optional PublicNodes As String = Nothing,
                                   Optional Progress As Action(Of String) = Nothing) As String
        StartTerracotta(Progress)
        Dim Url = BuildRoomUrl("/state/scanning", "", PlayerName, NormalizeNodeList(PublicNodes))
        FetchString(Url, 20)
        Return WaitForRoom(Progress)
    End Function

    ''' <summary>加入 Terracotta 房间，成功后启动局域网广播。</summary>
    Public Function TerracottaJoin(Code As String, PlayerName As String, Optional PublicNodes As String = Nothing,
                                   Optional Progress As Action(Of String) = Nothing) As Integer
        Dim ErrorText = ValidateTerracottaRoom(Code)
        If ErrorText IsNot Nothing Then Throw New Exception(ErrorText)
        StartTerracotta(Progress)
        Dim Url = BuildRoomUrl("/state/guesting", Code.Trim().ToUpperInvariant(), PlayerName, NormalizeNodeList(PublicNodes))
        FetchString(Url, 20)
        For i = 1 To 240
            Dim State = TerracottaGet("/state")
            TerracottaStatusCache.State = If(State("state"), "").ToString()
            If TerracottaStatusCache.State = "guest-ok" Then
                Dim Address = If(State("url"), "").ToString()
                Dim Port = If(Address = "127.0.0.1", 25565, 0)
                If Port = 0 AndAlso Address.Contains(":") Then Integer.TryParse(Address.Split(":"c).Last(), Port)
                If Port > 0 Then
                    TerracottaStatusCache.ServerPort = Port
                    StartLanAnnouncer(Port)
                    Return Port
                End If
            End If
            If TerracottaStatusCache.State = "fatal" Then
                Throw New Exception("Terracotta 加入失败：" & If(State("url"), "未知错误").ToString())
            End If
            If Progress IsNot Nothing Then Progress("正在连接房间…… " & i & " / 240")
            Thread.Sleep(500)
        Next
        Throw New Exception("连接房间超时，请确认房主已开启局域网游戏")
    End Function

    Private Function WaitForRoom(Optional Progress As Action(Of String) = Nothing) As String
        For i = 1 To 240
            Dim State = TerracottaGet("/state")
            TerracottaStatusCache.State = If(State("state"), "").ToString()
            Dim Room = If(State("room"), "").ToString()
            If Not String.IsNullOrEmpty(Room) Then
                TerracottaStatusCache.RoomCode = Room
                Return Room
            End If
            If TerracottaStatusCache.State = "fatal" Then Throw New Exception("Terracotta 开房失败：" & If(State("url"), "未知错误").ToString())
            If Progress IsNot Nothing Then Progress("正在等待联机节点分配房间…… " & i & " / 240")
            Thread.Sleep(500)
        Next
        Throw New Exception("创建房间超时，请检查网络连接或稍后重试")
    End Function

    Private Sub StartLanAnnouncer(Port As Integer)
        StopLanAnnouncer()
        LanAnnouncerStop = False
        LanAnnouncer = New Thread(Sub() AnnounceLan(Port)) With {.IsBackground = True}
        LanAnnouncer.Start()
    End Sub

    Private Sub StopLanAnnouncer()
        LanAnnouncerStop = True
        LanAnnouncer = Nothing
    End Sub

    Private Sub AnnounceLan(Port As Integer)
        Try
            Using Client As New UdpClient() With {.MulticastLoopback = True, .Ttl = 4}
                Dim Target As New IPEndPoint(IPAddress.Parse("224.0.2.60"), 4445)
                Dim Message = Encoding.UTF8.GetBytes($"[MOTD]Terracotta | PCL LinkServer[/MOTD][AD]{Port}[/AD]")
                While Not LanAnnouncerStop
                    Client.Send(Message, Message.Length, Target)
                    Thread.Sleep(1500)
                End While
            End Using
        Catch ex As Exception
            Logger.Warn(ex, "局域网广播失败")
        End Try
    End Sub

#End Region

End Module
