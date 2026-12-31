# 丛雨桌宠 MurasamePet

一个用 C# 和 Windows Forms 编写的 Windows 桌面伙伴。可以拖动角色、切换服装、通过环形菜单互动，也可以用她控制音乐、安排提醒和记录专注时间。

## Windows 下载

**[下载 v1.9.8 完整便携版（约 69 MiB）](https://github.com/Kakure-Anju/MurasamePet/releases/download/v1.9.8/MurasamePet-v1.9.8-Windows.zip)** · [发布说明与校验值](https://github.com/Kakure-Anju/MurasamePet/releases/tag/v1.9.8)

1. 将整个压缩包解压到有写入权限的文件夹。保留程序旁的 `voices` 文件夹，其中包含 193 条语音。
2. 双击 `Murasame.exe` 启动。角色画面、背景和中文字幕已嵌入程序。
3. 从旧版升级时，先退出桌宠并备份原目录。将新版程序、说明和 `voices` 复制到原目录，保留原有设置文件和提醒记录。

GitHub 的 **Source code** 压缩包仅提供源码和说明。要直接运行，请选择上面的 Windows 便携版。角色与作品相关素材归各自权利人所有。

## 操作

| 操作 | 功能 |
| --- | --- |
| 左键单击或拖动 | 互动或提起角色 |
| 右键 | 打开双页环形菜单，可调整功能位置 |
| 中键 | 显示或收起音乐卡片 |
| Alt + 中键 | 倒计时、定时提醒和番茄钟 |
| Shift + 中键 | 查看 Codex 额度，需先启用联动 |

完整操作和设置见[使用说明](使用说明.txt)。

## 构建

在 64 位 Windows 上使用 .NET Framework 4.x 自带的 C# 编译器。先确认本机存在 [build19.cmd](build19.cmd) 引用的编译器、Windows Runtime 引用程序集和 Windows.Media 等元数据文件。

1. 自备有权使用的资源。构建脚本中每个 `/resource:文件,名称` 参数都列出了所需相对路径和嵌入名称。角色、动作、服装和界面图片放在 `assets` 和 `outfits1716-1717`。动画按固定坐标取图，请对照 [Art.cs](v19/Art.cs) 和 [Wardrobe.cs](v19/Wardrobe.cs) 核对布局。
2. 创建 UTF-8 编码的 `voice2/merged.tsv`，每行按「语音编号、一个制表符、显示文字」排列，无表头。语音编号应与 [Lists.cs](v19/Lists.cs) 和各功能的预设一致。
3. 在项目根目录运行 `build19.cmd`，生成 `v19/Murasame.exe`。在程序旁的 `voices` 文件夹放置以语音编号命名的 16 位 PCM WAV 文件。音频读取格式见 [Voice.cs](v19/Voice.cs)。
4. 在有写入权限的目录运行程序。设置、播放记录和提醒会保存在程序旁。测试时请使用单独的副本，在空工作目录运行带 `test` 参数的程序，测试会生成预览图并检查预设语音。

## 运行行为

- 完全退出后不再发送提醒。再次启动时会补发已到期的任务。
- Codex 联动默认关闭。开启后读取本机会话日志中的任务事件和额度记录，数据可能有延迟。实现见 [Codex.cs](v19/Codex.cs)。
- 音乐控制依赖播放器与系统媒体接口的支持。实现见 [Media.cs](v19/Media.cs) 和 [Cloud.cs](v19/Cloud.cs)。

## v1.9.8

修复时间与提醒、控制面板和字体设置中开关的文字重影与黑色残影。新增含画面、字幕及语音的 Windows 便携包。

## v1.9.7

修复控制面板和时间提醒页的导航文字重影、黑块与选中标记残留。语音校验改为比对字幕与本地录音数量，移除旧语音库的本机绝对路径。
