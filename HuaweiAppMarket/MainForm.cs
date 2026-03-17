using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HuaweiAppMarket;

public partial class MainForm : Form
{
    private float _scale = 1.0f;
    private int S(int px) => (int)Math.Round(px * _scale);

    // 控件
    private TextBox _appIdBox = null!;
    private Button _queryBtn = null!;
    private Button _cancelBtn = null!;
    private CheckBox _debugCheck = null!;
    private Button _exportBtn = null!;
    private Button _historyBtn = null!;
    private Button _themeBtn = null!;
    private Button _clearLogBtn = null!;
    private RichTextBox _resultBox = null!;
    private RichTextBox _debugBox = null!;
    private Panel _debugPanel = null!;
    private Panel _actionPanel = null!;
    private Button _copyBtn = null!;
    private Button _copyAllBtn = null!;
    private Button _openBtn = null!;
    private Label _statusLabel = null!;
    private ProgressBar _progressBar = null!;

    // 状态
    private string _downloadUrl = "";
    private AppInfo? _lastResult = null;
    private CancellationTokenSource? _cts;
    private readonly HuaweiApiService _api = new();
    private readonly List<HistoryEntry> _history = new();
    private readonly string _historyFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "HuaweiAppMarket", "history.json");

    private ToolTip _tooltip = null!;

    [DllImport("user32.dll")] private static extern int GetDpiForWindow(IntPtr hwnd);

    public MainForm() => InitializeComponent();

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int dpi = GetDpiForWindow(Handle);
        if (dpi <= 0) dpi = 96;
        _scale = dpi / 96f;
        AutoScaleMode = AutoScaleMode.None;
        
        // 初始化 ToolTip
        _tooltip = new ToolTip { AutoPopDelay = 5000, InitialDelay = 500 };
        
        LoadHistory();
        BuildUI();
        ApplyTheme();
        ThemeManager.ThemeChanged += (_, _) => Invoke(ApplyTheme);
    }

    private void BuildUI()
    {
        SuspendLayout();
        Text = "华为应用市场查询工具";
        // 窗口尺寸适应屏幕（屏幕1560x1040，200% DPI下逻辑是780x520）
        Size = new Size(S(720), S(520));
        MinimumSize = new Size(S(600), S(450));
        StartPosition = FormStartPosition.CenterScreen;
        Padding = new Padding(S(8));
        // 字体调大
        Font = new Font("Microsoft YaHei UI", 12f * _scale, GraphicsUnit.Pixel);
        
        // ===== 顶部标题 =====
        var topPanel = new Panel { Dock = DockStyle.Top, Height = S(44) };
        
        var titleLabel = new Label
        {
            Text = "📱 华为应用市场查询工具",
            Font = new Font("Microsoft YaHei UI", 14f * _scale, FontStyle.Bold, GraphicsUnit.Pixel),
            Location = new Point(S(0), S(10)),
            AutoSize = true
        };
        topPanel.Controls.Add(titleLabel);

        _themeBtn = new Button
        {
            Text = "🌙",
            Location = new Point(S(650), S(6)),
            Size = new Size(S(36), S(32)),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Emoji", 14f * _scale, GraphicsUnit.Pixel)
        };
        _tooltip.SetToolTip(_themeBtn, "点击切换深色/浅色模式");
        _themeBtn.FlatAppearance.BorderSize = 0;
        _themeBtn.Click += (_, _) => { ThemeManager.ToggleManual(); ApplyTheme(); };
        topPanel.Controls.Add(_themeBtn);
        Controls.Add(topPanel);

        // ===== 输入行：所有控件顶部对齐 =====
        var inputRow = new Panel { Dock = DockStyle.Top, Height = S(44) };
        
        // APP ID 标签
        var appIdLabel = new Label
        {
            Text = "APP ID:",
            Location = new Point(S(0), S(12)),
            Size = new Size(S(60), S(20)),
            Font = new Font("Microsoft YaHei UI", 11f * _scale, FontStyle.Bold, GraphicsUnit.Pixel)
        };
        inputRow.Controls.Add(appIdLabel);

        // 输入框 - Multiline 强制固定高度
        _appIdBox = new TextBox
        {
            Location = new Point(S(65), S(8)),
            Size = new Size(S(280), S(28)),
            Multiline = true,
            Font = new Font("Microsoft YaHei UI", 12f * _scale, GraphicsUnit.Pixel),
            BorderStyle = BorderStyle.FixedSingle
        };
        _appIdBox.KeyDown += (_, e) => { if (e.KeyCode == Keys.Return) StartQuery(); };
        inputRow.Controls.Add(_appIdBox);

        // 查询按钮 - 高度28
        _queryBtn = new Button
        {
            Text = "🔍 查询",
            Location = new Point(S(355), S(8)),
            Size = new Size(S(80), S(28)),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 11f * _scale, FontStyle.Bold, GraphicsUnit.Pixel),
            ForeColor = Color.White
        };
        _queryBtn.FlatAppearance.BorderSize = 0;
        _queryBtn.Click += (_, _) => StartQuery();
        _tooltip.SetToolTip(_queryBtn, "查询 APP 信息（或按 Enter）");
        inputRow.Controls.Add(_queryBtn);

        // 取消按钮 - 高度28
        _cancelBtn = new Button
        {
            Text = "取消",
            Location = new Point(S(440), S(8)),
            Size = new Size(S(60), S(28)),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 11f * _scale, GraphicsUnit.Pixel),
            Enabled = false
        };
        _cancelBtn.FlatAppearance.BorderColor = ThemeManager.BgCardBorder;
        _cancelBtn.Click += (_, _) => _cts?.Cancel();
        _tooltip.SetToolTip(_cancelBtn, "取消当前查询");
        inputRow.Controls.Add(_cancelBtn);

        // 调试模式 checkbox
        _debugCheck = new CheckBox
        {
            Text = "调试模式",
            Location = new Point(S(510), S(12)),
            Size = new Size(S(80), S(20)),
            Font = new Font("Microsoft YaHei UI", 10f * _scale, GraphicsUnit.Pixel)
        };
        _debugCheck.CheckedChanged += (_, _) => { _clearLogBtn.Visible = _debugCheck.Checked; _debugPanel.Visible = _debugCheck.Checked; };
        _tooltip.SetToolTip(_debugCheck, "显示/隐藏调试日志");
        inputRow.Controls.Add(_debugCheck);

        // 清空日志按钮
        _clearLogBtn = new Button
        {
            Text = "清空日志",
            Location = new Point(S(595), S(8)),
            Size = new Size(S(80), S(28)),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 10f * _scale, GraphicsUnit.Pixel),
            Visible = false
        };
        _clearLogBtn.FlatAppearance.BorderColor = ThemeManager.BgCardBorder;
        _clearLogBtn.Click += (_, _) => { _debugBox.Clear(); _debugBox.Text = "// 日志已清空\n"; };
        inputRow.Controls.Add(_clearLogBtn);

        // 导出和历史按钮 - 放到第二行
        var funcRow = new Panel { Dock = DockStyle.Top, Height = S(36) };
        
        _exportBtn = new Button
        {
            Text = "💾 导出结果",
            Location = new Point(S(0), S(4)),
            Size = new Size(S(95), S(28)),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 10f * _scale, GraphicsUnit.Pixel),
            Enabled = false
        };
        _exportBtn.FlatAppearance.BorderColor = ThemeManager.BgCardBorder;
        _exportBtn.Click += ExportResult;
        funcRow.Controls.Add(_exportBtn);

        _historyBtn = new Button
        {
            Text = "🕐 历史记录",
            Location = new Point(S(105), S(4)),
            Size = new Size(S(95), S(28)),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 10f * _scale, GraphicsUnit.Pixel)
        };
        _historyBtn.FlatAppearance.BorderColor = ThemeManager.BgCardBorder;
        _historyBtn.Click += ShowHistory;
        funcRow.Controls.Add(_historyBtn);
        
        Controls.Add(funcRow);

        Controls.Add(inputRow);

        // ===== 进度条 =====
        _progressBar = new ProgressBar
        {
            Dock = DockStyle.Top,
            Height = S(4),
            Style = ProgressBarStyle.Marquee,
            Visible = false,
            Margin = new Padding(0, 0, 0, S(8))
        };
        Controls.Add(_progressBar);

        // ===== 结果区域 - 用 Panel 不用 TableLayoutPanel =====
        var resultPanel = new Panel
        {
            Dock = DockStyle.Fill
        };

        // 结果文本框 - 随 Panel 大小自动调整
        _resultBox = new RichTextBox
        {
            Location = new Point(0, 0),
            Size = new Size(S(720), S(360)),
            Font = new Font("Consolas", 10f * _scale, GraphicsUnit.Pixel),
            ReadOnly = true,
            ScrollBars = RichTextBoxScrollBars.Both,
            WordWrap = true
        };
        _resultBox.Text = "请输入 APP ID 并点击查询按钮...\n\n💡 提示：APP ID 通常以 C 开头，例如 C10000000";
        resultPanel.Controls.Add(_resultBox);

        // 操作按钮行 - 紧贴结果框底部
        _actionPanel = new Panel
        {
            Location = new Point(0, S(360)),
            Size = new Size(S(720), S(44)),
            Visible = false
        };

        // 结果区域随窗口大小自动调整
        resultPanel.Resize += (_, _) =>
        {
            int actionH = _actionPanel.Visible ? S(44) : 0;
            _resultBox.Size = new Size(resultPanel.Width, resultPanel.Height - actionH);
            _actionPanel.Location = new Point(0, resultPanel.Height - S(44));
            _actionPanel.Width = resultPanel.Width;
        };

        _copyBtn = new Button
        {
            Text = "📋 复制链接",
            Size = new Size(S(110), S(32)),
            Location = new Point(0, S(6)),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 9f * _scale, GraphicsUnit.Pixel)
        };
        _copyBtn.FlatAppearance.BorderSize = 1;
        _copyBtn.Click += (_, _) => { if (!string.IsNullOrEmpty(_downloadUrl)) { Clipboard.SetText(_downloadUrl); ShowStatus("✅ 已复制到剪贴板", ThemeManager.SuccessColor); } };
        _actionPanel.Controls.Add(_copyBtn);

        _copyAllBtn = new Button
        {
            Text = "📄 复制全部",
            Size = new Size(S(110), S(32)),
            Location = new Point(S(118), S(6)),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 9f * _scale, GraphicsUnit.Pixel)
        };
        _copyAllBtn.FlatAppearance.BorderSize = 1;
        _copyAllBtn.Click += (_, _) => { if (_lastResult != null) { Clipboard.SetText(BuildExportText(false)); ShowStatus("✅ 已复制", ThemeManager.SuccessColor); } };
        _actionPanel.Controls.Add(_copyAllBtn);

        _openBtn = new Button
        {
            Text = "🌐 浏览器打开",
            Size = new Size(S(120), S(32)),
            Location = new Point(S(236), S(6)),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 9f * _scale, FontStyle.Bold, GraphicsUnit.Pixel),
            ForeColor = Color.White
        };
        _openBtn.FlatAppearance.BorderSize = 0;
        _openBtn.Click += (_, _) => { if (!string.IsNullOrEmpty(_downloadUrl)) Process.Start(new ProcessStartInfo(_downloadUrl) { UseShellExecute = true }); };
        _actionPanel.Controls.Add(_openBtn);

        resultPanel.Controls.Add(_actionPanel);
        Controls.Add(resultPanel);

        // ===== 调试面板 =====
        _debugPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = S(150),
            Visible = false,
            Margin = new Padding(0, S(8), 0, 0)
        };

        var dbgTitle = new Label
        {
            Text = "🐛 调试日志",
            Font = new Font("Microsoft YaHei UI", 9f * _scale, FontStyle.Bold, GraphicsUnit.Pixel),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, S(4))
        };
        _debugPanel.Controls.Add(dbgTitle);

        _debugBox = new RichTextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 9f * _scale, GraphicsUnit.Pixel),
            ReadOnly = true,
            ScrollBars = RichTextBoxScrollBars.Both
        };
        _debugBox.Text = "// 调试日志\n";
        _debugPanel.Controls.Add(_debugBox);
        Controls.Add(_debugPanel);

        // ===== 状态栏 =====
        var statusBar = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = S(26),
            Padding = new Padding(S(4), S(4), 0, 0)
        };

        _statusLabel = new Label
        {
            Text = "就绪",
            Font = new Font("Microsoft YaHei UI", 9f * _scale, GraphicsUnit.Pixel),
            AutoSize = true
        };
        statusBar.Controls.Add(_statusLabel);
        Controls.Add(statusBar);

        ResumeLayout();
    }

    private void ApplyTheme()
    {
        BackColor = ThemeManager.BgPage;
        _themeBtn.Text = ThemeManager.IsDark ? "☀️" : "🌙";
        
        _appIdBox.BackColor = ThemeManager.BgInput;
        _appIdBox.ForeColor = ThemeManager.TextPrimary;
        
        // 刷新结果颜色（如果有结果的话）
        if (_lastResult != null)
        {
            RefreshResultColors();
        }

        ApplyControls(this);
    }
    
    private void RefreshResultColors()
    {
        // 重新显示结果，应用当前主题颜色
        if (_lastResult == null) return;
        var info = _lastResult;
        _resultBox.Clear();
        var name = string.IsNullOrEmpty(info.Name) ? "未知应用" : info.Name;
        
        Append("🎯 ", ThemeManager.WarnColor, true);
        Append(name + "\n\n", ThemeManager.TextPrimary, true, 13f * _scale);
        Append("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n\n", ThemeManager.TextMuted);
        
        Append("📱 基本信息\n", ThemeManager.AccentPrimary, true);
        Row("应用名称", info.Name); Row("包名", info.Package);
        Row("版本", info.VersionName + " (" + info.VersionCode + ")");
        Row("开发者", info.Developer); Row("大小", info.SizeDesc);
        if (!string.IsNullOrEmpty(info.Category)) Row("分类", info.Category);
        if (!string.IsNullOrEmpty(info.UpdateTime)) Row("更新", info.UpdateTime);
        
        _resultBox.AppendText("\n");
        
        Append("📊 评分: ", ThemeManager.AccentSecondary, true);
        Append(string.IsNullOrEmpty(info.Score) ? "未获取" : info.Score, ThemeManager.SuccessColor);
        Append("   评论: ", ThemeManager.TextSecondary);
        Append(string.IsNullOrEmpty(info.CommentCount) ? "未获取" : info.CommentCount + "\n\n", ThemeManager.SuccessColor);
        
        Append("🔒 安全信息\n", Color.FromArgb(167, 139, 250), true);
        Row("SHA256", string.IsNullOrEmpty(info.Sha256) ? "未获取" : info.Sha256);
        Row("MD5", string.IsNullOrEmpty(info.Md5) ? "未获取" : info.Md5);
        
        _resultBox.AppendText("\n");
        
        Append("📝 简介\n", ThemeManager.SuccessColor, true);
        Append(string.IsNullOrEmpty(info.AppIntro) ? "未获取" : info.AppIntro + "\n\n", ThemeManager.TextSecondary);
        
        Append("🔗 下载链接\n", Color.FromArgb(251, 146, 60), true);
        if (!string.IsNullOrEmpty(info.DownloadUrl))
        {
            Append(info.DownloadUrl + "\n", Color.FromArgb(96, 165, 250));
            _downloadUrl = info.DownloadUrl; _actionPanel.Visible = true;
        }
        else
        {
            Append("未获取\n", ThemeManager.TextMuted);
        }
        
        Append("\n━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n", ThemeManager.TextMuted);
    }

    private void ApplyControls(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            if (c is RichTextBox rtb && rtb == _resultBox)
            {
                rtb.BackColor = ThemeManager.BgCard;
                rtb.ForeColor = ThemeManager.TextPrimary;
            }
            else if (c is RichTextBox)
            {
                c.BackColor = ThemeManager.IsDark ? Color.FromArgb(18, 18, 40) : Color.FromArgb(248, 248, 252);
                c.ForeColor = ThemeManager.TextSecondary;
            }
            else if (c is TextBox tb)
            {
                tb.BackColor = ThemeManager.BgInput;
                tb.ForeColor = ThemeManager.TextPrimary;
            }
            else if (c is Button btn)
            {
                if (btn == _queryBtn || btn == _openBtn)
                {
                    btn.BackColor = ThemeManager.AccentPrimary;
                    btn.ForeColor = Color.White;
                    btn.FlatAppearance.BorderColor = ThemeManager.AccentPrimary;
                }
                else if (btn != _themeBtn)
                {
                    btn.BackColor = ThemeManager.BgInput;
                    btn.ForeColor = ThemeManager.TextPrimary;
                    btn.FlatAppearance.BorderColor = ThemeManager.BgCardBorder;
                }
            }
            else if (c is CheckBox cb)
            {
                cb.ForeColor = ThemeManager.TextSecondary;
            }
            else if (c is Label lbl)
            {
                lbl.ForeColor = lbl.Font.Bold ? ThemeManager.TextPrimary : ThemeManager.TextSecondary;
            }
            
            if (c.HasChildren) ApplyControls(c);
        }
    }

    // ===== 业务逻辑 =====
    private void StartQuery()
    {
        var appId = _appIdBox.Text.Trim();
        if (string.IsNullOrEmpty(appId)) { ShowStatus("⚠️ 请输入 APP ID", ThemeManager.WarnColor); return; }
        
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        _downloadUrl = "";
        _lastResult = null;
        _actionPanel.Visible = false;
        _exportBtn.Enabled = false;
        _queryBtn.Enabled = false;
        _queryBtn.Text = "查询中...";
        _cancelBtn.Enabled = true;
        _progressBar.Visible = true;

        ShowStatus($"正在查询 {appId} ...", ThemeManager.TextSecondary);
        SetResult("⏳ 正在查询中，请稍候...", ThemeManager.TextMuted);

        var progress = new Progress<string>(msg => ShowStatus(msg, ThemeManager.TextSecondary));
        
        Task.Run(async () =>
        {
            try
            {
                var info = await _api.QueryAppAsync(appId, progress, _cts.Token);
                Invoke(() => ShowResult(info));
            }
            catch (OperationCanceledException)
            {
                Invoke(() => { ShowStatus("已取消", ThemeManager.TextMuted); ResetBtn(); SetResult("已取消查询。", ThemeManager.TextMuted); });
            }
            catch (Exception ex)
            {
                Invoke(() => { ShowError(ex.Message); AppendDebug("ERROR", ex.ToString(), ThemeManager.ErrorColor); });
            }
        }, _cts.Token);
    }

    private void ShowResult(AppInfo info)
    {
        _lastResult = info;
        _resultBox.Clear();
        
        var name = string.IsNullOrEmpty(info.Name) ? "未知应用" : info.Name;
        
        Append("🎯 ", ThemeManager.WarnColor, true);
        Append(name + "\n\n", ThemeManager.TextPrimary, true, 13f * _scale);
        Append("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n\n", ThemeManager.TextMuted);
        
        Append("📱 基本信息\n", ThemeManager.AccentPrimary, true);
        Row("应用名称", info.Name);
        Row("包名", info.Package);
        Row("版本", info.VersionName + " (" + info.VersionCode + ")");
        Row("开发者", info.Developer);
        Row("大小", info.SizeDesc);
        
        if (!string.IsNullOrEmpty(info.Category)) Row("分类", info.Category);
        if (!string.IsNullOrEmpty(info.UpdateTime)) Row("更新", info.UpdateTime);
        
        _resultBox.AppendText("\n");
        
        Append("📊 评分: ", ThemeManager.AccentSecondary, true);
        Append(string.IsNullOrEmpty(info.Score) ? "未获取" : info.Score, ThemeManager.SuccessColor);
        Append("   评论: ", ThemeManager.TextSecondary);
        Append(string.IsNullOrEmpty(info.CommentCount) ? "未获取" : info.CommentCount + "\n\n", ThemeManager.SuccessColor);
        
        Append("🔒 安全信息\n", Color.FromArgb(167, 139, 250), true);
        Row("SHA256", string.IsNullOrEmpty(info.Sha256) ? "未获取" : info.Sha256);
        Row("MD5", string.IsNullOrEmpty(info.Md5) ? "未获取" : info.Md5);
        
        _resultBox.AppendText("\n");
        
        Append("📝 简介\n", ThemeManager.SuccessColor, true);
        // 显示全部简介，不截断
        Append(string.IsNullOrEmpty(info.AppIntro) ? "未获取" : info.AppIntro + "\n\n", ThemeManager.TextSecondary);
        
        Append("🔗 下载链接\n", Color.FromArgb(251, 146, 60), true);
        if (!string.IsNullOrEmpty(info.DownloadUrl))
        {
            Append(info.DownloadUrl + "\n", Color.FromArgb(96, 165, 250));
            _downloadUrl = info.DownloadUrl;
            _actionPanel.Visible = true;
        }
        else
        {
            Append("未获取\n", ThemeManager.TextMuted);
        }
        
        Append("\n━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n", ThemeManager.TextMuted);
        
        // 添加到历史并持久化
        string currAppId = info.AppId;
        _history.RemoveAll(h => h.AppId == currAppId);
        _history.Insert(0, new HistoryEntry { AppId = currAppId, AppName = name, QueryTime = DateTime.Now });
        if (_history.Count > 50) _history.RemoveAt(_history.Count - 1);
        SaveHistory();
        
        _exportBtn.Enabled = true;
        ResetBtn();
        ShowStatus("✅ 查询完成", ThemeManager.SuccessColor);
        AppendDebug("SUCCESS", "查询成功: " + name, ThemeManager.SuccessColor);
    }

    private void ShowError(string msg)
    {
        _resultBox.Clear();
        Append("❌ 查询失败\n\n", ThemeManager.ErrorColor, true, 13f * _scale);
        Append(msg + "\n\n", ThemeManager.TextPrimary);
        Append("💡 请检查 APP ID 是否正确，或开启调试模式查看详情。", ThemeManager.TextMuted);
        
        ResetBtn();
        ShowStatus("❌ 查询失败", ThemeManager.ErrorColor);
    }

    private void ResetBtn()
    {
        _queryBtn.Enabled = true;
        _queryBtn.Text = "🔍 查询";
        _cancelBtn.Enabled = false;
        _progressBar.Visible = false;
    }

    private void ShowStatus(string text, Color color)
    {
        if (InvokeRequired) { Invoke(() => ShowStatus(text, color)); return; }
        _statusLabel.Text = text;
        _statusLabel.ForeColor = color;
    }

    private void ExportResult(object? sender, EventArgs e)
    {
        if (_lastResult == null) return;
        
        using var dlg = new SaveFileDialog
        {
            Title = "导出查询结果",
            Filter = "文本文件 (*.txt)|*.txt|JSON文件 (*.json)|*.json",
            FileName = $"HuaweiApp_{_lastResult.AppId}_{DateTime.Now:yyyyMMdd_HHmmss}",
            DefaultExt = "txt"
        };
        
        if (dlg.ShowDialog() != DialogResult.OK) return;
        
        try
        {
            string content = dlg.FilterIndex == 2
                ? Newtonsoft.Json.JsonConvert.SerializeObject(_lastResult, Newtonsoft.Json.Formatting.Indented)
                : BuildExportText(false);
            
            File.WriteAllText(dlg.FileName, content, Encoding.UTF8);
            ShowStatus("✅ 已导出: " + Path.GetFileName(dlg.FileName), ThemeManager.SuccessColor);
        }
        catch (Exception ex)
        {
            MessageBox.Show("导出失败: " + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private string BuildExportText(bool json)
    {
        var r = _lastResult!;
        var sb = new StringBuilder();
        sb.AppendLine("========== 华为应用市场查询结果 ==========");
        sb.AppendLine($"查询时间: {r.QueryTime:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"APP ID: {r.AppId}");
        sb.AppendLine();
        sb.AppendLine($"应用名称: {r.Name}");
        sb.AppendLine($"包名: {r.Package}");
        sb.AppendLine($"版本: {r.VersionName} ({r.VersionCode})");
        sb.AppendLine($"开发者: {r.Developer}");
        sb.AppendLine($"大小: {r.SizeDesc}");
        if (!string.IsNullOrEmpty(r.Category)) sb.AppendLine($"分类: {r.Category}");
        if (!string.IsNullOrEmpty(r.UpdateTime)) sb.AppendLine($"更新时间: {r.UpdateTime}");
        sb.AppendLine();
        sb.AppendLine($"评分: {r.Score}");
        sb.AppendLine($"评论数: {r.CommentCount}");
        sb.AppendLine();
        sb.AppendLine($"SHA256: {r.Sha256}");
        sb.AppendLine($"MD5: {r.Md5}");
        sb.AppendLine();
        sb.AppendLine($"下载链接: {r.DownloadUrl}");
        sb.AppendLine();
        sb.AppendLine("应用简介:");
        sb.AppendLine(r.AppIntro);
        sb.AppendLine("==========================================");
        return sb.ToString();
    }

    private void ShowHistory(object? sender, EventArgs e)
    {
        if (_history.Count == 0)
        {
            MessageBox.Show("暂无历史记录。", "历史记录", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        
        using var form = new Form
        {
            Text = "查询历史",
            Size = new Size(S(450), S(350)),
            StartPosition = FormStartPosition.CenterParent,
            AutoScaleMode = AutoScaleMode.None
        };
        
        var list = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft YaHei UI", 10f * _scale, GraphicsUnit.Pixel)
        };
        foreach (var h in _history) list.Items.Add(h);
        form.Controls.Add(list);
        
        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = S(44),
            FlowDirection = FlowDirection.RightToLeft
        };
        
        var useBtn = new Button
        {
            Text = "使用此ID查询",
            Size = new Size(S(120), S(32)),
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(S(8), 0, 0, 0)
        };
        useBtn.Click += (_, _) =>
        {
            if (list.SelectedItem is HistoryEntry h)
            {
                _appIdBox.Text = h.AppId;
                form.Close();
                StartQuery();
            }
        };
        btnPanel.Controls.Add(useBtn);
        
        var clearBtn = new Button
        {
            Text = "清空历史",
            Size = new Size(S(90), S(32)),
            FlatStyle = FlatStyle.Flat
        };
        clearBtn.Click += (_, _) => { _history.Clear(); SaveHistory(); form.Close(); };
        btnPanel.Controls.Add(clearBtn);
        
        form.Controls.Add(btnPanel);
        form.ShowDialog(this);
    }

    private void Append(string text, Color color, bool bold = false, float size = 0f)
    {
        _resultBox.SelectionStart = _resultBox.TextLength;
        _resultBox.SelectionLength = 0;
        _resultBox.SelectionColor = color;
        var f = _resultBox.Font;
        _resultBox.SelectionFont = new Font(f.FontFamily, size > 0 ? size : f.Size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        _resultBox.AppendText(text);
    }

    private void Row(string label, string value)
    {
        Append($"  {label}: ", ThemeManager.TextSecondary);
        Append(string.IsNullOrEmpty(value) ? "未获取" : value + "\n", ThemeManager.TextPrimary);
    }

    private void SetResult(string text, Color color)
    {
        _resultBox.Clear();
        _resultBox.BackColor = ThemeManager.BgCard;
        _resultBox.ForeColor = ThemeManager.TextPrimary;
        Append(text, color);
    }

    private void AppendDebug(string level, string msg, Color color)
    {
        if (!_debugCheck.Checked) return;
        var ts = DateTime.Now.ToString("HH:mm:ss.fff");
        _debugBox.SelectionStart = _debugBox.TextLength;
        _debugBox.SelectionLength = 0;
        _debugBox.SelectionColor = color;
        _debugBox.AppendText($"[{ts}] [{level,-7}] {msg}\n");
        _debugBox.ScrollToCaret();
    }

    // ===== 历史持久化 =====
    private void LoadHistory()
    {
        try
        {
            if (!File.Exists(_historyFile)) return;
            var json = File.ReadAllText(_historyFile, Encoding.UTF8);
            var list = Newtonsoft.Json.JsonConvert.DeserializeObject<List<HistoryEntry>>(json);
            if (list != null)
            {
                _history.Clear();
                _history.AddRange(list);
            }
        }
        catch { /* 读取失败忽略 */ }
    }

    private void SaveHistory()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_historyFile)!);
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(_history, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(_historyFile, json, Encoding.UTF8);
        }
        catch { /* 保存失败忽略 */ }
    }
}
