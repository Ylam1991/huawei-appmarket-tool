# 华为应用市场查询工具 — 开发手册

> 版本：v1.1.0 | 框架：.NET 9 / WinForms | 语言：C# 12

---

## 目录

1. [项目概述](#1-项目概述)
2. [技术栈](#2-技术栈)
3. [目录结构](#3-目录结构)
4. [架构设计](#4-架构设计)
5. [核心模块说明](#5-核心模块说明)
6. [UI 设计规范](#6-ui-设计规范)
7. [主题系统](#7-主题系统)
8. [历史记录持久化](#8-历史记录持久化)
9. [API 接口说明](#9-api-接口说明)
10. [构建与发布](#10-构建与发布)
11. [扩展指南](#11-扩展指南)
12. [常见问题](#12-常见问题)

---

## 1. 项目概述

本工具是对原 Python/CustomTkinter 版本的完整 C# 重构，功能完全对等并在以下方面进行了增强：

| 维度 | Python 版 | C# 版 (v1.1.0) |
|------|-----------|-----------------|
| 运行时 | 需要 Python 环境 | 单文件 EXE，无需安装 |
| UI 框架 | CustomTkinter | WinForms + 自定义控件 |
| 配色 | 系统主题 | 深色/浅色双主题 |
| 异步 | threading | async/await + CancellationToken |
| JSON 解析 | json 标准库 | Newtonsoft.Json |
| 历史记录 | 内存存储 | 持久化到本地文件 |
| 高分屏 | 未支持 | 完美支持 200% DPI |

---

## 2. 技术栈

| 组件 | 版本 | 用途 |
|------|------|------|
| .NET | 9.0 | 运行时 |
| Windows Forms | 内置 | UI 框架 |
| Newtonsoft.Json | 13.0.3 | JSON 解析 |
| HttpClient | 内置 | HTTP 请求 |

---

## 3. 目录结构

```
HuaweiAppMarket/
├── HuaweiAppMarket/          # 主项目
│   ├── Controls/
│   │   ├── RoundedPanel.cs   # 圆角面板控件
│   │   └── GradientButton.cs # 渐变按钮控件
│   ├── Resources/
│   │   └── app.ico          # 应用图标
│   ├── AppInfo.cs           # 数据模型
│   ├── HuaweiApiService.cs  # API 服务层
│   ├── ThemeManager.cs      # 主题管理器
│   ├── MainForm.cs          # 主窗体（UI + 业务逻辑）
│   ├── MainForm.Designer.cs # 窗体设计器（最小化）
│   ├── Program.cs           # 程序入口
│   ├── app.manifest         # DPI 感知清单
│   └── HuaweiAppMarket.csproj
├── dist/                    # 发布输出目录
│   └── HuaweiAppMarket.exe  # 单文件可执行程序
├── docs/
│   ├── DEV_MANUAL.md        # 开发手册（本文件）
│   └── USER_MANUAL.md       # 使用手册
├── .gitignore
├── LICENSE
├── README.md
└── .github/                # GitHub 配置
```

---

## 4. 架构设计

```
┌─────────────────────────────────────────┐
│              MainForm (UI 层)            │
│  ┌─────────────────────────────────────┐│
│  │ HeaderPanel (标题 + 主题切换)        ││
│  ├─────────────────────────────────────┤│
│  │ InputRow (输入框 + 按钮)            ││
│  ├─────────────────────────────────────┤│
│  │ FuncRow (导出 + 历史)               ││
│  ├─────────────────────────────────────┤│
│  │ ResultPanel (结果 + 操作按钮)       ││
│  ├─────────────────────────────────────┤│
│  │ DebugPanel (调试日志)               ││
│  ├─────────────────────────────────────┤│
│  │ StatusBar (状态栏)                  ││
│  └─────────────────────────────────────┘│
│         ↓ StartQuery()                   │
├─────────────────────────────────────────┤
│           HuaweiApiService (服务层)      │
│  QueryAppAsync(appId, progress, ct)     │
│         ↓ HttpClient.PostAsync          │
├─────────────────────────────────────────┤
│         华为应用市场 API (外部)           │
│  store-drcn.hispace.dbankcloud.com      │
└─────────────────────────────────────────┘
         ↓ JObject → ParseAppInfo
┌─────────────────────────────────────────┐
│              AppInfo (数据模型)          │
└─────────────────────────────────────────┘
```

### 异步流程

```
UI Thread                    Thread Pool
    │                             │
    ├─ StartQuery()               │
    ├─ Task.Run(async () =>       │
    │      await QueryAppAsync()) ─────────→ HTTP 请求
    │                             │         JSON 解析
    │  ←── Invoke(DisplayResult) ──────────
    │
    ├─ DisplayResult(info)
    └─ 更新 UI + 保存历史
```

---

## 5. 核心模块说明

### 5.1 `AppInfo.cs` — 数据模型

纯 POCO 类，存储从 API 解析出的应用信息字段：

```csharp
public class AppInfo
{
    public string AppId       { get; set; } = "";
    public string Name        { get; set; } = "";
    public string Package     { get; set; } = "";
    public string VersionName { get; set; } = "";
    public string VersionCode { get; set; } = "";
    public string Developer   { get; set; } = "";
    public string SizeDesc    { get; set; } = "";
    public string Category    { get; set; } = "";
    public string UpdateTime  { get; set; } = "";
    public string Score       { get; set; } = "";
    public string CommentCount { get; set; } = "";
    public string Sha256      { get; set; } = "";
    public string Md5         { get; set; } = "";
    public string AppIntro    { get; set; } = "";
    public string DownloadUrl { get; set; } = "";
}
```

### 5.2 `HuaweiApiService.cs` — API 服务层

**关键设计点：**

- `HttpClient` 使用静态单例，避免 socket 耗尽
- 禁用 SSL 证书验证
- 使用 `IProgress<string>` 回调向 UI 报告进度
- 支持 `CancellationToken` 取消请求

### 5.3 `ThemeManager.cs` — 主题管理器

负责深色/浅色主题的切换和管理：

```csharp
public static class ThemeManager
{
    public static bool IsDark { get; private set; } = true;
    public static event EventHandler? ThemeChanged;
    
    public static void ToggleManual() { }  // 手动切换
    public static void SyncWithSystem() { } // 跟随系统
}
```

### 5.4 `MainForm.cs` — 主窗体

**UI 构建方式：** 全代码构建（Code-First），不依赖 `.resx` 资源文件。

**布局结构（v1.1.0）：**

```
Panel (Dock=Top)
├── HeaderPanel (44px) - 标题 + 主题切换按钮
├── InputRow (44px)   - APP ID 输入框 + 查询/取消/调试模式
├── FuncRow (36px)    - 导出 + 历史记录按钮
Panel (Dock=Fill)
├── ResultPanel       - 结果显示 + 操作按钮
Panel (Dock=Bottom, 可折叠)
├── DebugPanel (150px) - 调试日志
StatusBar (28px)     - 状态栏
```

### 5.5 历史记录模型

```csharp
public class HistoryEntry
{
    public string AppId { get; set; } = "";
    public string AppName { get; set; } = "";
    public DateTime QueryTime { get; set; }
}
```

---

## 6. UI 设计规范

### 颜色系统（深色模式）

| 变量名 | 色值 | 用途 |
|--------|------|------|
| `AccentPrimary` | `#6366F1` (Indigo-500) | 主按钮、标题 |
| `AccentSecondary` | `#8B5CF6` (Violet-500) | 渐变终点 |
| `BgPage` | `#0F0F23` | 页面背景 |
| `BgCard` | `#1A1B3A` | 卡片背景 |
| `BgInput` | `#242446` | 输入框背景 |
| `TextPrimary` | `#F0F0FF` | 主文字 |
| `TextSecondary` | `#9494BE` | 次要文字 |
| `SuccessColor` | `#34D399` | 成功状态 |
| `ErrorColor` | `#F87171` | 错误状态 |
| `WarnColor` | `#FBBF24` | 警告状态 |

### 颜色系统（浅色模式）

| 变量名 | 色值 | 用途 |
|--------|------|------|
| `BgPage` | `#F8FAFC` | 页面背景 |
| `BgCard` | `#FFFFFF` | 卡片背景 |
| `BgInput` | `#F1F5F9` | 输入框背景 |
| `TextPrimary` | `#1E293B` | 主文字 |
| `TextSecondary` | `#64748B` | 次要文字 |

### 字体

- UI 文字：`Microsoft YaHei UI`
- 代码/结果：`Consolas`

### DPI 适配

- 使用 `S(int pixel)` 扩展方法自动缩放
- 物理像素 = 逻辑像素 × (DPI / 96)
- 200% DPI 下：S(10) = 20 物理像素
- 清单文件 `app.manifest` 声明 `dpiAware` 和 `dpiAwareness`

---

## 7. 主题系统

### 实现原理

1. `ThemeManager` 存储当前主题状态（深色/浅色）
2. `ApplyTheme()` 方法遍历所有控件，批量切换颜色
3. 切换主题时触发 `ThemeChanged` 事件
4. **关键**：查询结果使用动态颜色渲染，切换主题后调用 `RefreshResultColors()` 重新应用

### 主题切换颜色丢失问题

**问题原因：** RichTextBox 的 `SelectionColor` 是静态设置的，切换主题后不会自动更新。

**解决方案：** 在 `ApplyTheme()` 中检测是否有缓存结果，如有则调用 `RefreshResultColors()` 重新渲染：

```csharp
private void ApplyTheme()
{
    // ... 应用主题颜色 ...
    
    // 刷新结果颜色
    if (_lastResult != null)
    {
        RefreshResultColors();
    }
}
```

---

## 8. 历史记录持久化

### 存储位置

```csharp
// %LOCALAPPDATA%\HuaweiAppMarket\history.json
Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "HuaweiAppMarket", "history.json")
```

### 保存时机

- 每次查询成功后
- 点击「清空历史」后

### 加载时机

- 程序启动时 (`MainForm` 构造函数)

### 容量限制

- 最多保存 50 条记录
- 超过时自动删除最旧的记录

---

## 9. API 接口说明

### 请求

```
POST https://store-drcn.hispace.dbankcloud.com/hwmarket/api/clientApi
Content-Type: application/x-www-form-urlencoded
User-Agent: HiSpace##15.1.1.300##HUAWEI##GRL-LX9
```

### 关键请求参数

```
appid=<APP_ID>
method=client.agdSecurityVerification
callType=SHARE
uriParams={"callParam":"","callType":"SHARE","cdcParams":"{...}","downloadParams":"","installType":""}
```

### 响应结构

```json
{
  "layoutData": [
    {
      "layoutId": "...",
      "layoutName": "...",
      "dataList": [
        {
          "name": "应用名称",
          "package": "com.example.app",
          "versionName": "1.0.0",
          "versionCode": "100",
          "developer": "开发者名称",
          "sizeDesc": "50MB",
          "category": "工具",
          "updateTime": "2024-01-01",
          "downurl": "https://...",
          "score": "4.8",
          "commentCount": "12345",
          "appIntro": "应用简介...",
          "sha256": "...",
          "md5": "..."
        }
      ]
    }
  ]
}
```

---

## 10. 构建与发布

### 开发构建

```bash
cd HuaweiAppMarket
dotnet build
```

### 发布单文件 EXE

```bash
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -o ../dist
```

输出：`dist/HuaweiAppMarket.exe`（约 108MB，含 .NET 运行时，无需安装）

### 发布精简版（需目标机器安装 .NET 9）

```bash
dotnet publish -c Release -r win-x64 --self-contained false \
  -p:PublishSingleFile=true -o ../dist-slim
```

输出约 1MB。

---

## 11. 扩展指南

### 添加新字段

1. 在 `AppInfo.cs` 添加属性
2. 在 `HuaweiApiService.cs` 的 `ParseAppInfo` 方法中添加解析逻辑
3. 在 `MainForm.cs` 的显示方法中添加渲染逻辑

### 添加批量查询

1. 在 `MainForm.cs` 添加多行输入框
2. 循环调用 `_apiService.QueryAppAsync`
3. 将结果导出为 CSV/Excel

### 自定义主题

修改 `ThemeManager.cs` 中的颜色常量，添加新的主题方案。

---

## 12. 常见问题

**Q: 编译报错 `app.ico not found`**  
A: 确保 `Resources/app.ico` 存在，或从 `.csproj` 中移除 `<ApplicationIcon>` 行。

**Q: 查询返回空结果**  
A: 开启调试模式查看原始响应。可能原因：APP ID 格式错误、API 参数过期、网络问题。

**Q: EXE 文件很大（108MB）**  
A: 这是 self-contained 单文件发布包含了完整 .NET 运行时。如目标机器已安装 .NET 9，可使用精简版发布。

**Q: 在 Windows 7 上无法运行**  
A: .NET 9 最低支持 Windows 10。如需支持旧系统，需降级到 .NET Framework 4.8。

**Q: 主题切换后结果颜色变成黑色**  
A: 确保调用了 `RefreshResultColors()` 方法重新渲染带颜色的内容。

**Q: 高分屏下窗口超出屏幕**  
A: 确保窗口尺寸不超过屏幕物理分辨率。可用 `Screen.PrimaryScreen.WorkingArea` 动态计算。
