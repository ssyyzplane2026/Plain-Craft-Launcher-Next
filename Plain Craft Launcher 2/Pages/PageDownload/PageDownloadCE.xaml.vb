'======================================================================
' Plain Craft Launcher Next - PCL CE 下载分类页（世界 / 收藏夹 / 9 个安装包）
' 使用 PCL 原生 MyCard / MyButton 控件，保持 PCL 界面风格。
'======================================================================

Public Class PageDownloadCE

    ''' <summary>当前页面对应的下载分类。</summary>
    Public Property Kind As ModCEDownload.CEKind = ModCEDownload.CEKind.Minecraft

    Private IsLoadedOnce As Boolean = False
    Private IsRefreshing As Boolean = False

    Public Sub New(Kind As ModCEDownload.CEKind)
        InitializeComponent()
        Me.Kind = Kind
        AddHandler Me.Loaded, AddressOf Page_Loaded
        AddHandler Me.PageEnter, AddressOf Page_PageEnter
        AddHandler BtnRefresh.Click, AddressOf BtnRefresh_Click
        AddHandler BtnOpenSource.Click, AddressOf BtnOpenSource_Click
    End Sub

    '设计时/反射用的无参构造（XAML x:Class 需要）
    Public Sub New()
        InitializeComponent()
        AddHandler Me.Loaded, AddressOf Page_Loaded
        AddHandler Me.PageEnter, AddressOf Page_PageEnter
        AddHandler BtnRefresh.Click, AddressOf BtnRefresh_Click
        AddHandler BtnOpenSource.Click, AddressOf BtnOpenSource_Click
    End Sub

    Private Sub Page_Loaded(sender As Object, e As RoutedEventArgs)
        If IsLoadedOnce Then Return
        IsLoadedOnce = True
        InitInfo()
        RefreshList()
    End Sub

    Private Sub Page_PageEnter()
        '每次切换回本页时更新标题并允许手动刷新
        InitInfo()
    End Sub

    Private Sub InitInfo()
        Try
            CardInfo.Title = ModCEDownload.KindName(Kind)
            CardList.Title = ModCEDownload.KindName(Kind) & " · 可下载内容"
            TextDesc.Text = ModCEDownload.KindDesc(Kind) & vbCrLf &
                            "全地区可用：官方源 / BMCLAPI / CERNET MirrorZ / MCIM / 8mi 自动回退，无任何地区限制。"
            BtnOpenSource.Text = If(ModCEDownload.IsInstaller(Kind), "打开官网", "打开来源页")
        Catch ex As Exception
            Logger.Warn("[PageDownloadCE] 初始化信息失败：" & ex.Message)
        End Try
    End Sub

    Private Sub BtnRefresh_Click(sender As Object, e As MouseButtonEventArgs)
        RefreshList()
    End Sub

    Private Sub BtnOpenSource_Click(sender As Object, e As MouseButtonEventArgs)
        Try
            Dim Url As String = Nothing
            Select Case Kind
                Case ModCEDownload.CEKind.World : Url = "https://modrinth.com/maps"
                Case ModCEDownload.CEKind.Favorites : Url = "https://modrinth.com/"
                Case ModCEDownload.CEKind.Minecraft : Url = "https://www.minecraft.net/"
                Case ModCEDownload.CEKind.OptiFine : Url = "https://optifine.net/downloads"
                Case ModCEDownload.CEKind.Forge : Url = "https://files.minecraftforge.net/"
                Case ModCEDownload.CEKind.NeoForge : Url = "https://neoforged.net/"
                Case ModCEDownload.CEKind.Cleanroom : Url = "https://github.com/CleanroomMC/Cleanroom/releases"
                Case ModCEDownload.CEKind.Fabric : Url = "https://fabricmc.net/use/installer"
                Case ModCEDownload.CEKind.LegacyFabric : Url = "https://legacyfabric.net/"
                Case ModCEDownload.CEKind.LabyMod : Url = "https://labymod.net/"
                Case ModCEDownload.CEKind.LiteLoader : Url = "https://liteloader.com/"
            End Select
            If String.IsNullOrEmpty(Url) Then Return
            Process.Start(New ProcessStartInfo(Url) With {.UseShellExecute = True})
        Catch ex As Exception
            Hint("打开来源页失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

#Region "列表渲染"

    Public Sub RefreshList()
        If IsRefreshing Then Return
        IsRefreshing = True
        Try
            ItemPanel.Children.Clear()
            ItemPanel.Children.Add(New TextBlock With {
                .Text = "正在从全地区镜像加载……",
                .FontSize = 13,
                .Foreground = CType(Application.Current.Resources("ColorBrushGray3"), Brush)})

            Dim KindNow = Kind
            Threading.Tasks.Task.Run(
                Sub()
                    Dim Items = ModCEDownload.LoadItems(KindNow)
                    RunInUi(
                        Sub()
                            Try
                                RenderItems(Items)
                            Catch ex As Exception
                                Hint("渲染列表失败：" & ex.Message, HintType.Red)
                            Finally
                                IsRefreshing = False
                            End Try
                        End Sub)
                End Sub)
        Catch ex As Exception
            IsRefreshing = False
            Hint("加载列表失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

    Private Sub RenderItems(Items As List(Of ModCEDownload.CEItem))
        ItemPanel.Children.Clear()
        If Items Is Nothing OrElse Items.Count = 0 Then
            ItemPanel.Children.Add(New TextBlock With {
                .Text = "暂未获取到内容。请检查网络后点击「刷新列表」，或使用「打开来源页」访问官网。",
                .FontSize = 13, .TextWrapping = TextWrapping.Wrap})
            Return
        End If

        Dim Shown = 0
        For Each Item In Items
            If Shown >= 80 Then Exit For
            Shown += 1
            ItemPanel.Children.Add(BuildRow(Item))
        Next
        If Items.Count > Shown Then
            ItemPanel.Children.Add(New TextBlock With {
                .Text = $"共 {Items.Count} 项，已显示前 {Shown} 项。",
                .FontSize = 12, .Margin = New Thickness(0, 10, 0, 0),
                .Foreground = CType(Application.Current.Resources("ColorBrushGray3"), Brush)})
        End If
    End Sub

    Private Function BuildRow(Item As ModCEDownload.CEItem) As FrameworkElement
        Dim Grid As New Grid With {.Margin = New Thickness(0, 0, 0, 10)}
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})

        Dim Stack As New StackPanel
        Stack.Children.Add(New TextBlock With {
            .Text = Item.Name, .FontSize = 14, .TextTrimming = TextTrimming.CharacterEllipsis})
        If Not String.IsNullOrEmpty(Item.Detail) Then
            Stack.Children.Add(New TextBlock With {
                .Text = Item.Detail, .FontSize = 12, .TextWrapping = TextWrapping.Wrap,
                .MaxHeight = 34, .TextTrimming = TextTrimming.CharacterEllipsis,
                .Foreground = CType(Application.Current.Resources("ColorBrushGray3"), Brush)})
        End If
        Grid.Children.Add(Stack)

        Dim Buttons As New StackPanel With {.Orientation = Orientation.Horizontal, .VerticalAlignment = VerticalAlignment.Center}

        If Item.DownloadUrls IsNot Nothing AndAlso Item.DownloadUrls.Count > 0 Then
            Dim BtnDownload As New MyButton With {
                .Text = "下载", .Padding = New Thickness(10, 6, 10, 6), .Margin = New Thickness(8, 0, 0, 0)}
            Dim Captured = Item
            AddHandler BtnDownload.Click,
                Sub(sender As Object, ev As MouseButtonEventArgs)
                    Hint("正在下载 " & Captured.Name & " ……", HintType.Blue)
                    ModCEDownload.DownloadItem(Kind, Captured,
                        Sub(PathValue, Err)
                            RunInUi(
                                Sub()
                                    If Err IsNot Nothing Then
                                        Hint("下载失败：" & Err, HintType.Red)
                                    Else
                                        Hint("已下载到：" & PathValue, HintType.Green)
                                    End If
                                End Sub)
                        End Sub)
                End Sub
            Buttons.Children.Add(BtnDownload)
        End If

        If Not String.IsNullOrEmpty(Item.SourceUrl) Then
            Dim BtnSource As New MyButton With {
                .Text = If(Kind = ModCEDownload.CEKind.Favorites, "打开", "来源"),
                .Padding = New Thickness(10, 6, 10, 6), .Margin = New Thickness(8, 0, 0, 0)}
            Dim Url = Item.SourceUrl
            AddHandler BtnSource.Click,
                Sub(sender As Object, ev As MouseButtonEventArgs)
                    Try
                        Process.Start(New ProcessStartInfo(Url) With {.UseShellExecute = True})
                    Catch ex As Exception
                        Hint("打开失败：" & ex.Message, HintType.Red)
                    End Try
                End Sub
            Buttons.Children.Add(BtnSource)
        End If

        If Kind <> ModCEDownload.CEKind.Favorites Then
            Dim BtnFav As New MyButton With {
                .Text = "收藏", .Padding = New Thickness(10, 6, 10, 6), .Margin = New Thickness(8, 0, 0, 0)}
            Dim Fav = Item
            AddHandler BtnFav.Click,
                Sub(sender As Object, ev As MouseButtonEventArgs)
                    ModCEDownload.AddFavorite(Fav.Name, Fav.Detail, Fav.SourceUrl, ModCEDownload.KindName(Kind))
                    Hint("已加入收藏夹：" & Fav.Name, HintType.Green)
                End Sub
            Buttons.Children.Add(BtnFav)
        Else
            Dim BtnRemove As New MyButton With {
                .Text = "取消收藏", .Padding = New Thickness(10, 6, 10, 6), .Margin = New Thickness(8, 0, 0, 0)}
            Dim Fav = Item
            AddHandler BtnRemove.Click,
                Sub(sender As Object, ev As MouseButtonEventArgs)
                    ModCEDownload.RemoveFavorite(Fav.Name, Fav.SourceUrl)
                    Hint("已从收藏夹移除：" & Fav.Name, HintType.Green)
                    RefreshList()
                End Sub
            Buttons.Children.Add(BtnRemove)
        End If

        Grid.SetColumn(Buttons, 1)
        Grid.Children.Add(Buttons)
        Return Grid
    End Function

#End Region

End Class
