# 华为应用市场查询工具

<div align="center">

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-blue)
![.NET](https://img.shields.io/badge/.NET-9.0-purple)
![License](https://img.shields.io/badge/license-MIT-green)
![Version](https://img.shields.io/badge/version-1.1.0-orange)

**一款简洁、美观的华为应用市场应用信息查询桌面工具**

[📥 下载 EXE](#下载) · [📖 使用手册](docs/USER_MANUAL.md) · [🛠 开发手册](docs/DEV_MANUAL.md)

</div>

---

## ✨ 功能特性

- 🔍 **快速查询** — 输入 APP ID 即可获取完整应用信息
- 📋 **一键复制** — 复制下载链接或完整信息到剪贴板
- 🕐 **历史记录** — 自动保存查询历史，重启软件不丢失
- 🌐 **直接下载** — 在浏览器中打开下载链接
- 🐛 **调试模式** — 实时查看 API 请求日志
- 🎨 **主题切换** — 支持深色/浅色模式，跟随系统或手动切换
- 💾 **导出功能** — 支持导出为 TXT 或 JSON 格式
- 📝 **按钮提示** — 鼠标悬停显示功能说明
- 🖥 **高分屏适配** — 完美支持 200% DPI 缩放显示器

## 📸 界面预览

深色模式 / 浅色模式 主题跟随系统或手动切换

## 🚀 快速开始

### 直接使用

1. 从 [Releases](../../releases) 下载 `HuaweiAppMarket.exe`
2. 双击运行
3. 输入 APP ID（如 `C10000000`），点击查询

### 从源码构建

```bash
# 克隆仓库
git clone https://github.com/YOUR_USERNAME/huawei-appmarket-tool.git
cd huawei-appmarket-tool/HuaweiAppMarket

# 构建
dotnet build

# 发布单文件 EXE
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ../dist
```

## 📋 查询信息

| 字段 | 说明 |
|------|------|
| 应用名称 | 应用显示名称 |
| 包名 | Android 包名 |
| 版本名称/号 | 版本信息 |
| 开发者 | 开发者/公司 |
| 应用大小 | 安装包大小 |
| 评分/评论数 | 用户反馈 |
| SHA256/MD5 | 安全校验 |
| 下载链接 | APK 直链 |
| 应用简介 | 应用详细描述 |
| 更新/分类 | 所属分类及更新时间 |

## 🏗 技术栈

- **语言**：C# 12
- **框架**：.NET 9 + Windows Forms
- **依赖**：Newtonsoft.Json 13.0.3
- **UI**：自定义 WinForms 控件 + 主题系统

## 📁 项目结构

```
HuaweiAppMarket/
├── HuaweiAppMarket/          # 主项目
│   ├── Controls/             # 自定义控件
│   │   ├── RoundedPanel.cs
│   │   └── GradientButton.cs
│   ├── Resources/           # 资源文件
│   ├── AppInfo.cs           # 数据模型
│   ├── HuaweiApiService.cs  # API 服务层
│   ├── ThemeManager.cs      # 主题管理
│   ├── MainForm.cs          # 主窗体
│   └── Program.cs           # 程序入口
├── docs/
│   ├── DEV_MANUAL.md        # 开发手册
│   └── USER_MANUAL.md       # 使用手册
└── dist/                    # 发布输出
    └── HuaweiAppMarket.exe   # 单文件可执行程序
```

## 📝 更新日志

### v1.1.0
- ✨ 新增历史记录持久化（保存到本地文件）
- ✨ 新增主题切换按钮和系统主题跟随
- ✨ 新增按钮悬浮提示（Tooltip）
- ✨ 简介内容完整显示，不再截断
- ✨ 优化高分屏 DPI 适配（200% 缩放）
- 🐛 修复主题切换后颜色丢失问题
- 🐛 修复结果区域被遮挡问题
- 🐛 修复窗口尺寸超出屏幕问题

### v1.0.0
- 初始版本发布

## ⚠️ 免责声明

本工具仅供学习和研究使用，请遵守华为应用市场的服务条款。
不得用于商业用途或大规模爬取。

## 📄 许可证

[MIT License](LICENSE)
