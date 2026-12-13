using System.Globalization;
using System.Net;
using System.Text;

namespace DriveVisualizer.Core.Snapshots;

/// <summary>
/// Renders daily history snapshots as a self-contained HTML page: stacked bars
/// (one per day, split by category) plus a per-day table. Same light/dark CSS
/// treatment as the scan report; SVG only, no external assets.
/// </summary>
public static class HistoryChart
{
    private static readonly string[] CategoryHexLight =
        ["#2a78d6", "#eb6834", "#1baf7a", "#eda100", "#e87ba4", "#008300", "#4a3aa7", "#e34948", "#6b6b68"];
    private static readonly string[] CategoryHexDark =
        ["#3987e5", "#d95926", "#199e70", "#c98500", "#d55181", "#008300", "#9085e9", "#e66767", "#6b6b68"];

    public static string BuildHtml(IReadOnlyList<ScanSnapshot> history)
    {
        var ordered = history.OrderBy(s => s.TimestampUtc).ToList();
        string target = ordered.Count > 0 ? ordered[^1].Target : "";
        var sb = new StringBuilder(32 * 1024);

        var catVarsLight = string.Join(" ", CategoryHexLight.Select((h, i) => $"--cat{i}: {h};"));
        var catVarsDark = string.Join(" ", CategoryHexDark.Select((h, i) => $"--cat{i}: {h};"));

        sb.Append($$"""
            <!doctype html>
            <html lang="zh-CN"><head><meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>大小历史 — {{WebUtility.HtmlEncode(target)}}</title>
            <style>
              :root {
                color-scheme: light dark;
                --page: #f9f9f7; --surface: #fcfcfb; --ink: #0b0b0b; --ink2: #52514e;
                --grid: #e1e0d9; --border: rgba(11,11,11,.10);
                --pos: #b91c1c; --neg: #006300;
                {{catVarsLight}}
              }
              @media (prefers-color-scheme: dark) {
                :root {
                  --page: #0d0d0d; --surface: #1a1a19; --ink: #ffffff; --ink2: #c3c2b7;
                  --grid: #2c2c2a; --border: rgba(255,255,255,.10);
                  --pos: #e66767; --neg: #0ca30c;
                  {{catVarsDark}}
                }
              }
              body { font: 14px/1.5 system-ui, "Segoe UI", sans-serif; color: var(--ink); background: var(--page); margin: 0; }
              .page { max-width: 980px; margin: 0 auto; padding: 32px 24px 64px; }
              h1 { font-size: 22px; margin: 0 0 4px; }
              .muted { color: var(--ink2); }
              .card { background: var(--surface); border: 1px solid var(--border); border-radius: 8px; padding: 16px; margin-top: 16px; overflow-x: auto; }
              .legend { display: flex; gap: 14px; flex-wrap: wrap; margin: 8px 0 4px; font-size: 12px; color: var(--ink2); }
              .legend i { display: inline-block; width: 10px; height: 10px; border-radius: 2px; margin-right: 5px; }
              table { border-collapse: collapse; width: 100%; background: var(--surface); border: 1px solid var(--border); }
              th, td { text-align: right; padding: 6px 10px; border-top: 1px solid var(--grid); font-variant-numeric: tabular-nums; font-size: 13px; }
              th:first-child, td:first-child { text-align: left; }
              thead th { border-top: none; font-size: 12px; color: var(--ink2); }
              .pos { color: var(--pos); } .neg { color: var(--neg); }
              @media print { body { background: #fff; color: #0b0b0b; } }
            </style></head><body><div class="page">
            """);

        sb.Append($"<h1>大小历史</h1><div class=\"muted\">{WebUtility.HtmlEncode(target)} — 共 {ordered.Count} 份快照</div>");

        AppendChart(sb, ordered);
        AppendLegend(sb, ordered);
        AppendTable(sb, ordered);
        AppendDriveHealth(sb, ordered);
        AppendCategoryBreakdown(sb, ordered);
        AppendDailyChanges(sb, ordered);

        sb.Append("<p class=\"muted\" style=\"margin-top:24px;font-size:12px\">快照的频率和保留时长在“设置”里改；只要在扫描（或后台任务在跑），数据就会不断累积。</p>");
        sb.Append("</div></body></html>");
        return sb.ToString();
    }

