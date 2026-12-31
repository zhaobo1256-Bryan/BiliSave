# BiliSave

Windows 10 / 11 x64 中文桌面工具。粘贴哔哩哔哩视频链接或 BV 号，选择画质上限和保存目录，即可下载当前分 P。当前版本为 1.2.3。

## 快速开始

如果已取得发行包，解压后运行 BiliSave.exe。首次使用需要访问 GitHub 下载 yt-dlp 和 FFmpeg。组件校验 SHA-256 后保存在 %LOCALAPPDATA%\BiliSave\bin。默认输出位于用户视频目录下的 BiliSave 文件夹。

## 从源码构建

在 Windows 上使用 .NET Framework 4.8 自带的 C# 编译器，运行 build.cmd。生成的程序位于 dist\BiliSave.exe，无需安装 Visual Studio。

## 功能与限制

- 下载公开、获准保存的视频。画质取决于可用格式。程序不读取浏览器登录信息。
- 本地固定水印修复支持预览和另存，使用周边像素插值，无法还原被遮挡的真实细节。仅处理有权修改的素材。
- 默认启用 TikTok 公开页面初筛。程序会把整理后的标题发送给 Bing 和 DuckDuckGo，可在界面关闭。视频和抽帧均保留在本机。
- 最多比较 10 个候选封面与 12 帧本地画面。公开搜索可能受限或漏检，封面相似也不能证明视频重复。结果与失败原因写入同目录的 TXT 报告。

更多说明见 [README.txt](README.txt)。本项目为独立工具，与哔哩哔哩、TikTok 无隶属关系。第三方组件由各自项目发布。
