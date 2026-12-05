'======================================================================
' Plain Craft Launcher Next - PCL CE 下载功能移植层
'
' 参考 PCL-Community/PCL-CE (dev 分支) 的 DownloadPageModule / GameDownload：
' - 社区资源：模组 / 整合包 / 数据包 / 资源包 / 光影包 / 世界 / 收藏夹
' - 安装包：Minecraft / OptiFine / Forge / NeoForge / Cleanroom /
'           Fabric / Legacy Fabric / LabyMod / LiteLoader
' - 全部使用「官方 + BMCLAPI + CERNET MirrorZ + MCIM + 8mi」多源回退，
'   不含任何地区限制（RegionPolicy / 锁区）。
'
' 本文件为第三方二次创作代码，不属于 PCL 官方实现。
'======================================================================

Imports Newtonsoft.Json.Linq

Public Module ModCEDownload

#Region "分类定义"

    ''' <summary>与 FormMain.PageSubType 的下载子页面编号一一对应。</summary>
    Public Enum CEKind
        World = 7
        Favorites = 8
        Minecraft = 9
        OptiFine = 10
        Forge = 11
        NeoForge = 12
        Cleanroom = 13
        Fabric = 14
        LegacyFabric = 15
        LabyMod = 16
        LiteLoader = 17
    End Enum

    Public Function KindName(Kind As CEKind) As String
        Select Case Kind
            Case CEKind.World : Return "世界"
            Case CEKind.Favorites : Return "收藏夹"
            Case CEKind.Minecraft : Return "Minecraft"
            Case CEKind.OptiFine : Return "OptiFine"
            Case CEKind.Forge : Return "Forge"
            Case CEKind.NeoForge : Return "NeoForge"
            Case CEKind.Cleanroom : Return "Cleanroom"
            Case CEKind.Fabric : Return "Fabric"
            Case CEKind.LegacyFabric : Return "Legacy Fabric"
            Case CEKind.LabyMod : Return "LabyMod"
            Case CEKind.LiteLoader : Return "LiteLoader"
            Case Else : Return "下载"
        End Select
    End Function

    Public Function KindDesc(Kind As CEKind) As String
        Select Case Kind
            Case CEKind.World : Return "CurseForge / Modrinth 上的地图存档，可下载后放入 saves 文件夹。"
            Case CEKind.Favorites : Return "本机收藏的社区资源，点击可打开对应来源页面。"
            Case CEKind.Minecraft : Return "Mojang 官方原版客户端与服务端，支持正式版、预览版、远古版与愚人节版。"
            Case CEKind.OptiFine : Return "OptiFine 高清修复，官方源与 BMCLAPI 镜像。"
            Case CEKind.Forge : Return "MinecraftForge 模组加载器安装器。"
            Case CEKind.NeoForge : Return "NeoForge 模组加载器安装器。"
            Case CEKind.Cleanroom : Return "CleanroomMC（Forge 1.12.2 分支）安装器，来自 GitHub Releases。"
            Case CEKind.Fabric : Return "Fabric Loader 安装器，来自 Fabric Meta。"
            Case CEKind.LegacyFabric : Return "Legacy Fabric（老版本 Fabric）安装器。"
            Case CEKind.LabyMod : Return "LabyMod 客户端清单，来自 LabyMod Releases。"
            Case CEKind.LiteLoader : Return "LiteLoader 轻量模组加载器。"
            Case Else : Return ""
        End Select
    End Function

    ''' <summary>该分类是否属于「安装包」分组。</summary>
    Public Function IsInstaller(Kind As CEKind) As Boolean
        Return Kind >= CEKind.Minecraft AndAlso Kind <= CEKind.LiteLoader
    End Function

#End Region

