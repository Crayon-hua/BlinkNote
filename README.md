# 瞬笺 BlinkNote

一个极致轻量的 Windows 随手记悬浮小工具——纯原生单文件 EXE（仅约 53 KB），平时安静躲在系统托盘，快捷键一按秒出，写完自动保存，按 `Esc` 立刻隐身。

## 下载使用

前往 [Releases 页面](https://github.com/Crayon-hua/BlinkNote/releases/latest) 直接下载 **`BlinkNote.exe`**，双击即可运行，无需安装任何运行时。

## 核心特点

- **全局快捷键秒呼出 / 隐藏**：默认 `Alt + Q`（可点击右下角或托盘菜单自由修改）
- **零保存焦虑**：输入停顿约 0.3 秒自动写入本地纯文本，隐藏 / 退出 / 关机均强制保存
- **不占桌面、不占任务栏**：平时只驻留右下角托盘图标，需要时才浮现
- **轻量化多便签页**：支持多个临时标签页，双击重命名，中键 / 右键删除
- **Windows 11 原生质感**：原生圆角、深浅主题一键切换、深色滚动条、透明度调节、窗口置顶、可选「点击外部自动隐藏」与「开机静默自启」

## 常用快捷键

| 快捷键 | 功能 |
| --- | --- |
| `Alt + Q` | 全局呼出 / 隐藏（可自定义） |
| `Esc` | 立即隐藏到托盘 |
| `Ctrl + T` | 新建便签页 |
| `Ctrl + W` | 删除当前便签页 |
| `Ctrl + Tab` / `Ctrl + Shift + Tab` | 切换便签页 |
| `Ctrl + Shift + D` | 插入当前时间戳 |
| `Ctrl + 滚轮` 或 `Ctrl + +/-` | 缩放字号（`Ctrl + 0` 复位） |

## 数据存放位置

- 首次启动会自动弹出存放路径提示，并支持随时一键更改存放目录（托盘 / 菜单 →「更改笔记存放路径...」）
- 默认配置文件：`%AppData%\BlinkNote\config.ini`
- 默认笔记纯文本：`%AppData%\BlinkNote\notes\*.txt`
- 也支持通过环境变量 `BLINKNOTE_DATA_DIR` 自定义配置与数据目录

## 本地编译与自动发版

使用 Windows 系统自带的 .NET Framework 编译器，无需安装额外 SDK：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

推送形如 `v*` 的标签即可触发 GitHub Actions 自动编译并发布 Release：

```bash
git tag v1.0.1
git push origin v1.0.1
```