    private static void AppendChart(StringBuilder sb, List<ScanSnapshot> ordered)
    {
        const float plotW = 900f, plotH = 280f, padL = 70f, padB = 30f, padT = 10f;
        float svgW = plotW + padL + 10, svgH = plotH + padB + padT;
        long max = Math.Max(1, ordered.Max(s => s.TotalAllocated));

        sb.Append($"<div class=\"card\"><svg width=\"{svgW}\" height=\"{svgH}\" viewBox=\"0 0 {svgW} {svgH}\" role=\"img\" aria-label=\"每天的总大小，按类别堆叠\">");

        // Horizontal gridlines + byte labels.
        for (int g = 0; g <= 4; g++)
        {
            float y = padT + plotH * g / 4f;
            long value = (long)(max * (4 - g) / 4.0);
            sb.Append($"<line x1=\"{padL}\" y1=\"{F(y)}\" x2=\"{F(padL + plotW)}\" y2=\"{F(y)}\" stroke=\"var(--grid)\" stroke-width=\"1\"/>");
            sb.Append($"<text x=\"{F(padL - 6)}\" y=\"{F(y + 4)}\" text-anchor=\"end\" font-size=\"11\" fill=\"var(--ink2)\">{ByteFormatter.Format(value)}</text>");
        }

        float step = plotW / ordered.Count;
        float barW = Math.Min(46f, step * 0.7f);
        int labelEvery = Math.Max(1, ordered.Count / 10);
        string labelFormat = LabelFormat(ordered);

        for (int i = 0; i < ordered.Count; i++)
        {
            var snap = ordered[i];
            float x = padL + step * i + (step - barW) / 2f;
            float yCursor = padT + plotH;
            string day = snap.TimestampUtc.ToLocalTime().ToString(labelFormat, CultureInfo.InvariantCulture);

            for (int c = 0; c < snap.CategoryBytes.Length && c < CategoryHexDark.Length; c++)
            {
                long bytes = snap.CategoryBytes[c];
                if (bytes <= 0)
                    continue;
                float h = (float)(plotH * bytes / (double)max);
                yCursor -= h;
                sb.Append($"<rect x=\"{F(x)}\" y=\"{F(yCursor)}\" width=\"{F(barW)}\" height=\"{F(Math.Max(0.5f, h - 0.5f))}\" fill=\"var(--cat{c})\">" +
                          $"<title>{day}: {WebUtility.HtmlEncode(FileClassification.DisplayNames[c])} — {ByteFormatter.Format(bytes)}</title></rect>");
            }

            if (i % labelEvery == 0 || i == ordered.Count - 1)
                sb.Append($"<text x=\"{F(x + barW / 2)}\" y=\"{F(padT + plotH + 16)}\" text-anchor=\"middle\" font-size=\"11\" fill=\"var(--ink2)\">{day}</text>");
        }

        sb.Append("</svg></div>");
    }

    private static void AppendLegend(StringBuilder sb, List<ScanSnapshot> ordered)
    {
        var used = new bool[FileClassification.CategoryCount];
        foreach (var s in ordered)
            for (int c = 0; c < s.CategoryBytes.Length && c < used.Length; c++)
                used[c] |= s.CategoryBytes[c] > 0;

        sb.Append("<div class=\"legend\">");
        for (int c = 0; c < used.Length; c++)
            if (used[c])
                sb.Append($"<span><i style=\"background:var(--cat{c})\"></i>{WebUtility.HtmlEncode(FileClassification.DisplayNames[c])}</span>");
        sb.Append("</div>");
    }

    /// <summary>Axis/heading label format: include the time when snapshots share a calendar day.</summary>
    private static string LabelFormat(List<ScanSnapshot> ordered) =>
        ordered.Select(s => s.TimestampUtc.ToLocalTime().Date).Distinct().Count() < ordered.Count
            ? "M/d HH:mm"
            : "M/d";

