'======================================================================
' Plain Craft Launcher Next - PCL CE 兼容增强模块
'
' 参考 PCL-Community/PCL-CE (dev) 的实现：
' - 下载：官方源 + BMCLAPI + MirrorZ + MCIM + 8mi 多源回退
' - 联机：Scaffolding 房间码 + EasyTier P2P/中继 + Minecraft LAN 广播
'
' 本文件为第三方二次创作代码，不属于 PCL 官方实现。
'======================================================================

Imports System.IO.Compression
Imports System.Net.Sockets
Imports System.Numerics
Imports System.Security.Cryptography
Imports Newtonsoft.Json.Linq

Public Module ModCEFeatures

    Public Const LauncherName As String = "Plain Craft Launcher Next"
    Public Const EasyTierVersion As String = "2.6.4"

    Private ReadOnly HttpClientInstance As New HttpClient() With {.Timeout = TimeSpan.FromSeconds(30)}
    Private ReadOnly RunningProcesses As New Dictionary(Of String, Process)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly ProcessGate As New Object()
    Private BroadcastThread As Thread = Nothing
    Private BroadcastStop As Boolean = False

#Region "全地区下载源"

    Private ReadOnly BmclHosts As String() = {"bmclapi2.bangbang93.com", "bmclapi.bangbang93.com"}

    Public Function IsBmclapi(Url As String) As Boolean
        If String.IsNullOrEmpty(Url) Then Return False
        Dim Uri As Uri = Nothing
        Return Uri.TryCreate(Url, UriKind.Absolute, Uri) AndAlso BmclHosts.Contains(Uri.Host, StringComparer.OrdinalIgnoreCase)
    End Function

    ''' <summary>按 PCL CE 的规则生成 CERNET MirrorZ 镜像地址。</summary>
    Public Function MirrorZUrlGet(Url As String, Optional Nth As Integer = 0) As String
        Dim Uri As Uri = Nothing
        If Nth < 0 OrElse Not Uri.TryCreate(Url, UriKind.Absolute, Uri) Then Return Nothing
        If Not BmclHosts.Contains(Uri.Host, StringComparer.OrdinalIgnoreCase) Then Return Nothing
        Dim PathValue = Uri.AbsolutePath
        For Each Prefix In {"/maven", "/libraries"}
            If PathValue.StartsWith(Prefix & "/", StringComparison.OrdinalIgnoreCase) Then
                PathValue = PathValue.Substring(Prefix.Length)
                Exit For
            End If
        Next
        Return $"https://mirrors.cernet.edu.cn/bmclapi{PathValue}?nth={Nth}"
    End Function

    ''' <summary>把一个地址扩展为多地区可用的候选地址列表。</summary>
    Public Function GlobalUrls(Url As String) As List(Of String)
        Dim Result As New List(Of String)()
        If String.IsNullOrWhiteSpace(Url) Then Return Result
        Result.Add(Url)

        '设置页「启用全地区多源下载」关闭时，仅使用原始地址
        Try
            Dim Flag = Settings.Get("LinkGlobalDownload")
            If Flag IsNot Nothing AndAlso Flag.ToString() = "False" Then Return Result
        Catch
        End Try

        If Url.Contains("zkitefly.github.io/unlisted-versions-of-minecraft") Then
            Result.Add(Url.Replace("https://zkitefly.github.io/unlisted-versions-of-minecraft",
                                   "https://alist.8mi.tech/d/mirror/unlisted-versions-of-minecraft/Auto"))
        End If

        If Url.Contains("piston-meta.mojang.com") OrElse Url.Contains("piston-data.mojang.com") OrElse
           Url.Contains("libraries.minecraft.net") OrElse Url.Contains("launchermeta.mojang.com") OrElse
           Url.Contains("launcher.mojang.com") OrElse Url.Contains("resources.download.minecraft.net") Then
            Dim Mirror = Url.
                Replace("http://resources.download.minecraft.net", "https://bmclapi2.bangbang93.com/assets").
                Replace("https://resources.download.minecraft.net", "https://bmclapi2.bangbang93.com/assets").
                Replace("https://piston-data.mojang.com", "https://bmclapi2.bangbang93.com/maven").
                Replace("https://piston-meta.mojang.com", "https://bmclapi2.bangbang93.com/maven").
                Replace("https://libraries.minecraft.net", "https://bmclapi2.bangbang93.com/maven")
            If Mirror <> Url Then Result.Add(Mirror)
        End If

        If Url.Contains("api.modrinth.com") OrElse Url.Contains("cdn.modrinth.com") OrElse
           Url.Contains("api.curseforge.com") OrElse Url.Contains("forgecdn.net") Then
            Result.Add(Url.
                Replace("api.modrinth.com", "mod.mcimirror.top/modrinth").
                Replace("staging-api.modrinth.com", "mod.mcimirror.top/modrinth").
                Replace("cdn.modrinth.com", "mod.mcimirror.top").
                Replace("api.curseforge.com", "mod.mcimirror.top/curseforge").
                Replace("edge.forgecdn.net", "mod.mcimirror.top").
                Replace("mediafilez.forgecdn.net", "mod.mcimirror.top").
                Replace("media.forgecdn.net", "mod.mcimirror.top"))
        End If

        For Each Candidate In Result.ToList()
            If IsBmclapi(Candidate) Then
                For i = 0 To 2
                    Dim MirrorZ = MirrorZUrlGet(Candidate, i)
                    If MirrorZ IsNot Nothing Then Result.Add(MirrorZ)
                Next
            End If
        Next

        Return Result.Distinct().ToList()
    End Function

    ''' <summary>按候选地址依次请求，返回第一个成功结果（全地区多源回退）。</summary>
    Public Function GlobalFetchString(Urls As IEnumerable(Of String), Optional TimeoutSeconds As Integer = 30) As String
        '把每个候选地址都展开为「官方 / BMCLAPI / MirrorZ / MCIM / 8mi」的多地区候选，再去重。
        Dim Candidates As New List(Of String)()
        For Each U In Urls
            If String.IsNullOrWhiteSpace(U) Then Continue For
            For Each G In GlobalUrls(U)
                If Not Candidates.Contains(G) Then Candidates.Add(G)
            Next
        Next
        Dim LastError As Exception = Nothing
        For Each Url In Candidates
            Try
                Using Cts As New CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds))
                    Dim Response = HttpClientInstance.GetAsync(Url, Cts.Token).GetAwaiter().GetResult()
                    Dim Body = Response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                    If Not Response.IsSuccessStatusCode Then Throw New Exception($"HTTP {CInt(Response.StatusCode)}")
                    Return Body
                End Using
            Catch ex As Exception
                LastError = ex
            End Try
        Next
        If LastError IsNot Nothing Then Throw New Exception("所有下载源均不可用：" & LastError.Message)
        Throw New Exception("没有可用的下载源")
    End Function

    ''' <summary>把一个下载地址列表整体展开为多地区候选（供 NetDownloadByLoader 使用）。</summary>
    Public Function GlobalUrlList(Urls As IEnumerable(Of String)) As List(Of String)
        Dim Result As New List(Of String)()
        For Each U In Urls
            If String.IsNullOrWhiteSpace(U) Then Continue For
            For Each G In GlobalUrls(U)
                If Not Result.Contains(G) Then Result.Add(G)
            Next
        Next
        Return Result
    End Function

