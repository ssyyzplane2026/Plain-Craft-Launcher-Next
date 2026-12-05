Imports System.Text

Public Class PageSetupLink

    Private Sub PageSetupLink_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        '重复加载部分
        PanBack.ScrollToHome()

        '非重复加载部分
        Static IsLoaded As Boolean = False
        If IsLoaded Then Return
        IsLoaded = True

        AniControlEnabled += 1
        Reload()
        AniControlEnabled -= 1
    End Sub

    Public Sub Reload()
        SettingService.RefreshSettings(Me)
        RefreshEnvStatus()
        RefreshOfficialStatus()
    End Sub

    '初始化
    Public Sub Reset()
        Try
            SettingService.ResetSettings(Me)
            Logger.Info("已初始化联机页设置")
            Hint("已初始化联机页设置！", HintType.Green, False)
        Catch ex As Exception
            Logger.Error(ex, "初始化联机页设置失败", LogBehavior.Alert)
        End Try
        Reload()
    End Sub

#Region "联机运行环境"

    Private Sub UiHint(Text As String, Optional Type As HintType = HintType.Blue)
        RunInUi(Sub() Hint(Text, Type))
    End Sub

    ''' <summary>生成联机组件的安装状态报告。</summary>
    Private Function EnvReport() As String
        Dim Sb As New StringBuilder()
        Dim EtRoot = ModCEFeatures.EasyTierRoot()
        Dim EtOk = File.Exists(ModCEFeatures.EasyTierCore()) AndAlso File.Exists(ModCEFeatures.EasyTierCli())
        Dim PacketOk = File.Exists(Path.Combine(EtRoot, "Packet.dll"))
        Sb.AppendLine("EasyTier " & ModCEFeatures.EasyTierVersion & "：" & If(EtOk, "已安装", "未安装") &
                      "　　Packet.dll：" & If(PacketOk, "已就绪", "缺失"))
        Sb.AppendLine("　目录：" & EtRoot)

        Dim TcOk = File.Exists(ModLinkServer.TerracottaExe())
        Sb.AppendLine("Terracotta：" & If(TcOk, "已安装", "未安装"))
        Sb.AppendLine("　目录：" & ModLinkServer.TerracottaRoot())

        Try
            Dim Java = ModLinkServer.FindJava(ModLinkServer.LinkSetting("LinkServerJava", ""))
            Sb.AppendLine("Java：" & If(String.IsNullOrWhiteSpace(Java), "未找到", "已找到") & "　" & Java)
        Catch ex As Exception
            Sb.AppendLine("Java：检测失败（" & ex.Message & "）")
        End Try

        Try
            Sb.AppendLine("联机节点：" & ModLinkServer.LinkDefaultNodes())
        Catch
        End Try

        Dim GlobalOn = ModLinkServer.LinkSetting("LinkGlobalDownload", "True") <> "False"
        Sb.Append("全地区下载：" & If(GlobalOn, "已启用（官方 / BMCLAPI / MirrorZ / MCIM / 8mi 回退）", "已关闭（仅官方源）"))
        Return Sb.ToString()
    End Function

    Private Sub RefreshEnvStatus()
        Try
            TextEnvStatus.Text = EnvReport()
        Catch ex As Exception
            TextEnvStatus.Text = "环境检测失败：" & ex.Message
        End Try
    End Sub

    Private Sub BtnCheckEnv_Click(sender As Object, e As MouseButtonEventArgs)
        RefreshEnvStatus()
        Hint("环境检测完成", HintType.Green)
    End Sub

    ''' <summary>后台安装 EasyTier 与 Terracotta，全部落到 D 盘。</summary>
    Private Sub BtnInstallEnv_Click(sender As Object, e As MouseButtonEventArgs)
        UiHint("正在检查并安装联机组件……")
        RunInThread(Sub()
                        Try
                            ModCEFeatures.EnsureEasyTier(Sub(T) UiHint(T))
                            ModLinkServer.EnsureTerracotta(Sub(T) UiHint(T))
                            RunInUi(Sub()
                                        RefreshEnvStatus()
                                        Hint("联机组件安装完成", HintType.Green)
                                    End Sub)
                        Catch ex As Exception
                            UiHint("安装失败：" & ex.Message, HintType.Red)
                            RunInUi(Sub() RefreshEnvStatus())
                        End Try
                    End Sub)
    End Sub

    ''' <summary>实测多源回退是否可用。</summary>
    Private Sub BtnTestSource_Click(sender As Object, e As MouseButtonEventArgs)
        UiHint("正在测试下载源……")
        RunInThread(Sub()
                        Try
                            Dim Json = ModCEFeatures.GlobalFetchString(New String() {
                                "https://bmclapi2.bangbang93.com/mc/game/version_manifest.json",
                                "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json"
                            }, 15)
                            UiHint("下载源可用，返回 " & Json.Length & " 字节", HintType.Green)
                        Catch ex As Exception
                            UiHint("下载源测试失败：" & ex.Message, HintType.Red)
                        End Try
                    End Sub)
    End Sub

    Private Sub BtnOpenTools_Click(sender As Object, e As MouseButtonEventArgs)
        Try
            Dim Root = ModLinkServer.ToolsRoot()
            If Not Directory.Exists(Root) Then Directory.CreateDirectory(Root)
            System.Diagnostics.Process.Start(Root)
        Catch ex As Exception
            Hint("无法打开目录：" & ex.Message, HintType.Red)
        End Try
    End Sub

#End Region

#Region "快速联机"

    Private Sub BtnGoLink_Click(sender As Object, e As MouseButtonEventArgs)
        Try
            FrmMain.PageChange(FormMain.PageType.Link)
        Catch ex As Exception
            Hint("无法切换页面：" & ex.Message, HintType.Red)
        End Try
    End Sub

    ''' <summary>按设置中的默认方案直接开房。</summary>
    Private Sub BtnQuickHost_Click(sender As Object, e As MouseButtonEventArgs)
        Dim Mode = ModLinkServer.LinkSetting("LinkDefaultMode", "0")
        If Mode = "2" Then
            Try
                FrmMain.PageChange(FormMain.PageType.Server)
                Hint("已切换到一键开服", HintType.Blue)
            Catch ex As Exception
                Hint("无法切换页面：" & ex.Message, HintType.Red)
            End Try
            Return
        End If
        Dim Player = ModLinkServer.LinkPlayerName()
        Dim Port As Integer = 25565
        If Not Integer.TryParse(ModLinkServer.LinkDefaultPort(), Port) Then Port = 25565
        Dim Nodes = ModLinkServer.LinkDefaultNodes()
        UiHint("正在准备联机，请稍候……")
        RunInThread(Sub()
                        Try
                            Dim Code As String
                            If Mode = "1" Then
                                Code = ModLinkServer.TerracottaHost(Player, Nodes, Sub(T) UiHint(T))
                            Else
                                Code = ModCEFeatures.CreateRoom(Player, Port, Sub(T) UiHint(T))
                            End If
                            RunInUi(Sub()
                                        ClipboardSet(Code)
                                        MyMsgBox("房间已创建！邀请码已复制到剪贴板：" & vbCrLf & vbCrLf & Code & vbCrLf & vbCrLf &
                                                 "请在 Minecraft 单人游戏中选择「对局域网开放」，朋友即可加入。", "开房成功")
                                    End Sub)
                        Catch ex As Exception
                            UiHint("开房失败：" & ex.Message, HintType.Red)
                        End Try
                    End Sub)
    End Sub