    private static void AppendTable(StringBuilder sb, List<ScanSnapshot> ordered)
    {
        sb.Append("<h2 style=\"font-size:16px;margin:24px 0 8px\">每份快照</h2><table><thead><tr><th>时间</th><th>总大小</th><th>变化</th><th>文件数</th></tr></thead><tbody>");
        for (int i = 0; i < ordered.Count; i++)
        {
            var snap = ordered[i];
            long delta = i > 0 ? snap.TotalAllocated - ordered[i - 1].TotalAllocated : 0;
            string deltaText = i == 0 ? "—" : delta == 0 ? "0"
                : (delta > 0 ? "+" : "−") + ByteFormatter.Format(Math.Abs(delta));
            sb.Append($"<tr><td>{snap.TimestampUtc.ToLocalTime():yyyy-MM-dd HH:mm}</td>" +
                      $"<td>{ByteFormatter.Format(snap.TotalAllocated)}</td>" +
                      $"<td>{deltaText}</td>" +
                      $"<td>{snap.TotalFiles:N0}</td></tr>");
        }
        sb.Append("</tbody></table>");
    }

    /// <summary>
    /// Free space, temperature, wear, and lifetime writes per snapshot — the
    /// slow-moving numbers that only mean something as a series.
    /// </summary>
    private static void AppendDriveHealth(StringBuilder sb, List<ScanSnapshot> ordered)
    {
        var withHealth = ordered.Where(s => s.DriveHealth is not null).ToList();
        if (withHealth.Count == 0)
            return;

        var latest = withHealth[^1].DriveHealth!;
        string disk = latest.Model is null
            ? ""
            : $" — {WebUtility.HtmlEncode(latest.Model)}" +
              (latest.MediaType is null ? "" : $" ({WebUtility.HtmlEncode(latest.MediaType)}{(latest.BusType is null ? "" : $", {WebUtility.HtmlEncode(latest.BusType)}")})");
        bool anySmart = withHealth.Any(s => s.DriveHealth!.TemperatureC is not null || s.DriveHealth!.WearPercent is not null);

        sb.Append($"<h2 style=\"font-size:16px;margin:24px 0 8px\">硬盘健康状况{disk}</h2>");
        sb.Append("<table><thead><tr><th>时间</th><th>可用空间</th>");
        if (anySmart)
            sb.Append("<th>温度</th><th>磨损</th><th>累计写入</th>");
        sb.Append("<th>状态</th></tr></thead><tbody>");

        string rowFormat = LabelFormat(ordered) == "M/d" ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm";
        for (int i = 0; i < withHealth.Count; i++)
        {
            var snap = withHealth[i];
            var h = snap.DriveHealth!;
            double freePct = h.VolumeTotalBytes > 0 ? 100.0 * h.VolumeFreeBytes / h.VolumeTotalBytes : 0;
            long freeDelta = i > 0 ? h.VolumeFreeBytes - withHealth[i - 1].DriveHealth!.VolumeFreeBytes : 0;
            string freeDeltaHtml = i == 0 || freeDelta == 0
                ? ""
                // For free space, shrinking is the bad direction — reuse pos (bad) / neg (good).
                : $"<br><span class=\"{(freeDelta < 0 ? "pos" : "neg")}\" style=\"font-size:11px\">{(freeDelta > 0 ? "+" : "−")}{ByteFormatter.Format(Math.Abs(freeDelta))}</span>";

            string status = h.CriticalWarning is not null
                ? $"⚠ {WebUtility.HtmlEncode(h.CriticalWarning)}"
                : h.Health ?? "—";

            sb.Append($"<tr><td>{snap.TimestampUtc.ToLocalTime().ToString(rowFormat)}</td>" +
                      $"<td>{ByteFormatter.Format(h.VolumeFreeBytes)} ({freePct:F0}%){freeDeltaHtml}</td>");
            if (anySmart)
                sb.Append($"<td>{(h.TemperatureC is { } t ? $"{t} °C" : "—")}</td>" +
                          $"<td>{(h.WearPercent is { } w ? $"{w}%" : "—")}</td>" +
                          $"<td>{(h.DataWrittenBytes is { } dw ? ByteFormatter.Format(dw) : "—")}</td>");
            sb.Append($"<td>{status}</td></tr>");
        }
        sb.Append("</tbody></table>");
    }