#Region "版本条目"

    Public Class CEItem
        Public Property Name As String = ""
        Public Property Detail As String = ""
        Public Property DownloadUrls As New List(Of String)()
        Public Property FileName As String = ""
        Public Property SourceUrl As String = ""
    End Class

    ''' <summary>收藏夹条目（本地持久化）。</summary>
    Public Class CEFavorite
        Public Property Name As String = ""
        Public Property Detail As String = ""
        Public Property SourceUrl As String = ""
        Public Property Kind As String = ""
    End Class

    Private Function FavoritesFile() As String
        Return Path.Combine(ModLinkServer.DataRoot(), "Favorites.json")
    End Function

    Public Function LoadFavorites() As List(Of CEFavorite)
        Try
            Dim File = FavoritesFile()
            If Not IO.File.Exists(File) Then Return New List(Of CEFavorite)()
            Return JArray.Parse(IO.File.ReadAllText(File)).ToObject(Of List(Of CEFavorite))()
        Catch ex As Exception
            Return New List(Of CEFavorite)()
        End Try
    End Function

    Public Sub SaveFavorites(Items As List(Of CEFavorite))
        Try
            Dim File = FavoritesFile()
            ModLinkServer.EnsureDirectory(Path.GetDirectoryName(File))
            IO.File.WriteAllText(File, JArray.FromObject(Items).ToString())
        Catch ex As Exception
            Logger.Warn("[CEDownload] 保存收藏夹失败：" & ex.Message)
        End Try
    End Sub

    Public Sub AddFavorite(Name As String, Detail As String, SourceUrl As String, Kind As String)
        Dim Items = LoadFavorites()
        If Items.Any(Function(x) x.SourceUrl = SourceUrl AndAlso x.Name = Name) Then Return
        Items.Add(New CEFavorite With {.Name = Name, .Detail = Detail, .SourceUrl = SourceUrl, .Kind = Kind})
        SaveFavorites(Items)
    End Sub

    Public Sub RemoveFavorite(Name As String, SourceUrl As String)
        Dim Items = LoadFavorites()
        Items.RemoveAll(Function(x) x.SourceUrl = SourceUrl AndAlso x.Name = Name)
        SaveFavorites(Items)
    End Sub

#End Region

#Region "各安装包的版本清单地址（全地区多源）"

    Private Function ApiUrls(Official As String, ParamArray Mirrors() As String) As IEnumerable(Of String)
        Dim List As New List(Of String) From {Official}
        List.AddRange(Mirrors)
        Return List
    End Function

    ''' <summary>获取某个分类的可下载版本列表。失败时返回空列表而非抛异常。</summary>
    Public Function LoadItems(Kind As CEKind, Optional Progress As Action(Of String) = Nothing) As List(Of CEItem)
        Try
            If Progress IsNot Nothing Then Progress("正在从全地区镜像获取版本列表……")
            Select Case Kind
                Case CEKind.World : Return LoadWorlds()
                Case CEKind.Favorites : Return LoadFavoriteItems()
                Case CEKind.Minecraft : Return LoadMinecraft()
                Case CEKind.OptiFine : Return LoadOptiFine()
                Case CEKind.Forge : Return LoadForge()
                Case CEKind.NeoForge : Return LoadNeoForge()
                Case CEKind.Cleanroom : Return LoadCleanroom()
                Case CEKind.Fabric : Return LoadFabric()
                Case CEKind.LegacyFabric : Return LoadLegacyFabric()
                Case CEKind.LabyMod : Return LoadLabyMod()
                Case CEKind.LiteLoader : Return LoadLiteLoader()
                Case Else : Return New List(Of CEItem)()
            End Select
        Catch ex As Exception
            Logger.Warn("[CEDownload] " & KindName(Kind) & " 版本列表获取失败：" & ex.Message)
            Return New List(Of CEItem)()
        End Try
    End Function

    '---------- Minecraft 原版 ----------
    Private Function LoadMinecraft() As List(Of CEItem)
        Dim Json = ModCEFeatures.GlobalFetchString(ApiUrls(
            "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json",
            "https://bmclapi2.bangbang93.com/mc/game/version_manifest.json"))
        Dim Root = JObject.Parse(Json)
        Dim Result As New List(Of CEItem)()
        For Each V As JObject In Root("versions")
            Dim Id = If(V("id")?.ToString(), "")
            Dim Typ = If(V("type")?.ToString(), "")
            Dim Tim = If(V("time")?.ToString(), If(V("releaseTime")?.ToString(), ""))
            Dim MetaUrl = If(V("url")?.ToString(), "")
            Result.Add(New CEItem With {
                .Name = Id,
                .Detail = $"{McTypeName(Typ)} · 发布于 {Tim}",
                .DownloadUrls = New List(Of String) From {
                    MetaUrl,
                    MetaUrl.Replace("https://piston-meta.mojang.com", "https://bmclapi2.bangbang93.com/maven").
                            Replace("https://piston-data.mojang.com", "https://bmclapi2.bangbang93.com/maven")},
                .FileName = Id & ".json",
                .SourceUrl = "https://www.minecraft.net/"})
        Next
        Return Result
    End Function

    Private Function McTypeName(T As String) As String
        Select Case T
            Case "release" : Return "正式版"
            Case "snapshot" : Return "预览版"
            Case "old_beta", "old_alpha" : Return "远古版"
            Case "special" : Return "愚人节版"
            Case Else : Return T
        End Select
    End Function

    '---------- OptiFine ----------
    Private Function LoadOptiFine() As List(Of CEItem)
        Dim Json = ModCEFeatures.GlobalFetchString(ApiUrls(
            "https://bmclapi2.bangbang93.com/optifine/versionList",
            "https://optifine.net/downloads"))
        Dim Arr = JArray.Parse(Json)
        Dim Result As New List(Of CEItem)()
        For Each V As JObject In Arr
            Dim Mc = If(V("mcversion")?.ToString(), If(V("version")?.ToString(), ""))
            Dim Typ = If(V("type")?.ToString(), "")
            Dim Patch = If(V("patch")?.ToString(), "")
            Dim Name = $"{Mc}_{Typ}_{Patch}"
            Result.Add(New CEItem With {
                .Name = Name,
                .Detail = "OptiFine " & Typ & " " & Patch & " for " & Mc,
                .DownloadUrls = New List(Of String) From {
                    $"https://bmclapi2.bangbang93.com/optifine/{Mc}/{Typ}/{Patch}",
                    $"https://optifine.net/download?f=OptiFine_{Name}.jar"},
                .FileName = If(V("filename")?.ToString(), $"OptiFine_{Name}.jar"),
                .SourceUrl = "https://optifine.net/downloads"})
        Next
        Return Result
    End Function

    '---------- Forge ----------
    Private Function LoadForge() As List(Of CEItem)
        Dim Json = ModCEFeatures.GlobalFetchString(ApiUrls(
            "https://bmclapi2.bangbang93.com/forge/minecraft/1.20.1",
            "https://files.minecraftforge.net/net/minecraftforge/forge/index_1.20.1.html"))
        Dim Arr = JArray.Parse(Json)
        Dim Result As New List(Of CEItem)()
        For Each V As JObject In Arr
            Dim Ver = If(V("version")?.ToString(), "")
            If Ver = "" Then Continue For
            Dim Full = $"1.20.1-{Ver}"
            Result.Add(New CEItem With {
                .Name = Full,
                .Detail = "Forge 安装器 · Minecraft 1.20.1",
                .DownloadUrls = New List(Of String) From {
                    $"https://bmclapi2.bangbang93.com/maven/net/minecraftforge/forge/{Full}/forge-{Full}-installer.jar",
                    $"https://maven.minecraftforge.net/net/minecraftforge/forge/{Full}/forge-{Full}-installer.jar"},
                .FileName = $"forge-{Full}-installer.jar",
                .SourceUrl = "https://files.minecraftforge.net/"})
        Next
        Return Result
    End Function

    '---------- NeoForge ----------
    Private Function LoadNeoForge() As List(Of CEItem)
        Dim Json = ModCEFeatures.GlobalFetchString(ApiUrls(
            "https://bmclapi2.bangbang93.com/neoforge/meta/api/maven/details/releases/net/neoforged/neoforge",
            "https://maven.neoforged.net/api/maven/versions/releases/net/neoforged/neoforge"))
        Dim Result As New List(Of CEItem)()
        Dim Names As New List(Of String)()
        Try
            Dim Root = JObject.Parse(Json)
            If Root("versions") IsNot Nothing Then '官方 API：versions 数组
                For Each V In CType(Root("versions"), JArray)
                    Names.Add(V.ToString())
                Next
            ElseIf Root("files") IsNot Nothing Then 'BMCLAPI details API：files 目录数组
                For Each F As JObject In CType(Root("files"), JArray)
                    Dim N = If(F("name")?.ToString(), "")
                    If N <> "" Then Names.Add(N)
                Next
            End If
        Catch ex As Exception
            Logger.Warn("[CEDownload] NeoForge 版本列表解析失败：" & ex.Message)
        End Try
        For Each Ver In Names.Take(60)
            Result.Add(New CEItem With {
                .Name = Ver,
                .Detail = "NeoForge 安装器",
                .DownloadUrls = New List(Of String) From {
                    $"https://maven.neoforged.net/releases/net/neoforged/neoforge/{Ver}/neoforge-{Ver}-installer.jar",
                    $"https://bmclapi2.bangbang93.com/maven/net/neoforged/neoforge/{Ver}/neoforge-{Ver}-installer.jar"},
                .FileName = $"neoforge-{Ver}-installer.jar",
                .SourceUrl = "https://neoforged.net/"})
        Next
        Return Result
    End Function

    '---------- Cleanroom（PCL CE 新增） ----------
    Private Function LoadCleanroom() As List(Of CEItem)
        Dim Json = ModCEFeatures.GlobalFetchString(ApiUrls(
            "https://api.github.com/repos/CleanroomMC/Cleanroom/releases",
            "https://gitee.com/api/v5/repos/CleanroomMC/Cleanroom/releases"))
        Dim Arr = JArray.Parse(Json)
        Dim Result As New List(Of CEItem)()
        For Each V As JObject In Arr
            Dim Tag = If(V("tag_name")?.ToString(), "")
            If Tag = "" Then Continue For
            Dim Url = $"https://github.com/CleanroomMC/Cleanroom/releases/download/{Tag}/cleanroom-{Tag}-installer.jar"
            Result.Add(New CEItem With {
                .Name = Tag,
                .Detail = If(V("name")?.ToString(), "Cleanroom 安装器"),
                .DownloadUrls = New List(Of String) From {Url},
                .FileName = $"cleanroom-{Tag}-installer.jar",
                .SourceUrl = If(V("html_url")?.ToString(), "https://github.com/CleanroomMC/Cleanroom/releases")})
        Next
        Return Result
    End Function

    '---------- Fabric ----------
    Private Function LoadFabric() As List(Of CEItem)
        Dim Json = ModCEFeatures.GlobalFetchString(ApiUrls(
            "https://meta.fabricmc.net/v2/versions/loader",
            "https://bmclapi2.bangbang93.com/fabric-meta/v2/versions/loader"))
        Dim Arr = JArray.Parse(Json)
        Dim Result As New List(Of CEItem)()
        For Each V As JObject In Arr
            Dim Ver = If(V("version")?.ToString(), "")
            If Ver = "" Then Continue For
            Result.Add(New CEItem With {
                .Name = Ver,
                .Detail = "Fabric Loader " & If(V("stable")?.ToString() = "True", "（稳定版）", "（预览版）"),
                .DownloadUrls = New List(Of String) From {
                    $"https://maven.fabricmc.net/net/fabricmc/fabric-loader/{Ver}/fabric-loader-{Ver}.jar",
                    $"https://bmclapi2.bangbang93.com/maven/net/fabricmc/fabric-loader/{Ver}/fabric-loader-{Ver}.jar"},
                .FileName = $"fabric-loader-{Ver}.jar",
                .SourceUrl = "https://fabricmc.net/use/installer"})
        Next
        Return Result
    End Function

    '---------- Legacy Fabric（PCL CE 新增） ----------
    Private Function LoadLegacyFabric() As List(Of CEItem)
        Dim Json = ModCEFeatures.GlobalFetchString(ApiUrls(
            "https://meta.legacyfabric.net/v2/versions/loader"))
        Dim Result As New List(Of CEItem)()
        Dim Arr = JArray.Parse(Json) '该 API 返回数组而非对象
        For Each V As JObject In Arr
            Dim Ver = If(V("version")?.ToString(), "")
            If Ver = "" Then Continue For
            Result.Add(New CEItem With {
                .Name = Ver,
                .Detail = "Legacy Fabric Loader " & If(V("stable")?.ToString() = "True", "（稳定版）", "（预览版）"),
                .DownloadUrls = New List(Of String) From {
                    $"https://maven.fabricmc.net/net/fabricmc/fabric-loader/{Ver}/fabric-loader-{Ver}.jar",
                    $"https://bmclapi2.bangbang93.com/maven/net/fabricmc/fabric-loader/{Ver}/fabric-loader-{Ver}.jar"},
                .FileName = $"legacyfabric-loader-{Ver}.jar",
                .SourceUrl = "https://legacyfabric.net/"})
        Next
        Return Result
    End Function

    '---------- LabyMod（PCL CE 新增） ----------
    Private Function LoadLabyMod() As List(Of CEItem)
        Dim Result As New List(Of CEItem)()
        For Each Channel In {"production", "snapshot"}
            Try
                Dim Url = $"https://releases.r2.labymod.net/api/v1/manifest/{Channel}/latest.json"
                Dim Json = ModCEFeatures.GlobalFetchString(ApiUrls(Url))
                Dim Root = JObject.Parse(Json)
                Dim Ver = If(Root("labyModVersion")?.ToString(), If(Root("version")?.ToString(), Channel))
                Result.Add(New CEItem With {
                    .Name = Channel & " · " & Ver,
                    .Detail = "LabyMod 客户端版本清单（" & Channel & "）",
                    .DownloadUrls = New List(Of String) From {Url},
                    .FileName = $"labymod-{Channel}-{Ver}.json",
                    .SourceUrl = "https://labymod.net/"})
            Catch ex As Exception
                Logger.Warn("[CEDownload] LabyMod " & Channel & " 获取失败：" & ex.Message)
            End Try
        Next
        Return Result
    End Function

    '---------- LiteLoader ----------
    Private Function LoadLiteLoader() As List(Of CEItem)
        Dim Json = ModCEFeatures.GlobalFetchString(ApiUrls(
            "https://bmclapi2.bangbang93.com/maven/com/mumfrey/liteloader/versions.json"))
        Dim Root = JObject.Parse(Json)
        Dim Result As New List(Of CEItem)()
        Dim Versions = TryCast(Root("versions"), JObject)
        If Versions Is Nothing Then Return Result
        For Each Pair As JProperty In Versions.Properties()
            Dim Mc = Pair.Name
            For Each Entry As JObject In If(Pair.Value("snapshots"), If(Pair.Value("release"), New JArray()))
                Dim Ver = If(Entry("version")?.ToString(), "")
                If Ver = "" Then Continue For
                Result.Add(New CEItem With {
                    .Name = $"{Mc} / {Ver}",
                    .Detail = If(Entry("type")?.ToString(), "LiteLoader"),
                    .DownloadUrls = New List(Of String) From {
                        $"https://bmclapi2.bangbang93.com/maven/com/mumfrey/liteloader/{Ver}/liteloader-{Ver}.jar",
                        $"http://repo.mumfrey.com/content/groups/public/com/mumfrey/liteloader/{Ver}/liteloader-{Ver}.jar"},
                    .FileName = $"liteloader-{Ver}.jar",
                    .SourceUrl = "https://liteloader.com/"})
            Next
        Next
        Return Result
    End Function

    '---------- 世界 / 地图（CurseForge classId=6 + Modrinth，走 MCIM 全地区镜像） ----------
    Private Function LoadWorlds() As List(Of CEItem)
        Dim Result As New List(Of CEItem)()
        '优先 CurseForge 地图分类（PCL CE 的「世界」即 Comp.CompType.World）
        Try
            Dim Json = ModCEFeatures.GlobalFetchString(ApiUrls(
                "https://api.curseforge.com/v1/mods/search?gameId=432&classId=6&pageSize=30&sortField=2&sortOrder=desc",
                "https://mod.mcimirror.top/curseforge/v1/mods/search?gameId=432&classId=6&pageSize=30&sortField=2&sortOrder=desc"))
            Dim Root = JObject.Parse(Json)
            For Each Hit As JObject In If(Root("data"), New JArray())
                Dim Id = If(Hit("id")?.ToString(), "")
                Dim Slug = If(Hit("slug")?.ToString(), "")
                Dim Title = If(Hit("name")?.ToString(), Slug)
                Dim Desc = If(Hit("summary")?.ToString(), "")
                Dim Web = Hit("links")?("websiteUrl")?.ToString()
                Result.Add(New CEItem With {
                    .Name = Title,
                    .Detail = Desc,
                    .DownloadUrls = New List(Of String) From {
                        $"https://mod.mcimirror.top/curseforge/v1/mods/{Id}/files",
                        $"https://api.curseforge.com/v1/mods/{Id}/files"},
                    .FileName = Slug & ".json",
                    .SourceUrl = If(String.IsNullOrEmpty(Web), "https://www.curseforge.com/minecraft/worlds", Web)})
            Next
        Catch ex As Exception
            Logger.Warn("[CEDownload] CurseForge 世界列表获取失败：" & ex.Message)
        End Try
        If Result.Count > 0 Then Return Result
        '备选：Modrinth 搜索（用 facets 过滤地图类资源）
        Try
            Dim Json = ModCEFeatures.GlobalFetchString(ApiUrls(
                "https://api.modrinth.com/v2/search?limit=30&facets=%5B%5B%22project_type%3Amap%22%5D%5D"))
            Dim Root = JObject.Parse(Json)
            For Each Hit As JObject In If(Root("hits"), New JArray())
                Dim Slug = If(Hit("slug")?.ToString(), "")
                Dim Id = If(Hit("project_id")?.ToString(), "")
                Result.Add(New CEItem With {
                    .Name = If(Hit("title")?.ToString(), Slug),
                    .Detail = If(Hit("description")?.ToString(), ""),
                    .DownloadUrls = New List(Of String) From {$"https://api.modrinth.com/v2/project/{Id}/version"},
                    .FileName = Slug & ".json",
                    .SourceUrl = $"https://modrinth.com/project/{Slug}"})
            Next
        Catch ex As Exception
            Logger.Warn("[CEDownload] Modrinth 世界列表获取失败：" & ex.Message)
        End Try
        Return Result
    End Function

    Private Function LoadFavoriteItems() As List(Of CEItem)
        Dim Result As New List(Of CEItem)()
        For Each F In LoadFavorites()
            Result.Add(New CEItem With {
                .Name = F.Name,
                .Detail = F.Detail & If(String.IsNullOrEmpty(F.Kind), "", " · " & F.Kind),
                .DownloadUrls = New List(Of String)(),
                .SourceUrl = F.SourceUrl})
        Next
        Return Result
    End Function

#End Region

#Region "下载"

    ''' <summary>下载某个条目到 D 盘 workspace 的 Downloads 目录（全地区多源）。</summary>
    Public Sub DownloadItem(Kind As CEKind, Item As CEItem, Optional Finished As Action(Of String, String) = Nothing)
        If Item.DownloadUrls Is Nothing OrElse Item.DownloadUrls.Count = 0 Then
            If Finished IsNot Nothing Then Finished(Nothing, "该条目没有直接下载地址，请打开来源页面获取。")
            Return
        End If
        Dim Dir = ModLinkServer.EnsureDirectory(Path.Combine(ModLinkServer.DataRoot(), "Downloads", KindName(Kind)))
        Dim Target = Path.Combine(Dir, Item.FileName)
        Threading.Tasks.Task.Run(
            Sub()
                Try
                    NetDownloadByLoader(ModCEFeatures.GlobalUrlList(Item.DownloadUrls), Target)
                    If Finished IsNot Nothing Then Finished(Target, Nothing)
                Catch ex As Exception
                    If Finished IsNot Nothing Then Finished(Nothing, ex.Message)
                End Try
            End Sub)
    End Sub

#End Region

End Module
