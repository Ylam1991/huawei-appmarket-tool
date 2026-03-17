# 华为应用市场查询工具 — 开发手册

> 版本：v1.0.0 | 框架：.NET 9 / WinForms | 语言：C# 12

---

## 目录

1. [项目概述](#1-项目概述)
2. [技术栈](#2-技术栈)
3. [目录结构](#3-目录结构)
4. [架构设计](#4-架构设计)
5. [核心模块说明](#5-核心模块说明)
6. [UI 设计规范](#6-ui-设计规范)
7. [API 接口说明](#7-api-接口说明)
8. [构建与发布](#8-构建与发布)
9. [扩展指南](#9-扩展指南)
10. [常见问题](#10-常见问题)

---

## 1. 项目概述

本工具是对原 Python/CustomTkinter 版本的完整 C# 重构，功能完全对等并在以下方面进行了增强：

| 维度 | Python 版 | C# 版 |
|------|-----------|-------|
| 运行时 | 需要 Python 环境 | 单文件 EXE，无需安装 |
| UI 框架 | CustomTkinter | WinForms + 自定义控件 |
| 配色 | 系统主题 | 深夜蓝 + Indigo 渐变 |
| 异步 | threading | async/await + CancellationToken |
| JSON 解析 | json 标准库 | Newtonsoft.Json |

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
│   │   └── app.ico           # 应用图标
│   ├── AppInfo.cs            # 数据模型
│   ├── HuaweiApiService.cs   # API 服务层
│   ├── MainForm.cs           # 主窗体（UI + 业务逻辑）
│   ├── MainForm.Designer.cs  # 窗体设计器（最小化）
│   ├── Program.cs            # 程序入口
│   └── HuaweiAppMarket.csproj
├── dist/                     # 发布输出目录
│   └── HuaweiAppMarket.exe
├── docs/
│   ├── DEV_MANUAL.md         # 开发手册（本文件）
│   └── USER_MANUAL.md        # 使用手册
├── .gitignore
└── README.md
```

---

## 4. 架构设计

```
┌─────────────────────────────────────────┐
│              MainForm (UI 层)            │
│  ┌──────────┐  ┌──────────┐  ┌────────┐ │
│  │ Header   │  │ InputCard│  │ Result │ │
│  │ Panel    │  │          │  │ Card   │ │
│  └──────────┘  └──────────┘  └────────┘ │
│         ↓ StartQuery()                  │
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
    └─ 更新 UI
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
    // ... 更多字段
}
```

### 5.2 `HuaweiApiService.cs` — API 服务层

**关键设计点：**

- `HttpClient` 使用静态单例，避免 socket 耗尽
- 禁用 SSL 证书验证（`ServerCertificateCustomValidationCallback = (_, _, _, _) => true`）
- 使用 `IProgress<string>` 回调向 UI 报告进度
- 支持 `CancellationToken` 取消请求

**请求参数说明：**

| 参数 | 说明 |
|------|------|
| `appid` | 目标应用 ID（用户输入） |
| `method` | 固定值 `client.agdSecurityVerification` |
| `callType` | 固定值 `SHARE` |
| `uriParams` | JSON 序列化的分享参数 |
| `deviceSpecParams` | 模拟华为设备规格 |

**解析逻辑：**

遍历响应 JSON 的 `layoutData[].dataList[]`，按字段名提取应用信息。
应用名称需过滤掉 `"应用介绍"`、`"详情页标签胶囊词"` 等非名称值。

### 5.3 `MainForm.cs` — 主窗体

**UI 构建方式：** 全代码构建（Code-First），不依赖 `.resx` 资源文件。

**布局结构：**

```
TableLayoutPanel (5行1列)
├── Row 0: HeaderPanel        (60px)
├── Row 1: InputCard          (90px)
├── Row 2: ResultCard         (100%)
├── Row 3: DebugCard          (0px / 160px 动态切换)
└── Row 4: StatusBar          (32px)
```

**富文本渲染：**

使用 `RichTextBox.SelectionColor` + `SelectionFont` 实现多色文字，无需第三方库。

### 5.4 自定义控件

#### `RoundedPanel`

重写 `OnPaint`，使用 `GraphicsPath` + `AddArc` 绘制圆角矩形。
设置 `WS_EX_COMPOSITED` 减少重绘闪烁。

#### `GradientButton`

重写 `OnPaint`，使用 `LinearGradientBrush` 绘制渐变背景。
鼠标悬停时切换为纯色 hover 状态。

---

## 6. UI 设计规范

### 颜色系统

| 变量名 | 色值 | 用途 |
|--------|------|------|
| `AccentPrimary` | `#6366F1` (Indigo-500) | 主按钮、标题 |
| `AccentSecondary` | `#8B5CF6` (Violet-500) | 渐变终点 |
| `AccentHover` | `#4F46E5` (Indigo-600) | 按钮悬停 |
| `BgPage` | `#0F0F23` | 页面背景 |
| `BgCard` | `#1A1B3A` | 卡片背景 |
| `BgInput` | `#242446` | 输入框背景 |
| `TextPrimary` | `#F0F0FF` | 主文字 |
| `TextSecondary` | `#9494BE` | 次要文字 |
| `SuccessColor` | `#34D399` | 成功状态 |
| `ErrorColor` | `#F87171` | 错误状态 |

### 字体

- UI 文字：`Microsoft YaHei UI`
- 代码/结果：`Consolas`

### 间距

- 卡片圆角：`12px`
- 按钮圆角：`8px`
- 页面内边距：`16px`

---

## 7. API 接口说明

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

## 8. 构建与发布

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

## 9. 扩展指南

### 添加新字段

1. 在 `AppInfo.cs` 添加属性
2. 在 `HuaweiApiService.cs` 的 `ParseAppInfo` 方法中添加解析逻辑
3. 在 `MainForm.cs` 的 `DisplayResult` 方法中添加显示逻辑

### 添加批量查询

1. 在 `MainForm.cs` 添加多行输入框
2. 循环调用 `_apiService.QueryAppAsync`
3. 将结果导出为 CSV/Excel

### 切换浅色主题

当前颜色常量集中在 `MainForm.cs` 顶部，可提取为 `ThemeColors` 类，实现运行时切换。

---

## 10. 常见问题

**Q: 编译报错 `app.ico not found`**  
A: 确保 `Resources/app.ico` 存在，或从 `.csproj` 中移除 `<ApplicationIcon>` 行。

**Q: 查询返回空结果**  
A: 开启调试模式查看原始响应。可能原因：APP ID 格式错误、API 参数过期、网络问题。

**Q: EXE 文件很大（108MB）**  
A: 这是 self-contained 单文件发布包含了完整 .NET 运行时。如目标机器已安装 .NET 9，可使用精简版发布。

**Q: 在 Windows 7 上无法运行**  
A: .NET 9 最低支持 Windows 10。如需支持旧系统，需降级到 .NET Framework 4.8。
