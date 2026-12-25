# Cat Cursor Windows
> **存档说明**：这是第一版“干净重写原生矢量猫”的说明，外观与在线原版差异较大，现已降级为备用方案（[可执行文件](../dist/cleanroom/CatCursorWin.exe)）。主版本已改为直接使用原站 `app.js` 资产的原版引擎包装，请返回[主 README](../README.md)。


把在线站点 [cat-cursor-xi.vercel.app](https://cat-cursor-xi.vercel.app/) 里的“鼠标小猫”逆向后，重新实现成一个**原生 Windows 桌面宠物**：小猫跟着鼠标走，左右中键会拍爪，滚轮会翻跟头，快速晃鼠标会呼噜转圈或转晕，停手不动会坐下睡着，还拖着一颗可以拍飞、抓起再抛出去的毛线球。

![旧版原生矢量重写状态总览](screenshots/contact-sheet.png)

## 直接运行

双击 [CatCursorWin.exe](../dist/cleanroom/CatCursorWin.exe) 即可。

- Windows 10 / 11 x64；约 46 MB；**自包含单文件 .NET 9 程序**，不需要安装 .NET、WebView2、Electron 或浏览器。
- 启动后任务栏**通知区域（系统托盘）**会出现一个橘猫头图标。右键它调整设置或退出；左键单击也会弹出菜单。
- 本 EXE 未签名，首次运行可能会看到 SmartScreen 提示，选择“更多信息 → 仍要运行”即可。
- 不会修改系统鼠标指针：Windows 箭头始终保留，小猫只是始终置顶、鼠标点击可穿透的桌面伙伴。

如果 PowerShell 执行策略拦住了构建脚本，用：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## 它能做什么

| 你的操作 | 小猫的反应 |
| --- | --- |
| 移动鼠标 | 跟着指针走；拉得远时小跑，停下就停 |
| 左键 / 右键 / 中键 | 左爪 / 右爪 / 两只前爪一起拍一下 |
| 按住左键拖动（拖文本、窗口、空白处都行） | 两只前爪伸出去、身体拉长；松手收回 |
| 滚动滚轮 | 原地翻一个跟头 |
| 鼠标在短距离内来回晃 2–3 下 | 呼噜呼噜、冒爱心，转一圈 |
| 更快、更用力地来回晃 | 转晕摔倒、冒星星，几秒后爬起来 |
| 停手不动 | 约 1.5 秒坐下，再趴下，然后睡着冒 Zzz；动一下鼠标就醒来 |
| 点击毛线球 | 把它拍飞；离得太远时猫够不到，需要走近再点 |
| 按住毛线球拖动，再松手 | 抓起毛线球，松手时按拖动速度抛出去，碰到屏幕边缘会弹 |
| 托盘菜单 → 动画预览 | 单独播放左爪、右爪、双爪、翻滚、呼噜、摔倒、伸懒腰、喵叫、趴下睡觉 |

托盘里还能切换**黑猫 / 橘猫**、**大小（0.8×–1.5×）**、**声音开关**、**毛线球显示**、**把小猫叫到鼠标旁**、**开机自启动**（只写当前用户的 `HKCU\...\Run`）和**退出**。

声音完全由程序运行时合成（喵、呼噜、爪垫、翻滚、摔倒），不依赖原站音频文件；像原站一样，系统音量变化目前没有做成全局监听，喵叫由托盘里的“动画预览 → 喵一声”触发。

## 逆向结论（简版）

完整笔记见 [docs/reverse-engineering.md](reverse-engineering.md)，分析用的原站文件在 [research/site/](../research/site/)。

在线站是一个**纯前端、无后端、无 WebGL 的程序化骨骼动画**：

1. 全屏顶层放一个 `pointer-events:none` 的 Canvas，桌面环境下 CSS 隐藏系统箭头。
2. `CatController` 根据鼠标/触控输入做行为状态机（跟随、闲置、点击、拖拽、滚轮、抖动识别等）。
3. `CatClips` 用 16 个姿态函数生成 `CatPose`（身体、头、耳、四腿、尾巴、眼睛、嘴、特效等通道）。
4. `CatRig` 解算 3D 骨架：四腿两段 IK、12 节尾巴链、地面约束、22° 俯仰正交投影，最后用 **Canvas2D 逐帧画矢量图形**，不是 GIF/雪碧图/WebGL。
5. 音效是内嵌在 `app.js` 的 14 段猫用 base64 MP3（Web Audio 播放）；脚本里没有任何 `fetch` / XHR / WebSocket。

关键数据：`app.js` 706,326 字节，SHA-256 为 `3305BF0F2995F1D3FEE572DC7F1DFE07731255032FF63A42FE1A642073837DCF`；样式和动画全在这一份脚本里，另有 `#sheet` 逐帧查看页、`#x` 方形分享页和可显示骨骼的 `Mechanism` 页。

## Windows 实现思路

本实现采用**干净重写**而不是嵌入在线页面：

```text
WH_MOUSE_LL 全局鼠标钩子 + GetCursorPos 兜底轮询
        │ 移动 / 左中右键 / 滚轮（只观察，不拦截；照常 CallNextHookEx）
        ▼
ShakeDetector ──► CatController（状态机：跟手、闲置、爪击、拉伸、翻滚、抖动、睡眠）
        │                 │
        │                 ├─► SynthAudio（运行时合成 WAV → SoundPlayer）
        │                 └─► YarnBall（2D 物理、拖拽、抛掷、屏幕边缘反弹）
        ▼
CatFrame ──► CatRenderer（GDI+ 矢量画猫/球/特效）
        │
        ▼
760×560 32bpp DIB ──► UpdateLayeredWindow(ULW_ALPHA)
        │
        ▼
每像素透明、始终置顶、点击穿透、不抢焦点的桌面层
```

为什么这样分层：

- **点击穿透**：窗口带 `WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`，`WndProc` 对命中测试返回 `HTTRANSPARENT`、对激活返回 `MA_NOACTIVATE`；钩子也不吞事件。所以它不会挡住底下任何窗口的点击，也不会抢走当前程序的输入焦点或输入法。
- **小窗口跟随猫移动**：只创建 760×560 的透明层，以猫为中心移动窗口，比全屏 4K 逐帧上传省很多；猫和毛线球都在同一个局部层里渲染。
- **每像素 alpha**：用 DIBSection + `UpdateLayeredWindow`，边缘抗锯齿干净，不依赖 `TransparencyKey` 的色键抠图。
- **无外部依赖**：不装 NuGet 包、不需要 WebView2/Electron；单文件发布自带 .NET 运行时。
- **可预期**：状态机、抖动识别、毛线球物理、设置存储都在本仓库源码里，方便修改毛色、速度、阈值或增加新动作。

## 与原站 / 原版引擎的差别

- 视觉是**原创的俯视 Q 版矢量猫**，不是原站 3D 感更强的猫模型；动作逻辑和气质相近，但不是像素级复刻。
- 实现了 15 个状态：`Idle, Walk, Run, Sit, LieDown, Sleep, Wake, PawLeft, PawRight, PawBoth, Stretch, Roll, Purr, SpinFall, Meow`。原站的 `loading`（按 L 键转圈加载）以及 `#sheet`、`#x`、假桌面文件没有移植。
- 声音是程序合成的 WAV 短音，不是原站的 MP3 语音包。
- Windows 版保留普通系统指针，更适合桌面日常使用；网页原版把光标本身替换成猫。
- 原站 `app.js` 未见明确开源许可证；若要原封不动地复用它的模型、动作和音频再分发，需要向原作者确认授权。
- **如果你想要的是“原版那只猫，越像越好”**：社区已有 [scorvus99/cat-cursor-windows](https://github.com/scorvus99/cat-cursor-windows)，采用 WebView2 包装原版引擎的路线，README 中声明的 `app.js` SHA-256 与本站抓到的版本一致。本实现没有使用它的代码或二进制，两者是并行路线。

## 验证情况

截至本目录最后一次构建（命令与结果见 [docs/selftest.txt](selftest.txt)、[docs/uitest.txt](uitest.txt)）：

- `dotnet publish` 成功生成自包含单文件 [dist/CatCursorWin.exe](dist/CatCursorWin.exe)。
- **无界面自检 33/33 通过**：抖动识别（软/硬/竖直/直线/慢速）、跟随与 Walk/Run、Idle→Sit→LieDown→Sleep、唤醒、左右中键、拖拽拉伸、滚轮翻滚、呼噜/摔倒恢复、睡觉/伸懒腰/喵叫预览、音效提示、毛线球物理、渲染烟测、合成音效播放。
- **窗口生命周期自检通过**（`--uitest`）：约 1.5 秒内渲染 90+ 帧，`UpdateLayeredWindow` 全部成功，DIB 就绪，`WH_MOUSE_LL` 钩子安装成功（`hookError=0`），窗口扩展样式 `0x80900A8` 包含 `WS_EX_LAYERED(0x80000)`、`WS_EX_TRANSPARENT(0x20)`、`WS_EX_TOOLWINDOW(0x80)`、`WS_EX_NOACTIVATE(0x08000000)`；并导出了实际图层帧 [docs/uitest.png](uitest.png)。
- **环境限制说明**：本次自动化执行时 Windows 桌面会话处于锁屏状态，`cua` 返回 `SESSION_LOCKED`，因此无法在真实可见桌面上人工移动鼠标、点托盘菜单或目视确认点击穿透；上面验证的是发布 EXE 的实际启动/消息循环/钩子安装/图层上传，加上控制器和渲染层的自动化测试。请在解锁后的正常桌面里运行 `dist\CatCursorWin.exe` 做最终手感确认。

## 目录结构

```text
cat-cursor-windows/
├─ dist/CatCursorWin.exe          可直接运行的 Windows x64 单文件 EXE（约 46 MB）
├─ build.ps1                      发布 + 自检 + 预览的一键构建脚本
├─ docs/
│  ├─ reverse-engineering.md      完整逆向笔记（模块、参数、动画表）
│  ├─ selftest.txt / uitest.txt   最近一次自动化测试报告
│  ├─ uitest.png                  窗口生命周期自检导出的实际 760×560 透明图层帧
│  └─ screenshots/                状态总览图 contact-sheet.png、应用图标
├─ research/site/                 抓取的原站 index.html、app.js、可读版 app.readable.js、截图
└─ src/CatCursorWin/
   ├─ Program.cs                  CLI（self-test/uitest/render）与桌面入口
   ├─ CatOverlayForm.cs           透明置顶窗口、钩子接线、托盘、设置、GDI 图层
   ├─ Model.cs                    状态机 CatController、抖动识别数据、毛线球 YarnBall、配置
   ├─ Input.cs                    ShakeDetector、GlobalMouseHook
   ├─ Renderer.cs                 GDI+ 矢量猫/毛线球/特效 + 图标绘制
   ├─ Audio.cs                    运行时合成 WAV 音效
   ├─ PreviewSheet.cs             无界面预览总览图 / 图标生成
   ├─ SelfTest.cs                 无界面自检
   ├─ NativeMethods.cs            Win32 P/Invoke
   ├─ app.manifest / Assets/      清单与内嵌图标
   └─ CatCursorWin.csproj
```

## 自己构建

需要 .NET 9 SDK 和 Windows x64（当前机器已满足）。在 `cat-cursor-windows` 目录执行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

脚本等价于：

```powershell
dotnet publish .\src\CatCursorWin\CatCursorWin.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
  -p:DebugType=None -p:DebugSymbols=false -o .\dist

.\dist\CatCursorWin.exe --selftest .\docs\selftest.txt
.\dist\CatCursorWin.exe --uitest .\docs\uitest.txt
.\dist\CatCursorWin.exe --render .\docs\screenshots\contact-sheet.png
```

> 注意：在 PowerShell 里直接运行 `WinExe` 时最好接到管道（如 `| Out-Null`），否则脚本可能不等它退出就继续执行。

其它辅助命令：

```powershell
.\dist\CatCursorWin.exe --make-icon .\docs\screenshots\icon.png
.\dist\CatCursorWin.exe --help .\docs\help.txt
```

## 设置、隐私与开机启动

- 设置保存在 `%APPDATA%\CatCursorWin\settings.json`（毛色、大小、声音、毛线球显示），损坏或不可写时自动回退默认值，不影响启动。
- 程序**不联网、不上传遥测**；没有内嵌原站任何脚本、图片或音频。
- 单实例互斥量 `Local\CatCursorWin.SingleInstance`，重复启动会提示已运行。
- “开机自启动”默认关闭，只有你在托盘菜单里勾选后才写 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 的 `CatCursorWin` 值；取消勾选即删除该值。
- 退出请用托盘菜单的“退出”；关闭小猫窗口只会被拦截并隐藏到托盘，不会退出进程。

## 已知限制

- 只提供 Windows x64 构建；没有做 ARM64 或 32 位发布。
- 多显示器下按虚拟桌面物理像素坐标工作；本次环境虚拟桌面为 3840×1080，能正常创建/移动窗口，但未在混合 DPI 的多屏环境逐一手工验证。
- 托盘图标和菜单使用 WinForms 原生控件；Windows 10/11 默认可用，极旧系统或第三方开始菜单替换工具可能影响托盘显示。
- 点击穿透依赖分层窗口的扩展样式，这是 Windows 桌面叠加层的标准做法；若被某些全屏独占游戏、反作弊或安全桌面覆盖，属于系统级限制，普通桌面/浏览器/Office/终端不受影响。
- 与所有未签名个人构建一样，部分安全软件可能首次扫描或提示；可以选择用你自己的代码签名证书重新签名。