#End Region

#Region "EasyTier 依赖"

    Public Function EasyTierRoot() As String
        Return Path.Combine(ModLinkServer.ToolsRoot(), "easytier", EasyTierVersion)
    End Function

    Public Function EasyTierCore() As String
        Return Path.Combine(EasyTierRoot(), "easytier-core.exe")
    End Function

    Public Function EasyTierCli() As String
        Return Path.Combine(EasyTierRoot(), "easytier-cli.exe")
    End Function

    Public Sub EnsureEasyTier(Optional Progress As Action(Of String) = Nothing)
        If File.Exists(EasyTierCore()) AndAlso File.Exists(EasyTierCli()) Then Return
        Dim ArchiveName = $"easytier-windows-x86_64-v{EasyTierVersion}.zip"
        Dim Urls = {
            $"https://staticassets.naids.com/resources/pclce/static/easytier/{ArchiveName}",
            $"https://s3.pysio.online/pcl2-ce/static/easytier/{ArchiveName}",
            $"https://github.com/EasyTier/EasyTier/releases/download/v{EasyTierVersion}/{ArchiveName}"
        }
        Dim WorkRoot = Path.Combine(ModLinkServer.ToolsRoot(), "easytier")
        Dim Root = EasyTierRoot()
        Directory.CreateDirectory(WorkRoot)
        Dim Archive = Path.Combine(WorkRoot, ArchiveName)
        Dim LastError As Exception = Nothing
        For Each Url In Urls
            Try
                If Progress IsNot Nothing Then Progress("正在下载 EasyTier：" & Url)
                ModLinkServer.DownloadFile(Url, Archive)
                Exit For
            Catch ex As Exception
                LastError = ex
            End Try
        Next
        If Not File.Exists(Archive) Then Throw New Exception("EasyTier 下载失败：" & If(LastError Is Nothing, "未知错误", LastError.Message))
        If Progress IsNot Nothing Then Progress("正在解压 EasyTier……")
        If Directory.Exists(Root) Then Directory.Delete(Root, True)
        Directory.CreateDirectory(Root)
        ZipFile.ExtractToDirectory(Archive, Root)

        If Not File.Exists(EasyTierCore()) OrElse Not File.Exists(EasyTierCli()) Then
            For Each Found In Directory.GetFiles(Root, "easytier-*.exe", SearchOption.AllDirectories)
                Dim Name = Path.GetFileName(Found)
                If Name = "easytier-core.exe" AndAlso Not File.Exists(EasyTierCore()) Then File.Copy(Found, EasyTierCore(), True)
                If Name = "easytier-cli.exe" AndAlso Not File.Exists(EasyTierCli()) Then File.Copy(Found, EasyTierCli(), True)
            Next
        End If
        If Not File.Exists(EasyTierCore()) OrElse Not File.Exists(EasyTierCli()) Then Throw New Exception("EasyTier 解压后缺少可执行文件")
        Dim PacketDll = Directory.GetFiles(Root, "Packet.dll", SearchOption.AllDirectories).FirstOrDefault()
        If PacketDll IsNot Nothing AndAlso Not File.Exists(Path.Combine(Root, "Packet.dll")) Then File.Copy(PacketDll, Path.Combine(Root, "Packet.dll"), True)
        Try : File.Delete(Archive) : Catch : End Try
    End Sub