    /// <summary>Rows = days, columns = categories in use — the per-day composition.</summary>
    private static void AppendCategoryBreakdown(StringBuilder sb, List<ScanSnapshot> ordered)
    {
        var used = new bool[FileClassification.CategoryCount];
        foreach (var s in ordered)
            for (int c = 0; c < s.CategoryBytes.Length && c < used.Length; c++)
                used[c] |= s.CategoryBytes[c] > 0;

        sb.Append("<h2 style=\"font-size:16px;margin:24px 0 8px\">按类别（每份快照）</h2><table><thead><tr><th>时间</th>");
        for (int c = 0; c < used.Length; c++)
            if (used[c])
                sb.Append($"<th><span class=\"swatch\" style=\"display:inline-block;width:9px;height:9px;border-radius:2px;background:var(--cat{c});margin-right:4px\"></span>{WebUtility.HtmlEncode(FileClassification.DisplayNames[c])}</th>");
        sb.Append("</tr></thead><tbody>");

        string rowFormat = LabelFormat(ordered) == "M/d" ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm";
        for (int i = 0; i < ordered.Count; i++)
        {
            var snap = ordered[i];
            sb.Append($"<tr><td>{snap.TimestampUtc.ToLocalTime().ToString(rowFormat)}</td>");
            for (int c = 0; c < used.Length; c++)
            {
                if (!used[c])
                    continue;
                long bytes = c < snap.CategoryBytes.Length ? snap.CategoryBytes[c] : 0;
                long prev = i > 0 && c < ordered[i - 1].CategoryBytes.Length ? ordered[i - 1].CategoryBytes[c] : bytes;
                long delta = bytes - prev;
                string deltaHtml = i == 0 || delta == 0
                    ? ""
                    : $"<br><span class=\"{(delta > 0 ? "pos" : "neg")}\" style=\"font-size:11px\">{(delta > 0 ? "+" : "−")}{ByteFormatter.Format(Math.Abs(delta))}</span>";
                sb.Append($"<td>{ByteFormatter.Format(bytes)}{deltaHtml}</td>");
            }
            sb.Append("</tr>");
        }
        sb.Append("</tbody></table>");
    }

