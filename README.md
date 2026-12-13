# DriveVisualizer（中文版）

> **非官方中文修改版。** 原项目：[guscatalano/DriveVisualizer](https://github.com/guscatalano/DriveVisualizer)（MIT 许可，作者 Gus Catalano）。
> 本仓库在原项目基础上做了界面汉化、C 盘名词解释和新图标；未改动部分的版权归原作者所有。

## 这个版本改了什么

| 改动 | 说明 |
|---|---|
| 界面全中文 | 工具栏、列表表头、右键菜单、设置页、HTML 报告、历史图表、对话框全部汉化；9 种文件类别名也改成中文 |
| C 盘名词解释 | 列表里每个系统名词直接显示“中文名（英文原名）+ 它是干什么的 + 能不能删”，不用再查文档。内置约 90 条规则（18 条按完整路径匹配 + 70 条按名字匹配），实现见 `DriveVisualizer.Core/SystemNotes.cs` |
| 新图标 | 替换了 Windows 默认的灰色窗口图标，任务栏、开始菜单、“已安装的应用”列表都会显示 |
| 安装包 | MSI 版本号 1.0.2，安装包在 Releases 里下载 |
| 测试同步 | 单元测试里断言的界面文字同步改成中文，32 个测试全部通过 |

没有改的地方：AI 助手接口（MCP）给 AI 读的工具描述仍是英文；快照日志文件里写进去的文字仍是英文。

## 许可

本仓库沿用原项目的 MIT 许可，原作者的版权声明必须保留，见 [LICENSE](LICENSE)。

---

## 原项目 README（英文原文）

See what's eating your disk. A fast, WinDirStat-style disk usage analyzer for Windows, built with WinUI 3 and Win2D.

![Treemap view](docs/screenshot-treemap.png)

*Screenshots use demo data — your scan shows your own files.*

## Highlights

- **Fast parallel scanning** — raw `FindFirstFileEx` across all cores; a full 1M-file system drive scans in seconds (warm). Junction/symlink-safe (no double counting), long-path-safe, allocated-size aware (compression, sparse files, OneDrive placeholders).
- **Watch it build live** — the directory tree and the map populate *while* the scan runs.
- **Three visualizations** — classic cushion-shaded **treemap**, DaisyDisk-style **sunburst**, and a flame-graph **icicle** view. Folders are tinted by their dominant content; click, hover, and zoom stay in sync with the tree in every mode.
- **Colors that mean something** — nine semantic categories (apps, archives, pictures, documents, temp & logs, code, disk images, media, other) with a legend, a per-category filter, and a colorblind-validated palette.
- **Act on what you find** — right-click to open, reveal in Explorer, copy path, delete to Recycle Bin, delete permanently, or **compress to zip and delete the original**. The model re-aggregates instantly.
- **Cleanup candidates** — one checkbox filters to files that are plausibly safe to review for deletion: temp folders, caches, logs, recycle bin, `node_modules`. Conservative and explainable — no guessing about your documents.
- **What changed?** — every scan auto-saves a baseline; the tree grows a red/green **Change** column vs your previous scan, and one click opens a full diff report (top growers/shrinkers, then/change/now).
- **Size history** — one snapshot per day of use accumulates into a stacked-bar chart of your drive over time, per category.
- **Reports** — self-contained HTML (dark/light aware, print to PDF), snapshot files you can save and compare against later.
- **Stays current** — refresh a single folder from its context menu, or enable **Watch** to auto-refresh folders as files change on disk.

![Sunburst view](docs/screenshot-sunburst.png)

## Install

Grab the latest artifacts from [Actions](../../actions) (built on every push to `main`):

- **`DriveVisualizer-msi`** — traditional installer, self-contained (no runtimes needed). Recommended.
- **`DriveVisualizer-msix-unsigned`** — MSIX package for sideloading; requires signing or developer mode with a trusted cert.

## Build from source

Requirements: .NET 10 SDK, Windows 10 17763+.

```powershell
dotnet build DriveVisualizer.slnx        # build everything
dotnet test DriveVisualizer.Tests        # 27 unit tests
dotnet run --project DriveVisualizer.App # run (packaged, via winapp CLI)
```

To produce installers locally:

```powershell
# MSIX (unsigned)
dotnet build DriveVisualizer.App -c Release -p:Platform=x64 `
  -p:GenerateAppxPackageOnBuild=true -p:AppxPackageDir="$PWD\artifacts\msix\" `
  -p:UapAppxPackageBuildMode=SideloadOnly -p:AppxBundle=Never `
  -p:AppxPackageSigningEnabled=false -p:PublishTrimmed=false

# MSI (WiX 5)
dotnet publish DriveVisualizer.App -c Release -r win-x64 --self-contained `
  -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true `
  -p:PublishTrimmed=false -p:PublishReadyToRun=false -o artifacts\publish
dotnet tool install --global wix --version 5.0.2
wix build installer\Package.wxs -d "PublishDir=$PWD\artifacts\publish" -arch x64 -o artifacts\msi\DriveVisualizer.msi
```

## MCP server

`Settings → MCP server` starts an HTTP MCP server **inside** the app via `HttpListener`
(same embedded pattern as FindNeedle and BinaryExplorer). AI clients — Claude Code,
VS Code Copilot, anything MCP — get read-only tools wired straight to the engine:

| Tool | What it does |
|---|---|
| `scan_folder` | Scan any folder/drive: totals, categories, largest folders & files |
| `get_current_scan` | Instant summary of the scan open in the app window |
| `list_snapshot_targets` / `get_history` | Browse the saved snapshot history |
| `diff_snapshots` | What grew/shrank between any two snapshots, folder- and file-level |
| `drive_info` | Model, bus, partitions, S.M.A.R.T. health |
| `find_cleanup_candidates` | Largest temp/cache/log/node_modules items |

Copy-paste client configs (Claude Code, VS Code, curl) are in the Settings card.
Nothing can delete or modify files, and the server binds to `localhost` only — but it
has **no authentication**, so start it when you need it and stop it when you're done.

## Architecture

| Project | What it is |
|---|---|
| `DriveVisualizer.Core` | UI-free engine: parallel Win32 scanner, file classification, treemap/sunburst/icicle layout math, cleanup heuristics, snapshots & HTML report/history generation. Fully unit-testable. |
| `DriveVisualizer.App` | WinUI 3 app: MVVM (CommunityToolkit), Win2D rendering, shell integration (delete, Explorer, pickers). |
| `DriveVisualizer.Tests` | xUnit suite over Core. |
| `DriveVisualizer.Harness` | Console scanner benchmark. |
| `installer/` | WiX definition for the MSI. |

Design notes live in [PLAN.md](PLAN.md).

## License

[MIT](LICENSE)

## Links

- [github.com/guscatalano/DriveVisualizer](https://github.com/guscatalano/DriveVisualizer)
- [guscatalano.dev](https://guscatalano.dev)
