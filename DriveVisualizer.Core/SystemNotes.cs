namespace DriveVisualizer.Core;

/// <summary>
/// 中文名 + 说明 for well-known Windows system items, so the tree can show
/// "临时文件夹（Temp）" plus a one-line explanation instead of a bare English name.
/// The user never has to look a name up in a separate document.
/// </summary>
public static class SystemNotes
{
    public readonly record struct Note(string ChineseName, string What, string Advice);

    /// <summary>Path-suffix rules win over bare-name rules (Windows\Temp vs the user's Temp).</summary>
    private static readonly (string Suffix, Note Note)[] ByPath =
    [
        (@"\windows\system32", new("系统核心目录", "Windows 最核心的系统文件都在这里，删错了电脑就开不了机。", "绝对不要动。")),
        (@"\windows\winsxs", new("组件存储", "系统更新文件的仓库。看起来巨大，但很多是同一个文件被算了好几次，所以数字虚高。", "不能直接删，用系统自带的清理工具处理。")),
        (@"\windows\temp", new("系统临时文件夹", "系统和安装程序临时放文件的地方，装完软件经常不清。", "可以删，个别删不掉的跳过就行。")),
        (@"\windows\softwaredistribution\download", new("Windows 更新下载缓存", "系统更新下载下来的安装包。", "更新卡住时可以清（需要管理员权限）。")),
        (@"\windows\softwaredistribution", new("Windows 更新数据库", "系统更新的记录和下载缓存。", "不要整个删，只清 Download 子目录。")),
        (@"\programdata\microsoft\windows\deliveryoptimization", new("传递优化缓存", "Windows 更新包为了“局域网内共享”留下的缓存。", "可以清，清理后只是不能再共享给别的电脑。")),
        (@"\programdata\package cache", new("安装包缓存", "卸载和修复软件时要用的安装包。", "不要删，删了可能导致软件无法修复或卸载。")),
        (@"\programdata\microsoft\windows\installer", new("安装程序缓存", "系统安装程序留下的记录和安装包。", "不要删。")),
        (@"\appdata\local\temp", new("临时文件夹", "程序安装、解压、运行时临时放文件的地方，用完本该自动删，但很多程序不删干净。", "可以删，先关掉正在用的程序。")),
        (@"\appdata\local\microsoft\edge\user data", new("浏览器数据", "Edge 浏览器存的缓存、登录状态、扩展和离线网页数据。", "可以清，但网站要重新登录。")),
        (@"\microsoft\edge\application", new("浏览器程序目录", "Edge 浏览器本体。系统升级后这里常残留旧版本。", "确认不需要回退旧版本后，可以删旧版本目录。")),
        (@"\appdata\local\google\chrome", new("Chrome 数据", "Chrome 浏览器的缓存、登录状态和扩展。", "可以清，但网站要重新登录。")),
        (@"\doubao\user data\update", new("豆包更新包", "豆包客户端下载的更新安装包。", "更新完成后可以删。")),
        (@"\doubao\user data\unpack", new("豆包更新解压目录", "更新包解压出来的临时文件。", "可以删。")),
        (@"\doubao\user data", new("豆包数据", "豆包客户端的本地数据、缓存和聊天记录。", "只清缓存和更新包，别整个删。")),
        (@"\appdata\local\packages", new("商店应用数据", "微软商店里安装的应用存的数据。", "不要整体删。")),
        (@"\microsoft\edgeupdate", new("Edge 更新程序", "Edge 浏览器自动更新的后台程序和数据。", "不要删。")),
        (@"\onedrive", new("微软云盘", "同步到云端的文件。本地可能只是“占位”，实际没占多少空间。", "删之前先确认云端已经同步好。")),
    ];

