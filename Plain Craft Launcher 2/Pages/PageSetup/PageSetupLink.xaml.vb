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

End Class
