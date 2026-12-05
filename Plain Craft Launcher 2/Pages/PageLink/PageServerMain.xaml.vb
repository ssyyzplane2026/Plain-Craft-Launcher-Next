Imports System.Windows.Controls

Public Class PageServerMain

    Private PageReady As Boolean = False
    Private SelectedServer As ModLinkServer.ServerEntry = Nothing

    Private Sub PageServerMain_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        If PageReady Then Return
        PageReady = True
        '从联机设置读取一键开服默认值
        Try
            TextMemory.Text = ModLinkServer.LinkSetting("LinkServerMemory", "2048")
            TextPort.Text = ModLinkServer.LinkSetting("LinkServerPort", "25565")
        Catch
        End Try
        RefreshServers()
        LoadVersions()
    End Sub

    Private Sub LoadVersions()
        LabCreateStatus.Text = "正在加载 Minecraft 版本列表……"
        Task.Run(Sub()
                     Try
                         Dim Versions = ModLinkServer.GameVersionList(60)
                         Dispatcher.Invoke(Sub()
                                               ComboVersion.Items.Clear()
                                               For Each V In Versions
                                                   ComboVersion.Items.Add(New ComboBoxItem With {.Content = V})
                                               Next
                                               If ComboVersion.Items.Count > 0 Then ComboVersion.SelectedIndex = 0
                                               LabCreateStatus.Text = "提示：服务端与 Java 均保存在 D 盘，不会占用 C 盘空间。"
                                           End Sub)
                     Catch ex As Exception
                         Dispatcher.Invoke(Sub() LabCreateStatus.Text = "版本列表加载失败：" & ex.Message)
                     End Try
                 End Sub)
    End Sub

    Private Sub AppendConsole(Text As String)
        Dispatcher.Invoke(Sub()
                              TextConsole.AppendText(Text & vbCrLf)
                              If TextConsole.Text.Length > 20000 Then TextConsole.Text = TextConsole.Text.Substring(TextConsole.Text.Length - 20000)
                              TextConsole.ScrollToEnd()
                          End Sub)
    End Sub

    Private Sub BtnCreate_Click(sender As Object, e As MouseButtonEventArgs)
        If ComboVersion.SelectedItem Is Nothing Then
            Hint("请先选择游戏版本", HintType.Red)
            Return
        End If
        Dim Version = CType(ComboVersion.SelectedItem, ComboBoxItem).Content.ToString()
        Dim TypeItem = CType(ComboType.SelectedItem, ComboBoxItem)
        If TypeItem Is Nothing Then Return
        Dim Kind = ModLinkServer.ParseServerKind(TypeItem.Tag.ToString())
        Dim Name = TextServerName.Text.Trim
        If String.IsNullOrEmpty(Name) Then
            Hint("请输入服务器名称", HintType.Red)
            Return
        End If
        Dim Memory As Integer = 2048
        Dim Port As Integer = 25565
        If Not Integer.TryParse(TextMemory.Text, Memory) OrElse Memory < 512 Then
            Hint("内存必须为不小于 512 的数字", HintType.Red)
            Return
        End If
        If Not Integer.TryParse(TextPort.Text, Port) OrElse Port < 1024 OrElse Port > 65535 Then
            Hint("端口必须在 1024 ~ 65535 之间", HintType.Red)
            Return
        End If
        BtnCreate.IsEnabled = False
        LabCreateStatus.Text = "正在创建服务器，请稍候……"
        Task.Run(Sub()
                     Try
                         Dim Entry = ModLinkServer.CreateServer(Name, Version, Kind, Memory, Port,
                                                                 CheckOnline.IsChecked.GetValueOrDefault(True),
                                                                 ModLinkServer.LinkSetting("LinkServerJava", ""))
                         Dispatcher.Invoke(Sub()
                                               LabCreateStatus.Text = "已创建：" & Entry.Directory
                                               RefreshServers()
                                               Hint("服务器创建完成！请同意 EULA 后启动。", HintType.Green)
                                           End Sub)
                     Catch ex As Exception
                         Dispatcher.Invoke(Sub() LabCreateStatus.Text = "创建失败：" & ex.Message)
                     Finally
                         Dispatcher.Invoke(Sub() BtnCreate.IsEnabled = True)
                     End Try
                 End Sub)
    End Sub

    Private Sub RefreshServers()
        ServerListPanel.Children.Clear()
        Dim List = ModLinkServer.LoadServers()
        LabEmptyServer.Visibility = If(List.Count = 0, Visibility.Visible, Visibility.Collapsed)
        For Each Entry In List
            Dim E = Entry
            Dim Card As New MyCard With {
                .Title = E.Name,
                .Margin = New Thickness(0, 0, 0, 10)
            }
            Dim Grid As New Grid()
            Grid.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
            Grid.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(8)})
            Grid.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
            Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
            Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})

            Dim Info As New TextBlock With {
                .Text = $"{E.GameVersion} · {E.ServerType.ToUpperInvariant()} · {E.MemoryMb} MB · 127.0.0.1:{E.Port}" & vbCrLf &
                        $"状态：{If(ModLinkServer.IsServerRunning(E.Id), "运行中", "已停止")}" & vbCrLf &
                        $"目录：{E.Directory}",
                .TextWrapping = TextWrapping.Wrap,
                .FontSize = 13
            }
            Grid.Children.Add(Info)
            Grid.SetRow(Info, 0)
            Grid.SetColumn(Info, 0)

            Dim Stack As New StackPanel With {.Orientation = Orientation.Horizontal}
            Dim BtnSelect As New MyButton With {.Text = "选中", .Padding = New Thickness(10, 6, 10, 6), .Margin = New Thickness(0, 0, 8, 0)}
            AddHandler BtnSelect.Click, Sub(sender As Object, bArgs As MouseButtonEventArgs)
                                            SelectedServer = E
                                            Hint("已选中服务器：" & E.Name, HintType.Blue)
                                        End Sub
            Stack.Children.Add(BtnSelect)

            Dim BtnDelete As New MyButton With {.Text = "删除", .Padding = New Thickness(10, 6, 10, 6)}
            AddHandler BtnDelete.Click, Sub(sender As Object, bArgs As MouseButtonEventArgs)
                                            Try
                                                ModLinkServer.StopServer(E.Id)
                                                If Directory.Exists(E.Directory) Then Directory.Delete(E.Directory, True)
                                                Dim L = ModLinkServer.LoadServers()
                                                L.RemoveAll(Function(x) x.Id = E.Id)
                                                ModLinkServer.SaveServers(L)
                                                If SelectedServer Is E Then SelectedServer = Nothing
                                                RefreshServers()
                                            Catch ex As Exception
                                                Hint("删除失败：" & ex.Message, HintType.Red)
                                            End Try
                                        End Sub
            Stack.Children.Add(BtnDelete)
            Grid.Children.Add(Stack)
            Grid.SetRow(Stack, 0)
            Grid.SetColumn(Stack, 1)
            Grid.Margin = New Thickness(0, 40, 0, 0)
            Card.Children.Add(Grid)
            ServerListPanel.Children.Add(Card)
        Next
    End Sub

    Private Function RequireServer() As Boolean
        If SelectedServer Is Nothing Then
            Hint("请先在服务器列表中选中一个服务器", HintType.Red)
            Return False
        End If
        Return True
    End Function

    Private Sub BtnStart_Click(sender As Object, e As MouseButtonEventArgs)
        If Not RequireServer() Then Return
        Try
            TextConsole.Clear()
            AppendConsole("正在启动 " & SelectedServer.Name & " ……")
            ModLinkServer.StartServer(SelectedServer, AddressOf AppendConsole)
            RefreshServers()
        Catch ex As Exception
            Hint("启动失败：" & ex.Message, HintType.Red)
            AppendConsole("[错误] " & ex.Message)
        End Try
    End Sub

    Private Sub BtnStop_Click(sender As Object, e As MouseButtonEventArgs)
        If Not RequireServer() Then Return
        Try
            ModLinkServer.StopServer(SelectedServer.Id)
            AppendConsole("服务器已停止")
            RefreshServers()
        Catch ex As Exception
            Hint("停止失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

    Private Sub BtnEula_Click(sender As Object, e As MouseButtonEventArgs)
        If Not RequireServer() Then Return
        Dim Result = MyMsgBox("Minecraft 服务条款与最终用户许可协议（EULA）规定，你不能以此服务器进行盈利或违反规则的行为。" & vbCrLf &
                              "完整条款：https://aka.ms/MinecraftEULA" & vbCrLf & vbCrLf &
                              "点击「确定」代表你已阅读并同意该协议。", "同意 Minecraft EULA", "确定", "取消")
        If Result = 1 Then
            ModLinkServer.AcceptEula(SelectedServer)
            Hint("已同意 EULA，现在可以启动服务器。", HintType.Green)
            RefreshServers()
        End If
    End Sub

    Private Sub BtnCopyAddress_Click(sender As Object, e As MouseButtonEventArgs)
        If Not RequireServer() Then Return
        ClipboardSet(ModLinkServer.ServerAddress(SelectedServer))
    End Sub

    Private Sub BtnOpenFolder_Click(sender As Object, e As MouseButtonEventArgs)
        If Not RequireServer() Then Return
        Try
            Process.Start("explorer.exe", SelectedServer.Directory)
        Catch ex As Exception
            Hint("打开目录失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

End Class