#End Region

#Region "Scaffolding 房间码"

    Public Class CERoom
        Public Property Code As String = ""
        Public Property NetworkName As String = ""
        Public Property Secret As String = ""
        Public Property ScaffoldingPort As Integer = 0
        Public Property MinecraftPort As Integer = 0
        Public Property RpcPort As Integer = 0
        Public Property LocalPort As Integer = 0
    End Class

    Private Const CodeChars As String = "0123456789ABCDEFGHJKLMNPQRSTUVWXYZ"
    Private Const CodeBase As Integer = 34

    Public Function GenerateCERoom() As CERoom
        Dim Bytes(15) As Byte
        Using Rng = RandomNumberGenerator.Create()
            Rng.GetBytes(Bytes)
        End Using
        Dim Value = BigInteger.Abs(New BigInteger(Bytes)) Mod BigInteger.Pow(CodeBase, 16)
        Value -= Value Mod 7

        Dim Digits(15) As Char
        For i = 0 To 15
            Digits(i) = CodeChars(CInt(Value Mod CodeBase))
            Value = Value / CodeBase
        Next
        Dim Payload = New String(Digits, 0, 4) & "-" & New String(Digits, 4, 4) & "-" &
                      New String(Digits, 8, 4) & "-" & New String(Digits, 12, 4)
        Return New CERoom With {
            .Code = "U/" & Payload,
            .NetworkName = "scaffolding-mc-" & Payload.Substring(0, 9),
            .Secret = Payload.Substring(10)
        }
    End Function

    Public Function ParseCERoom(Code As String) As CERoom
        If String.IsNullOrWhiteSpace(Code) OrElse Not Code.StartsWith("U/", StringComparison.OrdinalIgnoreCase) OrElse Code.Length <> 21 Then
            Throw New Exception("PCL CE 房间码格式应为 U/XXXX-XXXX-XXXX-XXXX")
        End If
        Dim Payload = Code.Substring(2).ToUpperInvariant()
        If Payload(4) <> "-"c OrElse Payload(9) <> "-"c OrElse Payload(14) <> "-"c Then Throw New Exception("PCL CE 房间码格式不正确")
        Dim Value As BigInteger = 0
        Dim DigitCount = 0
        For Each Ch In Payload
            If Ch = "-"c Then Continue For
            Dim Index = CodeChars.IndexOf(Ch)
            If Index < 0 Then Throw New Exception("PCL CE 房间码包含无效字符")
            Value = Value * CodeBase + Index
            DigitCount += 1
        Next
        If DigitCount <> 16 OrElse Value Mod 7 <> 0 Then Throw New Exception("PCL CE 房间码校验失败")
        Return New CERoom With {
            .Code = "U/" & Payload,
            .NetworkName = "scaffolding-mc-" & Payload.Substring(0, 9),
            .Secret = Payload.Substring(10)
        }
    End Function

