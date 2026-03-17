using System;
using System.Drawing;
using Microsoft.Win32;

namespace HuaweiAppMarket;

/// <summary>
/// 主题管理器 — 跟随系统深色/浅色模式，并提供统一色彩令牌
/// </summary>
public static class ThemeManager
{
    // ── 事件 ──────────────────────────────────────────────────────────
    public static event EventHandler? ThemeChanged;

    // ── 当前主题 ──────────────────────────────────────────────────────
    public static bool IsDark { get; private set; } = DetectSystemDark();

    // ── 色彩令牌（根据主题动态切换）──────────────────────────────────
    public static Color BgPage        => IsDark ? Color.FromArgb(15,  15,  35)  : Color.FromArgb(245, 245, 250);
    public static Color BgCard        => IsDark ? Color.FromArgb(26,  27,  58)  : Color.FromArgb(255, 255, 255);
    public static Color BgCardBorder  => IsDark ? Color.FromArgb(55,  56, 100)  : Color.FromArgb(210, 210, 230);
    public static Color BgInput       => IsDark ? Color.FromArgb(36,  37,  70)  : Color.FromArgb(235, 235, 245);
    public static Color TextPrimary   => IsDark ? Color.FromArgb(240, 240, 255) : Color.FromArgb(20,  20,  50);
    public static Color TextSecondary => IsDark ? Color.FromArgb(148, 148, 190) : Color.FromArgb(90,  90, 130);
    public static Color TextMuted     => IsDark ? Color.FromArgb(90,  90, 130)  : Color.FromArgb(160, 160, 190);
    public static Color TextPlaceholder => IsDark ? Color.FromArgb(70, 70, 110) : Color.FromArgb(170, 170, 200);

    // 强调色（深浅模式共用，但深色稍亮）
    public static Color AccentPrimary   => IsDark ? Color.FromArgb(99,  102, 241) : Color.FromArgb(79,  70, 229);
    public static Color AccentSecondary => IsDark ? Color.FromArgb(139, 92,  246) : Color.FromArgb(109, 40, 217);
    public static Color AccentHover     => IsDark ? Color.FromArgb(79,  70,  229) : Color.FromArgb(55,  48, 163);

    public static Color SuccessColor => Color.FromArgb(52,  211, 153);
    public static Color ErrorColor   => Color.FromArgb(248, 113, 113);
    public static Color WarnColor    => Color.FromArgb(251, 191,  36);

    // ── 初始化（监听系统主题变化）────────────────────────────────────
    public static void Initialize()
    {
        IsDark = DetectSystemDark();
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    public static void Dispose()
    {
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
    }

    /// <summary>
    /// 手动切换主题（覆盖系统检测）
    /// </summary>
    public static void ToggleManual()
    {
        IsDark = !IsDark;
        ThemeChanged?.Invoke(null, EventArgs.Empty);
    }

    private static void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.General)
        {
            var newDark = DetectSystemDark();
            if (newDark != IsDark)
            {
                IsDark = newDark;
                ThemeChanged?.Invoke(null, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// 读取注册表判断系统是否为深色模式
    /// </summary>
    private static bool DetectSystemDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var val = key?.GetValue("AppsUseLightTheme");
            if (val is int i) return i == 0; // 0 = dark, 1 = light
        }
        catch { /* 读取失败默认深色 */ }
        return true;
    }
}
