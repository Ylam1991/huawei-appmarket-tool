namespace HuaweiAppMarket;

/// <summary>
/// 华为应用市场 App 信息数据模型
/// </summary>
public class AppInfo
{
    public string AppId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Package { get; set; } = "";
    public string VersionName { get; set; } = "";
    public string VersionCode { get; set; } = "";
    public string Developer { get; set; } = "";
    public string SizeDesc { get; set; } = "";
    public string DownloadUrl { get; set; } = "";
    public string Score { get; set; } = "";
    public string CommentCount { get; set; } = "";
    public string AppIntro { get; set; } = "";
    public string MinAge { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public string Md5 { get; set; } = "";
    public string IconUrl { get; set; } = "";
    public string UpdateTime { get; set; } = "";
    public string Category { get; set; } = "";

    /// <summary>查询时间戳</summary>
    public DateTime QueryTime { get; set; } = DateTime.Now;
}

/// <summary>
/// 历史查询记录条目
/// </summary>
public class HistoryEntry
{
    public string AppId { get; set; } = "";
    public string AppName { get; set; } = "";
    public DateTime QueryTime { get; set; }

    public override string ToString() => $"{AppId}  {AppName}  ({QueryTime:MM-dd HH:mm})";
}