#End Region

#Region "EasyTier 进程与 CLI"

    Private Function FreePort(Optional Preferred As Integer = 0) As Integer
        If Preferred > 1024 Then
            Try
                Dim Test As New TcpListener(IPAddress.Loopback, Preferred)
                Test.Start()
                Test.Stop()
                Return Preferred
            Catch
            End Try
        End If
        Dim Listener As New TcpListener(IPAddress.Loopback, 0)
        Listener.Start()
        Dim Port = CType(Listener.LocalEndpoint, IPEndPoint).Port
        Listener.Stop()
        Return Port
    End Function

    Private ReadOnly RelayNodes As String() = {
        "tcp://public.easytier.top:11010",
        "tcp://public2.easytier.cn:54321",
        "https://etnode.zkitefly.eu.org/node1",
        "https://etnode.zkitefly.eu.org/node2"
    }

    ''' <summary>实际使用的 EasyTier 公共节点；若配置了自定义节点则完全覆盖默认列表。</summary>
    Private Function LinkNodes() As List(Of String)
        Dim Result As New List(Of String)()
        Try
            Dim Custom = Settings.Get("LinkCustomPeer")
            If Custom IsNot Nothing Then
                For Each Node In Custom.ToString().Split({","c, ";"c, vbLf, vbCr}, StringSplitOptions.RemoveEmptyEntries)
                    If Not String.IsNullOrWhiteSpace(Node) Then Result.Add(Node.Trim())
                Next
            End If
        Catch
        End Try
        If Result.Count > 0 Then Return Result
        Result.AddRange(RelayNodes)
        Try
            Dim Extra = Settings.Get("LinkPublicNodes")
            If Extra IsNot Nothing Then
                For Each Node In Extra.ToString().Split({","c, ";"c, vbLf, vbCr}, StringSplitOptions.RemoveEmptyEntries)
                    If Not String.IsNullOrWhiteSpace(Node) AndAlso Not Result.Contains(Node.Trim()) Then Result.Add(Node.Trim())
                Next
            End If
        Catch
        End Try
        Return Result
    End Function

    ''' <summary>是否优先 P2P 直连（对应设置中的「优先低延迟」）。</summary>
    Private Function LinkPreferDirect() As Boolean
        Try
            Dim Mode = Settings.Get("LinkLatencyMode")
            Return Mode Is Nothing OrElse Mode.ToString() <> "1"
        Catch ex As Exception
            Return True
        End Try
    End Function

    Private Function StartEasyTier(Room As CERoom, IsHost As Boolean, McPort As Integer,
                                   Optional Progress As Action(Of String) = Nothing) As Process
        EnsureEasyTier(Progress)
        Room.RpcPort = FreePort()
        Room.ScaffoldingPort = FreePort()
        Dim Sb As New StringBuilder()
        Sb.Append("--no-tun --multi-thread --enable-kcp-proxy --enable-quic-proxy ")
        Sb.Append("--encryption-algorithm=aes-gcm --compression=zstd --default-protocol=udp ")
        Sb.Append($"--network-name={Room.NetworkName} --network-secret={Room.Secret} ")
        Sb.Append($"--machine-id={Guid.NewGuid():N} --rpc-portal=127.0.0.1:{Room.RpcPort} ")
        Sb.Append("--private-mode=true ")
        If LinkPreferDirect() Then Sb.Append("--p2p-only ")
        If IsHost Then
            Sb.Append("-i 10.114.51.41 ")
            Sb.Append($"--hostname=scaffolding-mc-server-{Room.ScaffoldingPort} ")
            Sb.Append($"--tcp-whitelist={Room.ScaffoldingPort} --udp-whitelist={Room.ScaffoldingPort} ")
            Sb.Append($"--tcp-whitelist={McPort} --udp-whitelist={McPort} ")
        Else
            Sb.Append("-d ")
            Sb.Append($"--hostname=guest-{Guid.NewGuid():N} --tcp-whitelist=0 --udp-whitelist=0 ")
        End If
        Sb.Append("-l tcp://0.0.0.0:0 -l udp://0.0.0.0:0 ")
        For Each Node In LinkNodes()
            Sb.Append($"-p=""{Node}"" ")
        Next

        Dim StartInfo As New ProcessStartInfo(EasyTierCore()) With {
            .WorkingDirectory = EasyTierRoot(),
            .Arguments = Sb.ToString(),
            .UseShellExecute = False,
            .RedirectStandardOutput = True,
            .RedirectStandardError = True,
            .CreateNoWindow = True,
            .StandardOutputEncoding = Encoding.UTF8,
            .StandardErrorEncoding = Encoding.UTF8
        }
        Dim P = Process.Start(StartInfo)
        AddHandler P.OutputDataReceived,
            Sub(sender As Object, args As DataReceivedEventArgs)
                If Not String.IsNullOrEmpty(args.Data) Then Logger.Info("[EasyTier] " & args.Data)
            End Sub
        AddHandler P.ErrorDataReceived,
            Sub(sender As Object, args As DataReceivedEventArgs)
                If Not String.IsNullOrEmpty(args.Data) Then Logger.Warn("[EasyTier] " & args.Data)
            End Sub
        P.BeginOutputReadLine()
        P.BeginErrorReadLine()
        SyncLock ProcessGate
            RunningProcesses(Room.Code & If(IsHost, "|H", "|J")) = P
        End SyncLock
        Return P
    End Function

    Private Function Cli(Room As CERoom, Arguments As String, Optional TimeoutMs As Integer = 8000) As String
        Dim StartInfo As New ProcessStartInfo(EasyTierCli()) With {
            .WorkingDirectory = EasyTierRoot(),
            .Arguments = $"--rpc-portal 127.0.0.1:{Room.RpcPort} {Arguments}",
            .UseShellExecute = False,
            .RedirectStandardOutput = True,
            .RedirectStandardError = True,
            .CreateNoWindow = True,
            .StandardOutputEncoding = Encoding.UTF8,
            .StandardErrorEncoding = Encoding.UTF8
        }
        Using P = Process.Start(StartInfo)
            Dim Output = P.StandardOutput.ReadToEnd()
            Dim [Error] = P.StandardError.ReadToEnd()
            If Not P.WaitForExit(TimeoutMs) Then
                Try : P.Kill() : Catch : End Try
                Throw New Exception("EasyTier CLI 超时")
            End If
            If String.IsNullOrWhiteSpace(Output) AndAlso Not String.IsNullOrWhiteSpace([Error]) Then Throw New Exception([Error])
            Return Output
        End Using
    End Function

    Private Function WaitHostPort(Room As CERoom, Optional Progress As Action(Of String) = Nothing) As Integer
        For i = 1 To 120
            Try
                Dim Output = Cli(Room, "-o json peer")
                Dim Start = Output.IndexOf("["c)
                Dim Finish = Output.LastIndexOf("]"c)
                If Start >= 0 AndAlso Finish > Start Then
                    Dim Json = Output.Substring(Start, Finish - Start + 1)
                    Dim Peers = JArray.Parse(Json)
                    For Each Peer In Peers
                        Dim HostName = If(Peer("hostname"), "").ToString()
                        If HostName.StartsWith("scaffolding-mc-server-", StringComparison.OrdinalIgnoreCase) Then
                            Dim Port As Integer = 0
                            If Integer.TryParse(HostName.Substring("scaffolding-mc-server-".Length), Port) AndAlso Port > 0 Then Return Port
                        End If
                    Next
                End If
            Catch
            End Try
            If Progress IsNot Nothing Then Progress($"正在等待房主接入…… {i} / 120")
            Thread.Sleep(1000)
        Next
        Throw New Exception("未能找到房主的 EasyTier 节点，请稍后重试")
    End Function

    Private Sub AddPortForward(Room As CERoom, LocalPort As Integer, TargetPort As Integer)
        Cli(Room, $"port-forward add tcp 127.0.0.1:{LocalPort} 10.114.51.41:{TargetPort}")
        Cli(Room, $"port-forward add udp 127.0.0.1:{LocalPort} 10.114.51.41:{TargetPort}")
    End Sub

