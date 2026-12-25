<div align="center">

# 瞬笺 BlinkNote

**一款极致轻量的 Windows 随手记悬浮便签**

一按即现，写完即藏，自动保存，零桌面负担。

[![Release](https://img.shields.io/github/v/release/Crayon-hua/BlinkNote?style=flat-square&color=4F8CFF)](https://github.com/Crayon-hua/BlinkNote/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D4?style=flat-square)](#快速获取)
[![Size](https://img.shields.io/badge/Single%20EXE-~115%20KB-2EA043?style=flat-square)](#快速获取)
[![License](https://img.shields.io/github/license/Crayon-hua/BlinkNote?style=flat-square)](LICENSE)

</div>

---

## 简介

当你只想随手记下一段话、一个链接、一串命令或临时待办时，不必再打开厚重的笔记软件、纠结保存路径，也不用让便签占满桌面。

**瞬笺（BlinkNote）** 平时安静驻留在系统托盘，按下全局快捷键瞬间呼出，输入即自动保存为本地纯文本，按下 `Esc` 立刻隐身。纯原生单文件，无需安装任何运行环境。

---

## 快速获取

### 方式一：一键命令下载安装 / 更新（推荐）

打开 Windows PowerShell，粘贴并运行以下命令，即可自动拉取最新版本并启动：

```powershell
irm https://raw.githubusercontent.com/Crayon-hua/BlinkNote/main/install.ps1 | iex
```

> 重复运行该命令同样可以一键覆盖更新到最新版本，原有笔记不会丢失。

### 方式二：直接下载单文件

* 直接下载最新版可执行文件：[**BlinkNote.exe**](https://github.com/Crayon-hua/BlinkNote/releases/latest/download/BlinkNote.exe)
* 查看所有历史版本与说明：[**Releases 页面**](https://github.com/Crayon-hua/BlinkNote/releases/latest)

下载后直接双击即可使用，绿色便携，无需安装。

---

## 核心功能

* **全局快捷键一键呼出与隐藏**
  * 默认 `Alt + Q` 呼出/隐藏，支持在设置中直接按下组合键或手动点选自定义（支持 `Ctrl` / `Alt` / `Shift` / `Win`）。
  * 按 `Esc` 立刻隐藏回系统托盘，平时不占桌面、不占任务栏。
* **输入即自动保存，告别保存弹窗**
  * 实时自动保存为本地纯文本（`.txt`），隐藏、退出或关机时均会自动落盘。
  * 首次使用时主动提示文件存放路径，并支持随时一键更改保存目录（自动迁移已有笔记）。
* **极简多便签页与时间线**
  * 支持创建多个临时便签页，双击标签即可重命名，中键或右键可快速清理与删除。
  * 自动记录每条便签的创建时间与更新时间，悬停标签或查看状态栏即可快速回溯。
* **快速搜索、一键复制与剪贴板增强**
  * 内置轻量搜索条，支持 `Ctrl + F` 页内查找与 `Ctrl + Shift + F` 跨全部便签全文检索。
  * 顶部一键复制图标（`Ctrl + Shift + C`），写完或整理完即可一键拷走全部内容。
  * 呼出窗口时若检测到剪贴板有新文本，底部轻提示「`+ 贴入剪贴板`」，点击或按 `Ctrl + Shift + V` 一键贴入，不强制覆盖正文。
* **轻量图片暂存（随手存截图）**
  * 截图后按 `Ctrl + V` 或直接拖入图片文件，自动保存为本地标准 `.png`；有图时底部展开紧凑缩略图条，无图时完全隐身不占空间。
  * 点击缩略图即时大图预览，支持一键复制图片回剪贴板（方便直接发送）、定位文件与删除；删除便签或卸载时自动联动清理。
* **轻量待办清单与链接直达**
  * `Ctrl + L` 一键插入或切换待办勾选（`☐` / `☑`，同时兼容 Markdown `- [ ]` / `- [x]`），回车自动续写待办行。
  * 正文中的 `http://` / `https://` 链接支持按住 `Ctrl + 点击` 直接在浏览器打开。
* **自动检查与一键更新**
  * 内置版本更新检测，发现新版本时在窗口左下角温和提示，支持一键下载更新并无缝重启；也可随时在菜单中手动点击「检查更新」。
* **绿色安全一键卸载**
  * 菜单内置「卸载瞬笺…」，一键彻底清理程序、自启项、快捷方式与本地数据，不留残留；卸载前若检测到未备份或未保存的笔记内容会主动提醒并支持先打开目录备份。
* **舒适的原生细节体验**
  * Windows 11 原生圆角外观，支持深色 / 浅色主题一键切换（首次启动自动跟随系统）。
  * 支持窗口置顶、透明度调节、八方向顺滑拖拽缩放、点击外部自动隐藏、开机静默自启。
  * 单实例运行机制，避免重复启动产生多个窗口。

---

## 快捷键一览

| 快捷键 | 功能说明 |
| --- | --- |
| `Alt + Q` | 全局呼出 / 隐藏窗口（可自定义） |
| `Esc` | 关闭搜索条（若已打开）或立即隐藏回系统托盘 |
| `Ctrl + F` | 当前便签页内查找 |
| `Ctrl + Shift + F` | 跨全部便签全文搜索 |
| `Ctrl + Shift + C` | 一键复制当前便签全部内容 |
| `Ctrl + Shift + V` | 一键贴入剪贴板文本或截图 |
| `Ctrl + V`（剪贴板为图片） | 直接将截图保存为本地 PNG 附件 |
| `Ctrl + L` | 插入 / 切换待办勾选（`☐` / `☑`） |
| `Ctrl + 点击链接` | 在默认浏览器中直接打开正文 URL |
| `Ctrl + T` | 新建便签页 |
| `Ctrl + W` | 删除当前便签页 |
| `Ctrl + Tab` / `Ctrl + Shift + Tab` | 切换上一个 / 下一个便签页 |
| `Ctrl + Shift + D` | 在光标处插入当前时间戳 |
| `Ctrl + 滚轮` 或 `Ctrl + +/-` | 放大 / 缩小编辑器字号（`Ctrl + 0` 复位） |

---

## 卸载

* **应用内一键卸载**：右键托盘图标或点击顶部 `⋯` 菜单 → **「卸载瞬笺…」**，按提示确认即可彻底清理所有文件与设置（有笔记数据时会自动提醒先备份）。
* **命令行一键卸载**：
  ```powershell
  irm https://raw.githubusercontent.com/Crayon-hua/BlinkNote/main/uninstall.ps1 | iex
  ```

---

## 数据与隐私

* **完全本地离线存储**：所有笔记均以标准 UTF-8 纯文本（`.txt`）保存在本地目录（默认为 `%AppData%\BlinkNote\notes\`，可在菜单中随时查看或更改目录）。
* **无账号、无广告、无数据上传**：联网请求仅用于检查与下载 GitHub 官方 Releases 更新（可在菜单中随时关闭「自动检查更新」）。

---

## 开源协议

本项目基于 [LICENSE](LICENSE) 开源发布。
