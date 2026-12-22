# MultiMonitorVDWallpaper

**English** | [中文](#中文说明)

A lightweight, zero-dependency Windows 10 utility that assigns **independent wallpapers to every monitor on every virtual desktop** (arbitrary number of desktops × arbitrary number of monitors), compiled locally into a standalone `.exe` using the built-in Windows C# compiler.

## Features

- **Zero External Dependencies**: Built with Windows 10's built-in 64-bit `csc.exe` (.NET Framework 4.x). No Python, Visual Studio, or .NET SDK required.
- **No Stitching / No Span Mode**: Calls the standard Windows `IDesktopWallpaper` COM interface directly to set each monitor's wallpaper individually—never uses `WallpaperStyle=22` (Span).
- **Dynamic Scaling**: Supports any number of monitors (mixed resolutions, orientations, and DPI scaling) and any number of virtual desktops.
- **Stable Monitor Mapping**: Persists `monitorID -> number` mapping in `config.ini` so unplugging a secondary monitor will not shuffle your IDs.
- **Smart Caching & Format Support**: Pre-scales and caches images as exact-resolution JPGs (`cover` or `contain` mode with EXIF orientation fix and RGBA background fill). Supports `.jpg`, `.jpeg`, `.png`, `.bmp`, and `.webp` (via WIC / Microsoft Store "WebP Image Extensions").
- **Non-Intrusive OSD & Tray Icon**: Shows a customizable, click-through, non-focus-stealing desktop switch popup (OSD) and dynamic desktop number icon in the system tray (`1~9`, `10~99`, `99+`).
- **Native Shortcuts Preserved**: Does not hook or override Windows 10 native virtual desktop shortcuts (`Win+Ctrl+←/→`, `Win+Ctrl+D`, `Win+Ctrl+F4`, `Win+Tab`).

## Repository Contents

| File | Description |
| :--- | :--- |
| `MultiMonitorVDWallpaper.cs` | Single-file C# 5.0 source code (UTF-8) |
| `app.manifest` | Declares `PerMonitorV2` DPI awareness and `asInvoker` permissions |
| `build.bat` | One-click build script invoking Windows built-in `csc.exe` |

## Build & Quick Start

1. Place all 3 files (`MultiMonitorVDWallpaper.cs`, `app.manifest`, `build.bat`) in the same folder.
2. Double-click **`build.bat`** to compile `MultiMonitorVDWallpaper.exe` (takes ~1–2 seconds).
3. Run **`MultiMonitorVDWallpaper.exe`**. It runs silently in the system tray (bottom-right) and automatically generates:
   - `config.ini` (configuration & monitor ID mapping)
   - `app.log` (UTF-8 runtime log)
   - `wallpapers\desktop1` ~ `desktopN` and `wallpapers\default`
   - `cache\` (pre-processed wallpaper cache)
4. Right-click the tray icon → **"显示屏幕编号预览" (Show Monitor ID Preview)** to verify which physical screen corresponds to which number, then click **"恢复正常壁纸" (Restore Wallpapers)**.
5. Place your wallpapers inside `wallpapers\desktop{N}\` named after each monitor number (e.g., `1.jpg`, `2.png`, `3.webp`).
6. Right-click the tray icon → **"立即重新生成缓存" (Rebuild Cache Now)**.

## Configuration (`config.ini`)

```ini
[General]
InitialDesktopCount=4
; keep = keep current wallpaper if missing; default = fallback to wallpapers\default\
MissingImagePolicy=keep

[DesktopNames]
1=Work
2=Entertainment

[Monitors]
1=\\?\DISPLAY#...
2=\\?\DISPLAY#...
```

## Notes

- **Tested Environment**: Windows 10 Pro 22H2 (Build 19045.6466).
- **WebP Support**: Install "WebP Image Extensions" from the Microsoft Store if you want to use `.webp` wallpapers.
- **Anti-Flicker Tip**: Turn off **"Automatically pick an accent color from my background"** in Windows *Settings → Personalization → Colors*.
- **Scope Boundary**: To remain stable without guessing undocumented COM GUIDs, this tool intentionally omits "move window to desktop" and "pin window" hotkeys. Use `Win+Tab` Task View instead.

---

<a name="中文说明"></a>

## 中文说明

一个轻量级、**零外部依赖**的 Windows 10 独立壁纸与虚拟桌面辅助工具，支持**任意数量虚拟桌面 × 任意数量显示器**分别显示独立壁纸。直接使用系统自带编译器即可本地生成双击即用的 `.exe` 程序。

### 核心特性

- **零外部环境**：调用 Windows 10 自带的 64 位 `csc.exe`（.NET Framework 4.x）编译，无需安装 Python、Visual Studio 或 .NET SDK。
- **免拼图、非跨区**：直接调用 Windows 标准公开的 `IDesktopWallpaper` COM 接口逐屏设置壁纸，绝不使用“跨区（`WallpaperStyle=22`）”模式。
- **动态扩容**：不限制虚拟桌面数量和显示器台数，支持混搭不同分辨率、横竖屏及 DPI 缩放比例。
- **显示器稳定编号**：将 `monitorID -> 编号` 持久化保存于 `config.ini`，临时拔掉副屏不会打乱已有编号。
- **预处理缓存与格式支持**：按各屏真实物理分辨率预处理缓存为小体积 JPG（支持 `cover` 铺满裁切 / `contain` 完整留边、EXIF 方向校正与透明通道填底）。支持 `.jpg`、`.jpeg`、`.png`、`.bmp` 及 `.webp`（通过 WIC 解码，需安装微软商店「WebP 映像扩展」）。
- **OSD 弹窗与动态托盘编号**：自带不抢焦点、鼠标可穿透的切换提示弹窗（OSD），以及动态显示当前桌面数字的托盘图标（`1~9`、`10~99`，100 以上显示 `99+`）。
- **保留原生快捷键**：不拦截或覆盖 Windows 10 原生快捷键（`Win+Ctrl+←/→`、`Win+Ctrl+D`、`Win+Ctrl+F4`、`Win+Tab`）。

### 仓库文件说明

| 文件 | 说明 |
| :--- | :--- |
| `MultiMonitorVDWallpaper.cs` | 完整单文件 C# 5.0 源代码（UTF-8） |
| `app.manifest` | 声明 `PerMonitorV2` DPI 感知与 `asInvoker` 权限 |
| `build.bat` | 一键编译脚本（调用系统自带 `csc.exe`） |

### 编译与快速上手

1. 确保 `MultiMonitorVDWallpaper.cs`、`app.manifest` 和 `build.bat` 位于同一文件夹。
2. 双击 **`build.bat`**，约 1~2 秒即可生成 `MultiMonitorVDWallpaper.exe`。
3. 双击运行 **`MultiMonitorVDWallpaper.exe`**（无黑框，常驻任务栏右下角系统托盘），首次运行会自动生成：
   - `config.ini`（配置文件与显示器编号映射）
   - `app.log`（UTF-8 运行日志）
   - `wallpapers\desktop1` ~ `desktopN` 以及兜底目录 `wallpapers\default`
   - `cache\`（预处理壁纸缓存）
4. 右键托盘图标 → **“显示屏幕编号预览”** 核对各物理屏幕对应编号，确认后再点击 **“恢复正常壁纸”**。
5. 将壁纸放入 `wallpapers\desktop{桌面编号}\` 中，并按屏幕编号命名（如 `1.jpg`、`2.png`、`3.webp`）。
6. 右键托盘图标 → **“立即重新生成缓存”** 即可生效。

### 配置示例（`config.ini`）

```ini
[General]
InitialDesktopCount=4
; keep = 缺图时保留该屏当前壁纸不变；default = 回退到 wallpapers\default\
MissingImagePolicy=keep

[DesktopNames]
1=工作
2=娱乐

[Monitors]
1=\\?\DISPLAY#...
2=\\?\DISPLAY#...
```

### 使用提示

- **测试环境**：Windows 10 专业版 22H2（内部版本 19045.6466）。
- **WebP 支持**：如需使用 `.webp` 壁纸，请在微软商店安装免费的 **「WebP 映像扩展」**。
- **减少闪烁**：建议在 Windows **设置 → 个性化 → 颜色** 中关闭 **“从我的背景自动选取主题色”**。
- **功能边界**：为保持稳定、不硬编码未公开的 COM GUID，本工具刻意不含“带窗口切桌面 / 固定窗口”热键，如需移动或固定窗口可直接使用 `Win+Tab` 任务视图。