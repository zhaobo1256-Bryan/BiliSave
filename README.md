# BiliSave

**Windows 10 / 11 x64 · English / 简体中文 · v1.3.0**

[Download for Windows / 下载 Windows 版](https://github.com/zhaobo1256-Bryan/BiliSave/releases/latest) · [中文说明](#中文说明)

Save public Bilibili videos as MP4 files with a Windows desktop app. Paste several links at once, choose a quality limit and retry failed downloads without running commands.

![BiliSave in English](en.png)

## Quick start

1. Download **BiliSave-1.3.0-Windows.zip** from Releases, extract it and run **BiliSave.exe**. The executable is unsigned. The first run retrieves yt-dlp and FFmpeg from GitHub and checks their SHA-256 digests. No Python installation is required.
2. Paste one full Bilibili video URL or BV ID per line. Open short links in a browser first. Choose a folder and quality. **Best available** works well for portrait video because the other options cap frame height.
3. Click **Download**. The queue runs in order. Blank lines and duplicates are skipped. Invalid line numbers appear in the log. A failed download does not block later items.
4. Use **Stop after this** to finish the current item and leave the rest in the input box. **Retry failed** runs just the failed items from the last batch. **Open folder** shows the saved files.

The app starts in Chinese on Chinese-language systems and English elsewhere. Click **简体中文** or **English** in the upper right while idle. The choice is saved locally. System dialogs and third-party logs can use their own language.

### Multiple parts

A BV ID alone selects part 1. To save parts 1 and 3, put the same BV ID on two lines and append `?p=3` to the second. Tracking parameters are ignored. The queue does not expand playlists or entire channels.

### Privacy and limitations

- **Check TikTok after download** is on by default. Turn it off before starting to skip public searches for the entire batch. Searches send the cleaned title to Bing and DuckDuckGo. The app requests public TikTok covers and compares up to 10 candidates against up to 12 frames locally. Videos and frames are not uploaded. Reports appear beside the MP4. Missing matches cannot establish that a video has never been posted.
- **Remove watermark** previews a fixed rectangular repair and exports a separate MP4. Interpolation can leave artifacts. Export retains only the first audio track and omits subtitles. Use only material you have permission to download or modify.
- Available formats vary by video and region. BiliSave does not import browser cookies. Components and language settings are under %LOCALAPPDATA%\BiliSave.

### Build

On Windows with .NET Framework 4.8, run **build.cmd** from the source folder. The output is **dist\BiliSave.exe**. This independent project is not affiliated with Bilibili or TikTok.

## 中文说明

BiliSave 是一款 Windows 桌面工具，可将公开的 B 站视频保存为 MP4。1.3.0 新增中英文切换、批量队列和失败重试。

![BiliSave 中文界面](zh.png)

### 快速使用

1. 在 Releases 中下载 **BiliSave-1.3.0-Windows.zip**，解压后运行 **BiliSave.exe**。程序未签名。首次使用会从 GitHub 获取 yt-dlp 和 FFmpeg，并校验 SHA-256，无需安装 Python。
2. 每行粘贴一个完整视频链接或 BV 号。短链接请先用浏览器打开，再复制完整地址。选择保存目录和画质。竖屏视频建议选「最高可用画质」，其他档位按画面高度限制。
3. 点击「开始下载」。程序按顺序处理，跳过空行和重复项，在日志中标明无效行号。单条失败后会继续下一条。
4. 点击「当前项后停止」会完成当前任务，将剩余链接留在输入框中。「重试失败项」只处理上一批失败的任务。「打开目录」可查看文件。

首次启动跟随系统界面语言，中文系统默认中文，其他系统默认英文。空闲时点击右上角的 English 或「简体中文」即可切换，下次启动沿用。系统对话框和第三方工具的日志可能使用其他语言。

### 分 P 下载

单独填写 BV 号默认下载第 1 P。若要下载第 1 和第 3 P，请分两行填写同一 BV 号，在第二行末尾加上 **?p=3**。程序会忽略跟踪参数，不会自动展开整个合集或频道。

### 隐私与限制

- 「下载后自动查 TikTok」默认开启。开始前取消勾选即可跳过整批搜索。程序会把整理后的标题提交给 Bing 和 DuckDuckGo，获取公开的 TikTok 封面，在本机对比最多 10 条候选和 12 帧画面。视频和截图不会上传。报告保存在 MP4 旁边。未匹配不能证明视频从未发布过。
- 「本地视频去水印」支持预览固定矩形选区并另存 MP4。插值修复可能留下痕迹。导出只保留首条音轨，不保留字幕轨。请仅下载或处理你有权限使用的内容。
- 可用画质受视频和地区限制。程序不读取浏览器登录信息。组件和语言设置保存在 %LOCALAPPDATA%\BiliSave。

### 从源码构建

在安装 .NET Framework 4.8 的 Windows 上运行源码目录中的 **build.cmd**，输出为 **dist\BiliSave.exe**。本项目为独立工具，与哔哩哔哩、TikTok 无隶属关系。