    private static readonly Dictionary<string, Note> ByName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Windows"] = new("系统目录", "Windows 操作系统本体。", "绝对不要动。"),
        ["Users"] = new("用户文件夹", "这台电脑上所有用户的个人文件都在这里。", "不要整体删除。"),
        ["Program Files"] = new("程序安装目录（64 位）", "你安装的软件本体都在这里。", "别手动删，用“卸载程序”去卸。"),
        ["Program Files (x86)"] = new("程序安装目录（32 位）", "老版本和 32 位软件的本体在这里。", "别手动删，用“卸载程序”去卸。"),
        ["ProgramData"] = new("全机共享数据", "所有用户共用的程序数据：更新包、配置、缓存。", "只清更新残留，不要整体删。"),
        ["$Recycle.Bin"] = new("回收站", "你删掉但还没清空的文件。", "可以清空，清空后无法还原。"),
        ["System Volume Information"] = new("系统还原与卷影副本", "Windows 给“还原点”和“文件历史版本”占的空间，普通用户看不到里面的内容。", "只能用系统工具处理，不要直接删。"),
        ["Recovery"] = new("恢复分区", "开机时按 F11 进入的恢复环境。", "不要动。"),
        ["PerfLogs"] = new("性能日志", "Windows 性能诊断留下的日志文件。", "可以删。"),
        ["Config.Msi"] = new("安装回滚信息", "软件安装失败时用来回滚的临时数据。", "安装完成后可以删。"),
        ["Windows.old"] = new("旧系统备份", "系统大版本升级后保留的旧系统，用来回退。", "可以用“磁盘清理 → 清理系统文件”删除。"),
        ["pagefile.sys"] = new("虚拟内存页面文件", "内存不够时，Windows 拿硬盘当内存用的文件。", "不要直接删，可在系统设置里调整大小。"),
        ["hiberfil.sys"] = new("休眠文件", "电脑休眠时把内存里的内容存到硬盘，下次开机再读回来。", "如果从不用休眠，可以用命令关掉（需要管理员），能省好几个 G。"),
        ["swapfile.sys"] = new("交换文件", "给应用商店类应用用的交换文件。", "不要动。"),
        ["WinSxS"] = new("组件存储", "系统更新文件的仓库。数字虚高，因为同一个文件被算了好几次。", "不能直接删，用系统自带的清理工具处理。"),
        ["Temp"] = new("临时文件夹", "程序安装、解压、运行时临时放文件的地方，用完本该自动删。", "可以删，先关掉正在用的程序。"),
        ["AppData"] = new("应用数据", "几乎所有软件私下存东西的地方：缓存、聊天记录、数据库、配置。", "不要整个删，进去看具体软件的子文件夹。"),
        ["Local"] = new("本机数据", "只存在这台电脑上的数据，缓存大多在这里。", "按软件逐个判断。"),
        ["Roaming"] = new("漫游数据", "跟着你的账号走的配置和数据。", "一般不动。"),
        ["LocalLow"] = new("低权限数据", "浏览器等程序在低权限下存的数据。", "一般不动。"),
        ["Downloads"] = new("下载", "你下载的文件，安装包和压缩包常常堆在这里。", "自己判断着删。"),
        ["Desktop"] = new("桌面", "放在桌面上的文件。", "自己判断着删。"),
        ["Documents"] = new("文档", "你的文档。", "自己判断着删。"),
        ["Pictures"] = new("图片", "你的图片。", "自己判断着删。"),
        ["Videos"] = new("视频", "你的视频，通常很占地方。", "自己判断着删。"),
        ["Music"] = new("音乐", "你的音乐。", "自己判断着删。"),
        ["node_modules"] = new("依赖包", "程序员项目里下载的依赖，装完平时用不上。", "可以删，需要时会重新下载。"),
        [".git"] = new("版本库", "代码的版本历史记录。", "删了会丢历史，不要删。"),
        ["bin"] = new("编译产物", "编译时生成的可执行文件。", "可以删，重新编译就会回来。"),
        ["obj"] = new("编译中间文件", "编译过程中生成的临时文件。", "可以删，重新编译就会回来。"),
        ["Service Worker"] = new("浏览器离线数据", "网页存在本地的离线数据和缓存，特别能长。", "可以清，但网站要重新登录。"),
        ["Cache"] = new("缓存", "程序为了加速留下的临时数据。", "一般可以删，删完会重新生成。"),
        ["Cache_Data"] = new("缓存", "浏览器为了加速留下的网页缓存。", "可以删，删完会重新生成。"),
        ["Code Cache"] = new("代码缓存", "浏览器为了加速留下的脚本缓存。", "可以删。"),
        ["GPUCache"] = new("显卡缓存", "浏览器调用显卡时留下的缓存。", "可以删。"),
        ["DawnCache"] = new("图形缓存", "浏览器图形渲染留下的缓存。", "可以删。"),
        ["IndexedDB"] = new("网页数据库", "网页存在本地的数据库，比如离线内容。", "可以清，但网站数据会丢。"),
        ["Logs"] = new("日志", "程序运行时留下的记录文件。", "一般可以删。"),
        ["CrashDumps"] = new("崩溃转储", "程序崩溃时留下的内存快照，用来排查问题。", "可以删。"),
        ["update"] = new("更新包", "软件下载的更新安装包。", "更新完成后可以删。"),
        ["unpack"] = new("解压目录", "更新包解压出来的临时文件。", "可以删。"),
        ["Doubao"] = new("豆包", "豆包客户端的本地数据。", "只清缓存和更新包。"),
        ["Edge"] = new("Edge 浏览器", "微软自带浏览器的程序和数据。", "旧版本目录确认后再删。"),
        ["Chrome"] = new("Chrome 浏览器", "谷歌浏览器的程序和数据。", "只清缓存，别删程序本体。"),
        ["Application"] = new("程序目录", "软件本体所在的位置。", "不要整个删。"),
        ["Microsoft"] = new("微软系统组件", "Windows 自带组件和应用的数据。", "不要整体删。"),
        ["Packages"] = new("商店应用数据", "微软商店里安装的应用存的数据。", "不要整体删。"),
        [".workbuddy"] = new("AI 办公工具数据", "AI 办公工具的会话记录和备份，会一直增长。", "旧的会话可以删。"),
        [".cache"] = new("缓存目录", "程序留下的缓存。", "一般可以删。"),
        [".codex"] = new("AI 编程工具数据", "AI 编程工具的本地数据和缓存。", "按需清理。"),
        [".qoder"] = new("AI 编程工具数据", "AI 编程工具的本地数据和缓存。", "按需清理。"),
        [".trae-cn"] = new("AI 编程工具数据", "AI 编程工具的本地数据和缓存。", "按需清理。"),
        ["Intel"] = new("英特尔驱动数据", "英特尔驱动和组件留下的数据。", "不要删。"),
        ["AMD"] = new("AMD 驱动数据", "AMD 驱动和组件留下的数据。", "不要删。"),
        ["NVIDIA"] = new("英伟达驱动数据", "显卡驱动和组件留下的数据。", "不要删。"),
        ["System32"] = new("系统核心目录", "Windows 最核心的系统文件。", "绝对不要动。"),
        ["Fonts"] = new("字体", "系统和你安装的字体文件。", "不要删。"),
        ["Drivers"] = new("驱动", "硬件驱动文件。", "不要删。"),
    };

    /// <summary>Returns the note for a path/name pair, or null when the item is not a known system item.</summary>
    public static Note? Lookup(string fullPath, string name)
    {
        if (!string.IsNullOrEmpty(fullPath))
        {
            foreach (var (suffix, note) in ByPath)
                if (fullPath.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    return note;
        }
        return ByName.TryGetValue(name, out var byName) ? byName : null;
    }
}