#End Region

#Region "账户与验证"

    ''' <summary>刷新正版验证、第三方验证与 CurseForge 的状态文本。</summary>
    Private Sub RefreshOfficialStatus()
        Try
            TextMsStatus.Text =
                "微软正版验证：" & If(UseOfficialMsAuth,
                    "已内置官方公开 Client ID（00000000402b5328），使用授权码流，无需申请或填写任何 API。",
                    "当前使用自建 Azure 应用 Client ID（设备码流）。") & vbCrLf &
                "当前登录方式：" & Settings.Get(Of McLoginType)("LoginType").ToString()
            Dim AuthOn As Boolean = Settings.Get(Of Boolean)("LinkAuthEnabled")
            TextAuthStatus.Text = If(AuthOn,
                $"当前：已启用第三方验证（{Settings.Get(Of String)("LinkAuthName")}）。" & vbCrLf &
                "认证服务器：" & Settings.Get(Of String)("LinkAuthServer"),
                "当前：未启用第三方验证，使用正版 / 离线登录。")
            TextCfStatus.Text = If(String.IsNullOrWhiteSpace(CurseForgeAPIKey),
                "CurseForge：MCIM 免 Key 镜像（mod.mcimirror.top/curseforge），模组、整合包、资源包与文件下载均可直接使用，无需申请 API Key。" & vbCrLf &
                "下载源偏好：优先镜像（ToolDownloadMod = " & Settings.Get(Of Integer)("ToolDownloadMod") & "）。",
                "CurseForge：使用用户提供的官方 API Key 直连 api.curseforge.com。")
        Catch ex As Exception
            Logger.Warn(ex, "刷新账户与验证状态失败")
        End Try
    End Sub

    ''' <summary>读取第三方验证输入框内容（不依赖控件的自动保存时机）。</summary>
    Private Function ReadAuthInput() As (Server As String, Name As String, Register As String)
        Dim Server As String = If(TextAuthServer.Text, "").Trim().TrimEnd("/"c)
        Dim ServerName As String = If(TextAuthName.Text, "").Trim()
        If String.IsNullOrWhiteSpace(ServerName) Then ServerName = "第三方验证"
        Dim Register As String = If(TextAuthRegister.Text, "").Trim()
        If String.IsNullOrWhiteSpace(Register) Then Register = Server.Replace("api/yggdrasil", "auth/register")
        Return (Server, ServerName, Register)
    End Function

    Private Sub BtnEnableAuth_Click(sender As Object, e As EventArgs)
        Dim Input = ReadAuthInput()
        If Not Input.Server.StartsWith("http://", StringComparison.OrdinalIgnoreCase) AndAlso
           Not Input.Server.StartsWith("https://", StringComparison.OrdinalIgnoreCase) Then
            Hint("认证服务器地址必须以 http:// 或 https:// 开头！", HintType.Red)
            Return
        End If
        If Not String.IsNullOrEmpty(New ValidateHttp().Validate(Input.Server)) Then
            Hint("认证服务器地址不符合网址格式！", HintType.Red)
            Return
        End If
        Try
            Settings.Set("LinkAuthServer", Input.Server)
            Settings.Set("LinkAuthName", Input.Name)
            Settings.Set("LinkAuthRegister", Input.Register)
            Settings.Set("LinkAuthEnabled", True)
            Settings.Set("CacheAuthServerServer", Input.Server)
            Settings.Set("CacheAuthServerName", Input.Name)
            Settings.Set("CacheAuthServerRegister", Input.Register)
            Settings.Set("CacheAuthAccess", "")
            Settings.Set("LoginPageType", 4)
            If McInstanceSelected IsNot Nothing Then
                Settings.Set("VersionServerLogin", 4, Instance:=McInstanceSelected)
                Settings.Set("VersionServerAuthServer", Input.Server, Instance:=McInstanceSelected)
                Settings.Set("VersionServerAuthName", Input.Name, Instance:=McInstanceSelected)
                Settings.Set("VersionServerAuthRegister", Input.Register, Instance:=McInstanceSelected)
            End If
            If FrmLaunchLeft IsNot Nothing Then FrmLaunchLeft.RefreshPage(False, True)
            RefreshOfficialStatus()
            Hint($"已启用第三方验证：{Input.Name}。请在启动页输入账号密码登录。", HintType.Green)
        Catch ex As Exception
            Logger.Warn(ex, "启用第三方验证失败")
            Hint("启用失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

    Private Sub BtnDisableAuth_Click(sender As Object, e As EventArgs)
        Try
            Settings.Set("LinkAuthEnabled", False)
            Settings.Set("LoginPageType", 0)
            Settings.Set("CacheAuthAccess", "")
            If McInstanceSelected IsNot Nothing Then Settings.Set("VersionServerLogin", 0, Instance:=McInstanceSelected)
            If FrmLaunchLeft IsNot Nothing Then
                FrmLaunchLeft.RadioLoginType5.Checked = True
                FrmLaunchLeft.RefreshPage(False, True)
            End If
            RefreshOfficialStatus()
            Hint("已恢复正版 / 离线登录。", HintType.Green)
        Catch ex As Exception
            Logger.Warn(ex, "恢复正版登录失败")
            Hint("切换失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

    Private Sub BtnLittleSkin_Click(sender As Object, e As EventArgs)
        TextAuthServer.Text = "https://littleskin.cn/api/yggdrasil"
        TextAuthName.Text = "LittleSkin"
        TextAuthRegister.Text = "https://littleskin.cn/auth/register"
        Settings.Set("LinkAuthServer", TextAuthServer.Text)
        Settings.Set("LinkAuthName", TextAuthName.Text)
        Settings.Set("LinkAuthRegister", TextAuthRegister.Text)
        Hint("已填入 LittleSkin 预设，点击「启用并切换」生效。", HintType.Blue)
    End Sub

    Private Sub BtnTestAuth_Click(sender As Object, e As EventArgs)
        Dim Input = ReadAuthInput()
        If String.IsNullOrWhiteSpace(Input.Server) Then
            Hint("请先填写认证服务器地址！", HintType.Red)
            Return
        End If
        UiHint("正在测试认证服务器……")
        RunInThread(
            Sub()
                Try
                    Dim Raw As String = NetRequestByClient(Input.Server, HttpMethod.Get, Timeout:=15000)
                    Dim Json As JObject = Raw.DeserializeJson()
                    Dim IsYggdrasil As Boolean = Json("meta") IsNot Nothing OrElse Json("signaturePublickey") IsNot Nothing
                    UiHint(If(IsYggdrasil,
                              "认证服务器可用（Yggdrasil 元数据已识别）：" & Input.Server,
                              "服务器返回了内容，但未识别为标准 Yggdrasil 元数据，请检查地址是否以 /api/yggdrasil 结尾。"),
                           If(IsYggdrasil, HintType.Green, HintType.Blue))
                Catch ex As Exception
                    UiHint("无法连接认证服务器：" & ex.Message, HintType.Red)
                End Try
            End Sub)
    End Sub

    Private Sub BtnGoMs_Click(sender As Object, e As EventArgs)
        Try
            Settings.Set("LinkAuthEnabled", False)
            Settings.Set("LoginPageType", 0)
            If McInstanceSelected IsNot Nothing Then Settings.Set("VersionServerLogin", 0, Instance:=McInstanceSelected)
            If FrmLaunchLeft IsNot Nothing Then
                FrmLaunchLeft.RadioLoginType5.Checked = True
                FrmLaunchLeft.RefreshPage(False, True)
            End If
            RefreshOfficialStatus()
            Hint("已切换到正版登录，请回到启动页点击「启动」开始微软验证。", HintType.Blue)
        Catch ex As Exception
            Logger.Warn(ex, "切换正版登录失败")
            Hint("切换失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

    Private Sub BtnMsHelp_Click(sender As Object, e As EventArgs)
        MyMsgBox("本启动器已内置微软官方公开的 Minecraft 客户端 ID，正版验证无需自行申请 Azure 应用或 Mojang AppID 审核。" & vbCrLf & vbCrLf &
                 "登录流程：" & vbCrLf &
                 "1. 在启动页选择「正版」并点击启动；" & vbCrLf &
                 "2. 浏览器自动打开微软官方登录页，使用拥有 Minecraft 的微软账号登录；" & vbCrLf &
                 "3. 登录后跳转到空白页，复制地址栏完整链接（包含 code=...）；" & vbCrLf &
                 "4. 粘贴到启动器的登录窗口，点击「完成登录」即可。" & vbCrLf & vbCrLf &
                 "若需使用自建 Azure 应用，可设置环境变量 PCL_MS_CLIENT_ID 后重启启动器，程序会自动切回设备码流。", "正版登录说明")
    End Sub

    Private Sub BtnTestCf_Click(sender As Object, e As EventArgs)
        Dim UseMirror As Boolean = String.IsNullOrWhiteSpace(CurseForgeAPIKey)
        Dim Url As String = If(UseMirror,
            "https://mod.mcimirror.top/curseforge/v1/mods/search?gameId=432&pageSize=1",
            "https://api.curseforge.com/v1/mods/search?gameId=432&pageSize=1")
        UiHint("正在测试 CurseForge……")
        RunInThread(
            Sub()
                Try
                    Dim Raw As String = NetRequestByClient(Url, HttpMethod.Get, Timeout:=20000)
                    Dim Json As JObject = Raw.DeserializeJson()
                    Dim Total As String = If(Json("pagination") Is Nothing, "?", Json("pagination")("totalCount").ToString())
                    UiHint("CurseForge 可用（" & If(UseMirror, "MCIM 免 Key 镜像", "官方 API") & "），共 " & Total & " 个模组。", HintType.Green)
                Catch ex As Exception
                    UiHint("CurseForge 测试失败：" & ex.Message, HintType.Red)
                End Try
            End Sub)
    End Sub

    Private Sub BtnRefreshOfficial_Click(sender As Object, e As EventArgs)
        Reload()
        Hint("状态已刷新。", HintType.Blue)
    End Sub

#End Region

End Class
