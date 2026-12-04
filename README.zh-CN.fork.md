# CodexStatusbar 中文维护版

这是 [CodexStatusbar](https://github.com/dongyue-19/codex-statusbar) v1.0.0-rc3 的 Windows 中文维护分支，保留了上游历史和 MIT 许可。

- 状态条显示输出速度 `t/s`、累计 token 数和缓存命中率。
- 优先使用 Codex 的会话同步信号。Windows 桌面版在该信号不可用时，可以从本机桌面日志确认单窗口的当前对话。确认后显示该对话的数据，无法确认时以「最近」标出最近更新的会话。
- 回合结束后按最终的输出 token 数和日志记录的模型输出时间重算。生成中的短时间读数仍是估算。
- Windows 任务栏短暂取得焦点时，如果状态条下方仍是原 Codex 窗口，状态条可以继续显示。切到其他应用时隐藏。

## 安装

1. 安装微软 [.NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)（10.0.15 或更新的 10.0 补丁版本）。
2. 从本仓库的 Releases 下载 Windows x64 ZIP，解压到 `%LOCALAPPDATA%\Programs\CodexStatusbar`。文件夹里应直接包含 `CodexStatusbar.exe` 和 `settings.json`。
3. 双击 `StartStatusbar.vbs` 后台运行状态条。需要同时打开 Windows Store 版 Codex 时，使用 `StartCodexAndStatusbar.vbs`。托盘可退出或调整显示，包内设置默认关闭开机自启。

## 可选的本地 Codex 插件

1. 保留发行包里的 `windows-plugin` 目录，也可使用源码仓库的 `extras/windows-plugin`。把目录的实际路径传给 `codex plugin marketplace add`，然后在桌面端插件目录安装「Codex 状态条启动器」。
2. 在 Codex 设置的 Hooks 里审核并信任启动钩子。它在启动或恢复会话时后台启动状态条。
3. 若使用其他安装目录，先在插件目录的 `plugins/codex-statusbar-launcher/launcher.json` 中调整 `statusbarDirectory`，再安装或重新安装插件。

## 从源码构建

使用 Windows x64、.NET 10 SDK 和 PowerShell，在仓库根目录运行 `pwsh -File build.ps1`。构建脚本成功后把应用写到 `dist`。部署时可复制发行包中的默认 `settings.json`，这样启动器和插件都使用同一份配置。

桌面日志是 Codex 的内部实现，后续客户端版本变更可能影响自动跟随。起初的测试覆盖单个 Windows Codex 窗口中两个会话来回切换，多个窗口时会保守处理。

- [上游中文说明](README.zh-CN.md)
- [上游许可](LICENSE) · [第三方许可](THIRD-PARTY-NOTICES.md)