    /// <summary>For each consecutive day pair, the folders that moved the most.</summary>
    private static void AppendDailyChanges(StringBuilder sb, List<ScanSnapshot> ordered)
    {
        const int maxTransitions = 14;
        int start = Math.Max(1, ordered.Count - maxTransitions);
        if (ordered.Count < 2)
            return;

        sb.Append("<h2 style=\"font-size:16px;margin:24px 0 8px\">快照之间发生了什么变化</h2>");
        string headingFormat = LabelFormat(ordered) == "M/d" ? "M月d日" : "M月d日 HH:mm";

        for (int i = start; i < ordered.Count; i++)
        {
            var before = ordered[i - 1];
            var after = ordered[i];
            long totalDelta = after.TotalAllocated - before.TotalAllocated;

            string totalText = totalDelta == 0 ? "总体没有变化"
                : $"<span class=\"{(totalDelta > 0 ? "pos" : "neg")}\">{(totalDelta > 0 ? "+" : "−")}{ByteFormatter.Format(Math.Abs(totalDelta))}</span>";
            sb.Append($"<h3 style=\"font-size:13px;margin:16px 0 4px\" class=\"muted\">{before.TimestampUtc.ToLocalTime().ToString(headingFormat, CultureInfo.InvariantCulture)} → {after.TimestampUtc.ToLocalTime().ToString(headingFormat, CultureInfo.InvariantCulture)} · {totalText}</h3>");

            var movers = ComputeDirMovers(before, after, 6);
            var fileMovers = ComputeFileMovers(before, after, 6);

            if (movers.Count == 0 && fileMovers.Count == 0)
            {
                sb.Append("<div class=\"muted\" style=\"font-size:12px\">没有记录到变化。</div>");
                continue;
            }
            sb.Append("<table><tbody>");
            foreach (var (path, deltaBytes) in movers)
                sb.Append($"<tr><td style=\"text-align:left;word-break:break-all\">📁 {WebUtility.HtmlEncode(path)}</td>" +
                          $"<td style=\"white-space:nowrap\" class=\"{(deltaBytes > 0 ? "pos" : "neg")}\">{(deltaBytes > 0 ? "+" : "−")}{ByteFormatter.Format(Math.Abs(deltaBytes))}</td></tr>");
            foreach (var (path, deltaBytes) in fileMovers)
                sb.Append($"<tr><td style=\"text-align:left;word-break:break-all\">📄 {WebUtility.HtmlEncode(path)}</td>" +
                          $"<td style=\"white-space:nowrap\" class=\"{(deltaBytes > 0 ? "pos" : "neg")}\">{(deltaBytes > 0 ? "+" : "−")}{ByteFormatter.Format(Math.Abs(deltaBytes))}</td></tr>");
            sb.Append("</tbody></table>");
        }
        sb.Append("<div class=\"muted\" style=\"font-size:12px;margin-top:6px\">📄 文件变化只在每次快照里最大的那批文件中跟踪；标为“已删除”的文件，也可能只是变小到跌出这批名单。</div>");
    }

    /// <summary>Biggest folder-size changes between two snapshots; removed folders count fully negative.</summary>
    public static List<(string Path, long Delta)> ComputeDirMovers(ScanSnapshot before, ScanSnapshot after, int take)
    {
        var beforePaths = before.BuildDirectoryPaths();
        var beforeByPath = new Dictionary<string, long>(before.Directories.Count, StringComparer.OrdinalIgnoreCase);
        for (int d = 0; d < before.Directories.Count; d++)
            beforeByPath[beforePaths[d]] = before.Directories[d].AllocatedSize;

        var afterPaths = after.BuildDirectoryPaths();
        var deltas = new List<(string Path, long Delta)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int d = 0; d < after.Directories.Count; d++)
        {
            seen.Add(afterPaths[d]);
            long deltaBytes = after.Directories[d].AllocatedSize -
                (beforeByPath.TryGetValue(afterPaths[d], out long b) ? b : 0);
            if (deltaBytes != 0)
                deltas.Add((afterPaths[d], deltaBytes));
        }
        for (int d = 0; d < before.Directories.Count; d++)
            if (!seen.Contains(beforePaths[d]) && before.Directories[d].AllocatedSize > 0)
                deltas.Add((beforePaths[d] + "  （已删除）", -before.Directories[d].AllocatedSize));

        return deltas.OrderByDescending(x => Math.Abs(x.Delta)).Take(take).ToList();
    }

    /// <summary>Biggest individual file changes between two snapshots' top-file lists.</summary>
    public static List<(string Path, long Delta)> ComputeFileMovers(ScanSnapshot before, ScanSnapshot after, int take)
    {
        var beforeFiles = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in before.TopFiles)
            beforeFiles[f.Path] = f.AllocatedSize;

        var deltas = new List<(string Path, long Delta)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in after.TopFiles)
        {
            seen.Add(f.Path);
            long delta = f.AllocatedSize - (beforeFiles.TryGetValue(f.Path, out long b) ? b : 0);
            if (delta != 0)
                deltas.Add((f.Path, delta));
        }
        foreach (var f in before.TopFiles)
            if (!seen.Contains(f.Path))
                deltas.Add((f.Path + "  （已删除）", -f.AllocatedSize));

        return deltas.OrderByDescending(x => Math.Abs(x.Delta)).Take(take).ToList();
    }

    private static string F(float v) => v.ToString("F1", CultureInfo.InvariantCulture);
}