#End Region

#Region "联机入口"

    Private QueryListener As TcpListener = Nothing
    Private QueryStop As Boolean = False

    Private Sub StartPortQuery(Port As Integer, McPort As Integer)
        StopPortQuery()
        QueryStop = False
        QueryListener = New TcpListener(IPAddress.Any, Port)
        QueryListener.Start()
        Dim Worker As New Thread(Sub()
                                     Try
                                         While Not QueryStop
                                             Dim Client = QueryListener.AcceptTcpClient()
                                             Using Client
                                                 Dim Stream = Client.GetStream()
                                                 Dim Data = Encoding.UTF8.GetBytes(McPort.ToString())
                                                 Stream.Write(Data, 0, Data.Length)
                                                 Stream.Flush()
                                             End Using
                                         End While
                                     Catch
                                     End Try
                                 End Sub) With {.IsBackground = True}
        Worker.Start()
    End Sub

    Private Sub StopPortQuery()
        QueryStop = True
        If QueryListener IsNot Nothing Then
            Try : QueryListener.Stop() : Catch : End Try
            QueryListener = Nothing
        End If
    End Sub

    ''' <summary>创建 PCL CE 房间，返回可分享的房间码。</summary>
    Public Function CreateRoom(PlayerName As String, McPort As Integer,
                               Optional Progress As Action(Of String) = Nothing) As String
        If McPort <= 1024 OrElse McPort > 65535 Then Throw New Exception("请先在游戏中选择「对局域网开放」，并输入正确的端口")
        Dim Room = GenerateCERoom()
        If Progress IsNot Nothing Then Progress("正在启动 PCL CE 联机模块……")
        StartEasyTier(Room, True, McPort, Progress)
        StartPortQuery(Room.ScaffoldingPort, McPort)
        Return Room.Code
    End Function

    ''' <summary>加入 PCL CE 房间，返回用于局域网广播的本地端口。</summary>
    Public Function JoinRoom(Code As String, PlayerName As String,
                             Optional Progress As Action(Of String) = Nothing) As Integer
        Dim Room = ParseCERoom(Code)
        If Progress IsNot Nothing Then Progress("正在启动 PCL CE 联机模块……")
        StartEasyTier(Room, False, 0, Progress)
        Room.ScaffoldingPort = WaitHostPort(Room, Progress)

        Room.LocalPort = FreePort()
        AddPortForward(Room, Room.LocalPort, Room.ScaffoldingPort)

        Using Client As New TcpClient()
            Client.Connect("127.0.0.1", Room.LocalPort)
            Using Reader As New StreamReader(Client.GetStream(), Encoding.UTF8)
                Dim Text = Reader.ReadLine()
                If Not Integer.TryParse(Text, Room.MinecraftPort) Then
                    '对端可能不发送换行，读取全部可用数据
                    Room.MinecraftPort = 0
                End If
            End Using
        End Using
        If Room.MinecraftPort <= 0 Then Throw New Exception("未能获取房主的 Minecraft 端口")

        Room.LocalPort = FreePort()
        AddPortForward(Room, Room.LocalPort, Room.MinecraftPort)
        StartBroadcast(Room.LocalPort)
        Return Room.LocalPort
    End Function

    Private Sub StartBroadcast(Port As Integer)
        StopBroadcast()
        BroadcastStop = False
        BroadcastThread = New Thread(Sub()
                                         Try
                                             Using Client As New UdpClient() With {.MulticastLoopback = True, .Ttl = 4}
                                                 Dim Target As New IPEndPoint(IPAddress.Parse("224.0.2.60"), 4445)
                                                 Dim Message = Encoding.UTF8.GetBytes($"[MOTD]PCL CE Link | {LauncherName}[/MOTD][AD]{Port}[/AD]")
                                                 While Not BroadcastStop
                                                     Client.Send(Message, Message.Length, Target)
                                                     Thread.Sleep(1500)
                                                 End While
                                             End Using
                                         Catch ex As Exception
                                             Logger.Warn(ex, "PCL CE 联机广播失败")
                                         End Try
                                     End Sub) With {.IsBackground = True}
        BroadcastThread.Start()
    End Sub

    Private Sub StopBroadcast()
        BroadcastStop = True
        BroadcastThread = Nothing
    End Sub

    Public Sub StopRoom()
        StopBroadcast()
        StopPortQuery()
        SyncLock ProcessGate
            For Each P In RunningProcesses.Values
                Try
                    If Not P.HasExited Then
                        P.Kill()
                        P.WaitForExit(3000)
                    End If
                Catch
                End Try
            Next
            RunningProcesses.Clear()
        End SyncLock
    End Sub

#End Region

End Module
