# Rayburst Speed Float

**简体中文** | [English](README.en.md)

![platform](https://img.shields.io/badge/platform-Windows-blue)
![framework](https://img.shields.io/badge/.NET%20Framework-4.0%2B-512BD4)
![license](https://img.shields.io/badge/license-MIT-green)

给 [Rayburst](https://github.com/AnInsomniacy/rayburst)（Motrix Next 的后继项目）用的置顶速度折线浮窗。

下载时盯着主窗口看，数字一跳就以为在提速，于是忍不住一直盯——这个浮窗把速度画成历史曲线，并给出趋势判断，扫一眼就够了，不用守着窗口。

![浮窗](assets/widget.png)

![设置面板](assets/settings.png)

## 特性

- **滚动折线**：每秒采样一次，时间窗可切 1 / 5 / 10 / 30 分钟
- **空闲降频**：没有任务且速度为 0 时，轮询从 1 秒降到 4 秒一次（实测 CPU 从约 0.4% 降到约 0.16% 单核）；空闲期间的空档会按秒补零样本，时间轴和「近 N 分」不受影响
- **趋势箭头**：近 5 秒均值对比前 10 秒均值，变化超过 ±8% 显示 ▲ / ▼，否则 →
- **均速参考线**：窗口内平均值用点线标出，配合底部「均 / 峰 / 实际覆盖时长」
- **纵轴自动收敛**：峰值向上取 1 / 2 / 5 / 10 的整数刻度并留 18% 余量；峰值回落时缓慢降挡，避免曲线因抖动反复跳变
- **配色跟随 Rayburst**：读取它的 `colorScheme`（rayburst / amber / space / mint / rose / coral / glacier / evergreen / graphite / sakura）、`customColorScheme` 与 `theme`，改动后约 1 秒内同步，不用重启；`theme` 为 `auto` 时跟随 Windows 的应用深浅色设置
- **界面语言跟随 Rayburst**：读取它的 locale（uto 时取系统语言），支持简体中文 / 繁体中文 / 英文，其余语言回落到英文；改完约 1 秒内切换，同样不用重启
- **置顶无边框**：可拖动，位置与偏好都会记住
- **单实例**：重复双击不会再开第二个浮窗，而是把已有浮窗唤到前台并闪一下边框作提示
- **自绘设置面板**（右键）：时间窗、不透明度 70–100%、上传速度开关、开机自启、退出
- **断连不误报**：取数在后台线程进行，连续 3 次失败才切到离线状态，单次请求超时不会闪出错误文字；离线时顶部显示「—」、保留最后一段曲线，并区分「未运行」（连不上）和「无响应」（超时）
- **状态提示**：Rayburst 关闭时显示「Rayburst 未运行」，曲线保留最后一段

## 环境要求

- Windows 10 1803+ / Windows 11（自带 .NET Framework 4.8），更老的系统需要 .NET Framework 4.0 以上
- 已安装并运行 Rayburst 4.x

## 快速开始

1. 下载 `RayburstSpeedFloat.exe`
2. 双击运行，屏幕右下角出现浮窗
3. 若显示「Rayburst 未运行」，确认 Rayburst 已启动即可，不需要任何配置

首次运行会在 `%APPDATA%\RayburstSpeedFloat\` 生成 `settings.ini`。

## 用法

- **左键拖动**：移动位置
- **右键**：打开设置面板，点到别处或按 Esc 关闭
- **退出**：设置面板最下方「退出浮窗」

不写注册表，不装服务。唯一会改系统的地方是你在面板里勾选「开机自动启动」时写入当前用户的 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`。卸载 = 删掉 exe，再删 `%APPDATA%\RayburstSpeedFloat\`。

## 工作原理

Rayburst 内嵌 [aria2-next](https://github.com/AnInsomniacy/aria2-next) 作为下载引擎，默认在 `127.0.0.1:29100` 暴露 aria2 的 JSON-RPC 接口。本程序：

1. 从 `%APPDATA%\dev.aninsomniacy.rayburst\config.json` 读取 `rpcListenPort` 和 `rpcSecret`
2. 轮询 `aria2.getGlobalStat` 取 `downloadSpeed` / `uploadSpeed` / `numActive`：有任务时每秒一次，空闲时 4 秒一次
3. 把样本留在内存里画成折线

同一轮轮询里还会检查 `config.json` 的修改时间，变了就重读 `colorScheme` / `customColorScheme` / `theme` / `locale`，重算配色与文案——所以你在 Rayburst 里换主题或语言，浮窗一两秒内跟着变。

端口和密钥都是运行时读的，你在 Rayburst 里换了也不用改这里。

**隐私**：只访问 `127.0.0.1`，不联网、不写日志、不上报任何数据。速度样本只存在内存中，关掉即清空。

## 从源码构建

用 .NET Framework 自带的编译器，无需安装 SDK：

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" `
  /target:winexe /optimize+ /win32icon:RayburstSpeedFloat.ico /out:RayburstSpeedFloat.exe `
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll SpeedFloat.cs
```

产出是单个 exe（约 80 KB，含多尺寸图标），不依赖任何第三方 DLL。

想改外观的话：配色默认跟随 Rayburst（主色 + 深浅），层次色由 `Palette.From(accent, dark)` 从主色推导，想写死就在 `ApplyPalette` 里跳过配置读取；尺寸和字号是 `FloatWindow` 顶部的常量（`W` / `H` / `PadX` / `Radius` 与几个 `Font` 字段），趋势判定阈值在 `Trend()` 里。

## 仓库结构

```
SpeedFloat.cs            单文件源码（浮窗 + 自绘设置面板）
RayburstSpeedFloat.ico   应用图标（16–256 px 多尺寸）
assets/icon.png          图标预览；assets/make_icon.py 是生成脚本
RayburstSpeedFloat.exe   预编译产物
assets/widget.png        浮窗截图
assets/settings.png      设置面板截图
```

## 已知限制

- 只显示**全局**合计速度，没有单任务曲线（需要额外轮询 `aria2.tellActive`）
- 窗口尺寸固定 300×122，不支持缩放
- 历史只在内存里，重启即清空，不落盘
- 跟随的是**主色和深浅**：主色取自 Rayburst 的配色种子；背景、边框、文字等层次色是按主色推出来的近似值，不是 Material 3 的完整 HCT 色调表，所以深浅层次和 Rayburst 主窗口不会像素级一致
- 仅适配 Rayburst：依赖它的 `config.json` 字段以及默认启用的本地 RPC
- 界面语言只覆盖简体中文 / 繁体中文 / 英文三种；Rayburst 的其余语言会回落到英文
- exe 未做代码签名，别人首次运行可能被 SmartScreen 拦一次（「更多信息」→「仍要运行」）

## 致谢

- [Rayburst](https://github.com/AnInsomniacy/rayburst) — 下载管理器本体，本项目的浮窗配色沿用它的主题色
- [aria2-next](https://github.com/AnInsomniacy/aria2-next) — 提供数据来源的 RPC 接口

## License

MIT

Copyright (c) 2026 Rechalliberalexmoll
