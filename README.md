# Cat Cursor Original for Windows

这一版直接使用在线站 `app.js` 里的**原版资产**：同一套骨骼、16 段动画、黑猫/黄猫毛色、14 段原版音效和毛线球模拟，通过 WebView2 在 Windows 桌面上离线运行——就是浏览器里的那只猫。现在还带完整的**打字互动（坐着敲 65% 真键盘 + 头眼跟随落点 + 原版大动作 + 彩蛋）**和**正在输入的文本框避让**。

> **原作者 / Original author：Bitan Paul（Er. Bitan Paul）**
> Cat Cursor 原版猫的设计、模型、动画与动作控制器均由 **Bitan Paul** 创作。
> - GitHub：[@thebitanpaul](https://github.com/thebitanpaul)
> - X（Twitter）：[@thebitanpaul_](https://x.com/thebitanpaul_)
> - 个人作品站：[phiuture.com](https://phiuture.com) · 原版在线体验：[cat-cursor-xi.vercel.app](https://cat-cursor-xi.vercel.app/)
>
> 原站页面当时标注的 X 账号为 `@bitan_builds`（目前无法解析，可能已改名）；作者现在的公开 X 账号是 `@thebitanpaul_`，与其 GitHub 资料里的 Twitter 字段及个人站 `phiuture.com` 的链接一致。本仓库是爱好者制作的**非官方 Windows 离线增强版**，与原版资产相关的版权归 Bitan Paul 所有；原站 `app.js` 未见明确开源许可证，如需再分发或商用原版素材请先联系原作者。

![原版引擎实际渲染帧：双毛色状态总览](docs/screenshots/original-contact-sheet.png)

> 总览图中的每一格都来自最终 EXE 的离线测试输出帧，不是参考图或重绘图。

## 直接运行

**请用桌面上的 `Cat Cursor Original` 快捷方式启动**，或运行安装在普通用户目录下的这一份：

```text
%LOCALAPPDATA%\Programs\CatCursorOriginal\CatCursor-Original.exe
```

不要直接从本项目工作区目录运行 `dist\CatCursor-Original.exe`。当前工作区目录带有 `Low Mandatory Level`（低完整性）标签，从那里启动的进程也是低完整性，Windows 会拒绝它注册托盘图标（`Shell_NotifyIcon` 返回错误 5 / 拒绝访问），表现就是任务栏、折叠区和“设置 → 其他系统托盘图标”里都找不到猫头，同时运行目录也只能回退到工作区。把 EXE 复制到 `%LOCALAPPDATA%\Programs\CatCursorOriginal` 后，进程恢复正常完整性，Explorer 就能登记托盘图标。

更新/安装到普通目录可以运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\original-wrapper\install.ps1
```

它会复制可执行文件并创建/更新桌面快捷方式 `Cat Cursor Original`。如果小猫正在运行，请先从托盘菜单退出，或先结束 `CatCursor-Original.exe` 和 `CatCursor.exe` 再运行。

- 系统要求：Windows 10 / 11 x64；已安装 Microsoft Edge WebView2 Runtime（Win10/11 通常已自带；如果缺少，请安装 Evergreen Runtime，或把 Fixed Version 运行时解压到 EXE 旁边的 `WebView2` 文件夹）。
- 依赖系统自带的 .NET Framework 4.x；不需要打开浏览器、不需要联网。
- 本 EXE 是“启动器 + 内嵌运行时”的单文件形式：运行时放在固定的 `%LOCALAPPDATA%\CatCursorXiWin\run\current`（不可写时依次回退到 `%TEMP%\CatCursorXiWin\run\current`、EXE 旁的 `CatCursorRun\current`，也可以用环境变量 `CATCURSOR_RUNDIR` 指定）。固定路径让内层 `CatCursor.exe` 的路径在每次启动时保持一致，托盘图标在 Windows 设置里的显示/隐藏偏好和 WebView2 缓存才能跨重启保留；正常退出后不删除该目录。测试模式使用单独的 `test-<随机ID>` 目录并在结束后清理；旧版本遗留的 `run\instance-*` 可直接删除。
- 启动后，**右键任务栏通知区域（系统托盘）里的猫头图标**打开菜单；选“退出”才会真正退出。不要关闭黑色窗口——它没有可见窗口，只有猫和毛线球组成的透明叠加层。
- EXE 未做商业代码签名；如果 SmartScreen 提示，选择“更多信息 → 仍要运行”。
- Windows 的普通鼠标箭头会保留，小猫是始终置顶的桌面伙伴，不替换系统指针。
- **换毛色**：右键任务栏通知区域的猫头 → “毛色” → “黑猫”或“黄猫（橘猫）”，立即生效并写入 `CatCursor.ini`，下次启动保持。旧构建里对应的是单选项“切换毛色（黑猫 / 橘猫）”，点一下就会变黄猫，但重启后不记住。
- **如果托盘里找不到猫头**：先确认是从桌面快捷方式或 `%LOCALAPPDATA%\Programs\CatCursorOriginal` 启动（见上文低完整性说明）。从普通目录启动后，新图标通常先被收进任务栏右下角的 **“^”折叠区**，点开就能看到猫头；在 `设置 → 个性化 → 任务栏 → 其他系统托盘图标` 里打开“Cat Cursor 原版小猫”可以把它固定显示。若设置页之前一直开着，需要关掉重新打开（或按 F5 返回再进入）才会刷新列表。新版还可以直接按 **Ctrl+Alt+C**，在鼠标所在位置弹出同一份菜单；启动时也会弹出气泡提示猫头图标的位置。

## 它现在能做什么

这些全部是原站 `app.js` 的原始行为与美术，不是简化模拟：

| 操作 | 猫的反应 |
| --- | --- |
| 移动鼠标 | 按速度切换走 / 跑，跟在指针后面；拉得远时会冲刺跟随 |
| 左键 / 右键 / 中键 | 左爪 / 右爪 / 两只爪一起拍（带原版拍爪音效） |
| 按住左键拖动（拖文件、窗口、选文字都行） | 两只前爪前伸、身体拉长；松手后恢复 |
| 滚动滚轮 | 原地翻一个跟头 |
| 轻轻来回晃鼠标（约 1–1.5 秒内 2–3 个短来回，每次约 50–100 像素） | 呼噜呼噜、转一圈，带原版呼噜音 |
| 更快、更用力地来回甩鼠标 | 转晕摔倒、冒星星，几秒后自己爬起来 |
| 停手不动 | 先坐下，再趴下，最后睡着（Zzz）；动一下鼠标就醒来 |
| 点一下毛线球 | 猫爪把它拍飞 |
| 按住毛线球拖动，再松手 | 抓起来再抛出去，落地滚动、碰到屏幕边缘会反弹；猫靠近时也会用身体把球顶开 |
| 改变系统音量 | 触发“喵”叫（原版音量变化监听） |
| 打字（默认“活跃（完全体）”） | 猫坐在一张**朝向自己的真实 65% 紧凑键盘**后面，用**原版骨骼 IK 的真实前爪**随节奏**左右交替敲键**（右爪 G、左爪 K），落点键金黄高亮；**头和眼睛都会转向当前落点**；键帽从两侧飞出、连击冒“哒哒哒”气泡；不再抖动整只猫。长连击偶尔穿插原版喵叫、翻滚、呼噜转圈、加载 |
| 按 Enter | 双爪立刻轻拍键盘一下，并抛出“↵”键帽 |
| 连按 3 次 Backspace（每次间隔 ≤0.45s） | 坐着冒“？”气泡 |
| 连按 3 次 Space（每次间隔 ≤0.45s） | 双爪轻拍键盘、冒“哇！”气泡和星星（不跳、不抖） |
| 在文本框里打字 | 猫和毛线球自动滑到输入框旁边/上方，不挡住当前输入框和打字特效；停止打字约 2 秒后滑回鼠标附近 |
| 托盘 → “动画预览” | 单独播放原版全部 16 个动作：站立、走路、奔跑、坐下、加载、趴下、睡觉、醒来、左爪、右爪、双爪、转晕摔倒、呼噜转圈、伸懒腰、喵、翻滚 |

托盘菜单（已汉化）还提供：

- **毛色**：黑猫 / 黄猫（橘猫），带勾选状态并记住选择。
- **大小**：75% / 100% / 125% / 150%。
- **打字互动**：关闭 / 轻量 / 活跃（完全体），默认“活跃（完全体）”。选择保存在 `CatCursor.ini` 第 7 行；旧版 5/6 行配置自动兼容，首次加载默认活跃。
- **显示毛线球 / 重置毛线球位置**。
- **音效**：总音量滑块、全部静音、6 组独立开关（喵叫、呼噜、拍爪、毛线球与拉伸、翻滚与摔倒、睡觉）、预览喵叫。
- **显示加载动画、隐藏并暂停、重新加载**。
- **原作者与许可信息**：原作者 Bitan Paul 的在线原版链接、当前 X（@thebitanpaul_）与 GitHub（thebitanpaul）主页、WebView2 许可信息、退出。

设置保存在 EXE 同目录的 `CatCursor.ini`（音量、音效开关、静音、是否显示毛线球、毛色、打字互动档位）；目录只读时修改仅在本次会话生效。旧版 5 行配置会按黑猫 + 活跃打字档兼容读取，保存后升级为 7 行。

## 打字互动（坐姿 65% 真键盘 + 头眼跟随 + 原版大动作 + 彩蛋）

| 黄猫 · 原版真爪敲 G / K，头眼跟随落点 | 黑猫 · 原版真爪敲键与“哇！” |
| --- | --- |
| ![黄猫打字特效实际输出帧](docs/screenshots/typing-fx-orange.png) | ![黑猫打字特效实际输出帧](docs/screenshots/typing-fx-black.png) |

实现拆成三层，互相解耦：

1. **输入节奏（`TypingMonitor.cs`）**：用 Raw Input 键盘（usage 6，`RIDEV_INPUTSINK`）收到系统级按下/抬起，不拦截按键、不需要管理员。只做分类和统计：普通字符/数字/符号/空格计节奏，Enter/Backspace/Space 识别特殊连招，Shift 仍算打字，Ctrl/Alt/Win 组合、方向键、F 键、音量键、自动重复全部忽略。**从不读取、保存、记录具体输入内容**，只保留瞬时的按键集合和计数。
2. **65% 真实键盘与坐姿拍键层（`view.html`，不修改原版 `CatRig` / `CatClips` 素材）**：
   - **完全去掉整身抖动**：没有上下弹跳、没有左右倾斜、没有挤压拉伸。打字时猫处于安静状态（`idle / sit / sleep / lieDown / wake`）才用 `sit` 姿态作为基底，身体、尾巴保持原版坐姿呼吸；其他动作期间完全不叠加打字特效。
   - **真实 65% 紧凑排布、朝向猫猫**：键盘布局与配色参考 [KuroCat 的 65% 布局](https://github.com/qianyiai/KuroCat/blob/main/src/keyboardLayout.ts) 和 [3D 键盘渲染](https://github.com/qianyiai/KuroCat/blob/main/src/keyboard3d.ts)（MIT）：15U × 5 行共 62 个键，真实错位与宽度——Esc + 数字 + `⌫`，Tab + QWERTY，Caps + ASDF + Enter，Shift + ZXCV，Ctrl/Win/Alt/Space/方向键；奶白 PBT 键帽、浅灰功能键、橙色 W/A/S/D/Enter 点缀、深灰三层机身与顶部高光。**整张键盘旋转 180° 面对猫**：空格行离猫最近，字母从猫那一侧看是正的（从我们这侧看是倒的），和 KuroCat 的 cat-facing 方向一致。比第一版缩小约 12%，仍然贴近猫胸和猫爪。
   - **层级：键盘压住下腹，原版真爪通过 IK 踩在键帽上**：前腿完全使用原版骨骼的真实 IK——打字时把两只前腿的目标位置前伸到键盘主键区，抬爪时骨骼把真爪抬回胸前、落爪时回到键帽上；不画假手。渲染时先画完整原版猫，再让键盘覆盖下腹；随后用同一份已求解的真实姿势，只在“键盘顶边以下 + `CatRig.solve` 得到的 knee→paw→toe 腿部轮廓遮罩”内重画原版前腿和爪子。这样手臂从键盘上缘后方伸出，真爪（含原版毛色、橘猫条纹、趾纹和奶白贴纸描边）显示在键帽之上，腹部和爪影不会漏到键盘上，也没有假手。
   - **落点真的在键上**：用 `CatRig.solve` 求前伸休息姿势下原版前爪的真实投影，自动选最近的键作为落点（当前右前爪 **G**、左前爪 **K**，位于主键区）。每拍一下，对应键先变金黄高亮，末段随着真爪落下而真实下沉并出现暖色光圈；抬爪时露出下面的键帽，落爪时真爪压在键帽上。
   - **头和眼睛一起看落点**：每个待拍落点的坐标同时驱动 `eyes.lookX / eyes.lookY` 与头部 `head.yaw / head.pitch / head.roll`，约 55ms 平滑追随；右爪抬向 B 时头向右下转，左爪抬向 M 时头向左下转，双爪时低头看中间；打字期间保持睁眼，停手后随坐姿一起回正。
   - **左右严格交替**：每记入一个正常按键就排入一次拍爪，左、右交替；单次拍爪 0.22 秒（双爪 0.25 秒），最多排队 3 次，连续打字时保持“左—右—左—右”的节奏，停手后最多 3 下就收住。轻量档每键 1 次；活跃档在快速连击时允许一次补 2–3 次拍爪。Enter 和 Space 三连会把队列切成立即双爪敲键。
   - **粒子与气泡**：奶白键帽从猫身体两侧向外飞（不会挡住中间的爪子和键盘），小字母/♪/✦ 上浮淡出，最多同时 18 个；连续打字时冒“哒哒哒 / 哒哒哒！/ 敲敲敲~”气泡；Enter 抛“↵”键帽；Backspace 三连出“？”；Space 三连出“哇！”和星星，都是坐姿上的小提示，不移动整只猫。
   - **随打字出现/收起**：键盘约 0.08 秒淡入，停手约 1.45 秒后淡出；其他动作开始播放时键盘立即隐藏，动作结束后若仍在打字再出现。
3. **原版大动作调度**：
   - **轻量**：不再产生任何原生站姿拍爪动作；只在连续 18 键且冷却（10 秒）结束时触发一声原版 `meow`；不触发翻滚/转圈/加载。
   - **活跃（完全体，默认）**：日常拍爪完全由上面的坐姿层负责；只在连续 10 键且冷却（6 秒）结束时按顺序触发原版大动作 `meow → roll → purr360 → loading → meow → purr360`。大动作播放期间不叠加任何打字抖动/键帽/气泡，画面上就是干净的原始动画；结束后再回到坐姿拍爪。
   - 打字触发永远不会打断你正在进行的点击拍爪、拖拽拉伸、翻滚、转晕、加载或菜单操作；动作队列已有内容、滚轮/按键未结束时直接跳过本次调度，冷却照常计算。打字把睡着的猫叫醒（排入原版 `wake`，画面仍从坐姿拍爪开始）。
   - 不新增任何音效素材；原生大动作仍使用现有原版音效并由原有音量/音效分级开关控制，坐姿拍爪本身不额外发声。

## 输入框避让策略

参考 `E:\Tools\ShareXGit\docs\region-preselection-reuse.md` 中 ShareX 屏幕区域预选的分层 Provider、只缩小不放大、根窗口一致、后台查询和缓存年龄思路，实现为 `InputRegion.cs`：

1. **语义层（UIA）**：后台线程读取 `AutomationElement.FocusedElement`，只接受属于当前前台窗口（子句柄根为前台窗口，或无原生句柄时同进程）的 `Edit` / `Document` / `ComboBox`；只取 `ControlType`、`IsOffscreen`、`BoundingRectangle`，不读取文本或 Value。校验尺寸，并按“只缩小不放大”设置面积/高度上限：Edit 面积 ≤ 48% 所在显示器且高 ≤ 65%；Document 面积 ≤ 30% 且高 ≤ 45%；ComboBox 面积 ≤ 15% 且高 ≤ 300px。超出上限的大编辑器矩形不会被当成输入框，而是进入下一步。
2. **光标行层（Caret band）**：UIA 拿不到或矩形过大时，用 `GetGUIThreadInfo` 的 `rcCaret` 构造光标附近的行带（宽约 340px 的当前行区域，限制在前台窗口与该显示器工作区内）。这样在整窗编辑器、终端、游戏自绘框里也不会因为“整个窗口都是输入区”而把猫赶到屏幕外。
3. **线程与缓存**：UIA/光标查询全部在一个专用后台线程完成，UI 线程只读最新带时间戳的矩形，绝不等跨进程调用；打字期间约每 220ms 请求一次，结果最长 1.9 秒内有效，应用前再次确认真实前台窗口没有变化。换焦点/切窗口后旧矩形立刻失效。
4. **几何推离**：把猫的可见范围（含打字气泡/粒子区和 65% 键盘前缘：左右 ±88px、上 136px、下约 54px，按当前缩放）外扩输入框 14px 作为障碍；在最小位移的四个方向中选一个，并让猫锚点始终留在当前显示器工作区里。当前推离方向具有 70px 滞回，不会在左/右/上/下之间来回跳；输入框大到占据全屏时，选择使残余重叠最小的屏幕边缘贴靠。偏移以约 0.11s 平滑滑出，停手 2 秒后约 0.22s 平滑滑回，不会瞬移。猫的透明图层和毛线球窗口使用同一偏移，点击毛线球仍按偏移后的实际位置命中。
5. **何时生效**：只在打字互动未关闭且最近 2 秒内确实有可计入的打字输入时生效；隐藏/暂停、菜单打开或判断不到输入区域时不推离，猫保持正常的鼠标跟随。

## 这次是怎么实现的

目标不是再画一只猫，而是把浏览器里的渲染与行为原样搬出来：

```text
最终 EXE（单文件启动器）
  └─ 每次运行时在本地解压并启动：CatCursor.exe + WebView2 DLL
       │
       ├─ WinForms 透明置顶叠加窗口（UpdateLayeredWindow，点击穿透、不抢焦点）
       ├─ Raw Input 全局鼠标按键/滚轮 + 光标位置轮询
       ├─ 原版 app.js 中抽出的离线运行时（内嵌在 view.html）
       │    ├─ CatPose / CatRig：骨骼、IK、尾巴、22° 投影、贴纸风矢量渲染
       │    ├─ CatClips：16 个原版姿态函数
       │    ├─ COATS：黑猫 / 橘猫原始配色与程序化花纹
       │    ├─ 毛线球物理模拟
       │    └─ 14 段 base64 MP3 原版音效 + Web Audio 播放
       ├─ 隐藏的 WebView2 离屏画布：按 10ms 节拍驱动 CatController 并导出 PNG 帧
       └─ 托盘菜单 + CatCursor.ini + 系统音量监听
```

- **离线、不加载网站**：渲染所需代码和音频从抓取的原版 [app.js](research/site/app.js) 中抽出，全部写进内嵌页面；CSP 禁止外部脚本/网络资源，宿主还会拦截一切 `http/https` 请求。测试时再用 DevTools 协议强制 WebView2 离线，结果不受影响。
- **原版引擎版本固定**：使用的 `app.js` SHA-256 为 `3305BF0F2995F1D3FEE572DC7F1DFE07731255032FF63A42FE1A642073837DCF`（706,326 字节），与抓取时在线站一致。换版本会被构建脚本拒绝。
- **为什么套 WebView2**：原版动画依赖 Canvas2D、Web Audio 解码、DOM 图像编解码和浏览器事件循环重放；直接用 WebView2 运行抽出的原版运行时，才能做到模型、动作、音色和手感都一模一样（包括原版的三维感投影与橘猫花纹），而不用去手工重写 2000 多行骨骼绘制代码。
- **单文件外包装**：外层的 `Portable.cs` 启动器把内层 WebView2 宿主和 DLL 作为资源携带，运行时落到稳定的 `run\current` 再执行；用命名互斥量防止重复启动，所以交付仍然只是一个约 1.45 MB 的 EXE。
- **中文托盘**：在保持原版渲染与交互逻辑不变的前提下，把原包装的英文托盘菜单和错误提示翻成了中文。
- **更稳的运行目录选择**：原包装每次在 `%TEMP%` 建随机目录并删除；本版改为 `%LOCALAPPDATA%` 优先、TEMP、EXE 同目录的三级回退，稳定复用 `run\current`，并用“实际创建/删除探针子目录”检查可写性，支持 `CATCURSOR_RUNDIR` 覆盖。

## 与上游项目的关系与改动

这个包装方案基于社区项目 [scorvus99/cat-cursor-windows](https://github.com/scorvus99/cat-cursor-windows)（v1.2.1）。它已经解决了“用 WebView2 离屏运行原版引擎 + WinForms 透明叠加层 + Raw Input 手势 + 托盘控制”的关键工程问题；本仓库在其基础上做了以下调整：

1. **原版站资产来源**：使用我们从 `cat-cursor-xi.vercel.app` 实际抓取并校验过哈希的原版 `app.js`，运行时切片逻辑与原项目兼容。
2. **托盘与提示中文化**：毛色、大小、16 个动画预览、毛线球、音效、音量、隐藏/暂停、重载、退出及错误提示全部改为中文。
3. **稳定运行目录与回退**：`%LOCALAPPDATA%\CatCursorXiWin\run\current` → `%TEMP%\CatCursorXiWin\run\current` → EXE 旁 `CatCursorRun\current`，并支持 `CATCURSOR_RUNDIR` 覆盖；`TryRoot` 通过创建/删除探针子目录验证真实可写性。固定 `current` 路径让托盘图标偏好和浏览器资料跨启动保留；外层命名互斥量避免重复启动时覆盖正在使用的文件。测试模式仍使用一次性目录并清理。
4. **可复现构建脚本**：不依赖上游 `Builder.exe` 的临时目录；[original-wrapper/build-original.ps1](original-wrapper/build-original.ps1) 直接校验 `app.js` 和 WebView2 SDK 哈希，切片原版运行时并编译内外两层 EXE，支持 `-Test` 跑完整离线测试。
5. **中文托盘源码与许可说明**：`original-wrapper/src/` 保留可直接编译的 `Pet.cs`、`Volume.cs`、`Portable.cs`、`TypingMonitor.cs`、`InputRegion.cs`、`view.html`；WebView2 SDK 的 LICENSE / NOTICE 仍随产物内嵌，可在托盘菜单查看。
6. **毛色菜单与持久化**：把原来的单一切换项改成“毛色 → 黑猫 / 黄猫（橘猫）”子菜单并显示勾选；选择写入 `CatCursor.ini` 第 6 行，下次启动自动恢复。仍兼容旧的 5 行配置。
7. **托盘图标可靠性与备用入口**：内层程序自带 `cat.ico` 资源（不再只依赖从运行目录提取图标）；启动时弹气泡提示；注册全局热键 **Ctrl+Alt+C** 在鼠标处打开菜单；菜单顶部也会显示当前快捷键是否可用。
8. **普通目录安装脚本**：新增 `original-wrapper/install.ps1`，把 EXE 复制到 `%LOCALAPPDATA%\Programs\CatCursorOriginal` 并创建桌面快捷方式，避免从带低完整性标签的工作区直接运行导致托盘被 Windows 拒绝。
9. **完整版打字互动（坐姿交替敲 65% 键盘）**：新增 `TypingMonitor.cs` 纯节奏状态机、Raw Input 键盘 `RIDEV_INPUTSINK`、托盘“关闭 / 轻量 / 活跃（完全体）”档位与 `CatCursor.ini` 持久化；`view.html` 用原版 `sit` 姿态叠加左右前爪 IK 敲键，**不抖动/弹跳/倾斜整身猫**，且只在安静状态替换渲染、绝不叠到其他动作上；活跃档仅在长连击冷却结束时调度原版 `meow / roll / purr360 / loading` 大动作；支持 Enter、Backspace 三连、Space 三连彩蛋；音效不新增素材。
10. **真实 65% 朝猫键盘 + 原版骨骼真爪层级 + 头眼跟随**：按 KuroCat 的 65% 排布、配色和 cat-facing 方向实现 62 键透视键盘，整体比首版缩小约 12%；键盘画在猫下腹前；打字时通过真实前腿 IK 让原版爪子前伸到主键区 G/K 并抬起/落下，再在“键盘顶边以下 + 腿部轮廓遮罩”内用同一姿势重画原版前腿与爪子，让真爪压在键帽上（不用假手，也避免腹部穿帮）；同时驱动瞳孔与头部 yaw/pitch/roll 一起转向落点。
11. **输入框避让**：新增 `InputRegion.cs`，把 UIA 焦点控件 + `GetGUIThreadInfo` 光标行的分层 Provider、矩形有效性/面积门槛、后台线程与缓存年龄、带滞回的平滑推离算法接到实际绘制位置和毛线球命中位置上。
12. **启动器修复与托盘身份稳定**：`Portable.cs` 的 `TryRoot` 实际创建并删除探针子目录，可写性判断正确；正常运行改用固定 `run\current` 路径（外加启动器互斥量），避免每次随机 `instance-*` 路径导致托盘图标的显示偏好、`NotifyIconSettings` 条目和 WebView2 缓存无法复用。

原版猫的设计、模型、动画与动作控制器的作者是 **Bitan Paul（Er. Bitan Paul）**：GitHub 主页 [github.com/thebitanpaul](https://github.com/thebitanpaul)，当前 X 主页 [x.com/thebitanpaul_](https://x.com/thebitanpaul_)，个人站 [phiuture.com](https://phiuture.com)。他的 GitHub 上有 50+ 个公开仓库，但没有检索到公开的 Cat Cursor 源码仓库；原版 Cat Cursor 的在线体验见 [cat-cursor-xi.vercel.app](https://cat-cursor-xi.vercel.app/)，原站页面上当时链接的 X handle 是 `@bitan_builds`（目前已无法解析，可能已更名）。原站 `app.js` 中未见明确的开源许可证；本目录只是把抓到的原版脚本用于 Windows 离线体验与个人学习，若要再分发包含原版资产的成品，请先向原作者确认授权。WebView2 SDK 的再分发条款见内嵌的 LICENSE / NOTICE。

## 验证情况

最新构建通过 `original-wrapper/build-original.ps1 -Test` 的两组测试：

**A. 核心单元测试 28/28 通过**（[docs/typing-core-selftest.txt](docs/typing-core-selftest.txt)）：

- 三档行为：关闭不出脉冲；轻量只唤醒、不在原生层产生拍爪，长连击只出 `meow`；活跃在原生层**绝不产生站姿 `pawLeft/pawRight/pawBoth`**，随长连击解锁 `roll / purr360 / loading` 大动作并遵守 6 秒冷却。
- Enter 与 Space 三连产生供坐姿层立即双爪轻拍的标志（无原生站姿动作）、Backspace 三连产生 `?` 标志、Ctrl/Alt/Win 组合忽略、Shift 字符计数、自动重复忽略、方向键/F 键/音量键忽略、按键超时清理。
- 避让几何 8 个场景：无重叠、上/下/左推离、最小位移、方向滞回、贴边、全屏大障碍、多屏负坐标。
- 后台 UIA/caret 线程可正常启动、请求并退出。

**B. 原版引擎离线测试通过**（约 1 分钟，[docs/original-selftest.log](docs/original-selftest.log)）：

- WebView2 离线模式启动成功（`Network.emulateNetworkConditions offline`），没有发出外部请求。
- **14/14 段原版音效**在离线状态下成功解码并运行；收到 10 类音效事件并通过 Web Audio 分析器确认有音频信号输出。
- **黑猫 16 个状态、黄猫 16 个状态全部触发**；毛线球拖拽（`Yarn grip verified: True`）、桌面左键拖动拉伸（`Desktop grip verified: True`）、前后层级和防误抓均通过。
- **坐姿 65% 键盘、原版真爪与头眼跟随双毛色验证通过**：测试向宿主→页面协议注入连续打字脉冲、Enter、Backspace 三连、Space 三连，并在隔离间隔注入单键以检查左右爪交替；日志出现 `Typing FX verified`、`Typing special verified`、`Typing keyboard verified`、`Typing keys legFL=G@r2:140.9,159.63 legFR=K@r2:110,159.63 pawFL=142,164 pawFR=110,163` 和 `black/orange typing FX verified: True`。人工检查了实际输出帧：`orange-frame1161.png`、`orange-frame1164.png`（原版真爪左右轮流抬起，对应 G / K 键金黄高亮，头和眼睛随落点转向）、`orange-frame1188.png`（“哒哒哒！”气泡 + 真爪敲键）、`black-frame1140.png`（黑猫真爪按在键帽上 + “哇！”）；确认键盘比首版小约 12%、在下腹前，前腿为原版骨骼 IK 与原版像素重绘，真爪干净地压在键帽上方，没有假手、腹部残影或穿模，整身也没有位移/倾斜。上方两张截图就是测试输出帧。
- **托盘注册诊断**：从工作区直接启动时进程完整性为 Low（`S-1-16-4096`），`Shell_NotifyIcon` 返回拒绝访问；复制到 `%LOCALAPPDATA%\Programs\CatCursorOriginal` 启动后进程为正常完整性，Explorer 自动在 `HKCU\Control Panel\NotifyIconSettings` 写入 `CatCursor.exe` 的条目（Tooltip 为“Cat Cursor 原版小猫 · 右键或 Ctrl+Alt+C”，`IsPromoted=1`）。系统不需要手写注册表项。
- **鼠标/键盘 Raw Input**：鼠标（usage 2）与键盘（usage 6）分开注册，失败会弹窗给出错误码；宿主消息已拆分为 `RAWMOUSE` 与 `RAWKEYBOARD` 分别解析；离线测试覆盖拍爪、滚轮翻滚、桌面拖拽拉伸、毛线球抓取与窗口层级链路。

**环境限制**：本轮的 Windows 桌面已解锁，但 CUA 报告 `systemInput=false`，无法由自动化发送真实全局键盘/鼠标输入；因此**真实物理键盘连续打字的手感、真实鼠标点击/拖拽/滚轮（包括之前反馈的触发问题）和实际应用里的 UIA 输入框避让**还没有做过真人操作验证。上面的自动验证覆盖了节奏逻辑、渲染层、原版动作链路、避让算法与后台线程；安装后请实际敲几个字、点几下鼠标确认；如果鼠标 Raw Input 注册在你的环境里失败，会直接弹出带错误码的提示框，而不是静默失效。

## 目录结构

```text
cat-cursor-windows/
├─ dist/
│  ├─ CatCursor-Original.exe       构建产物（原版引擎 + 毛色记忆 + 打字互动 + 输入框避让）；请用 install.ps1 复制到普通目录后运行
│  └─ cleanroom/CatCursorWin.exe   旧版原生矢量重写（仅作备用/对比）
├─ original-wrapper/
│  ├─ build-original.ps1           校验哈希 → 切片原版 app.js → 编译 → 可选离线测试
│  ├─ install.ps1                  复制到 LocalAppData 普通目录并创建桌面快捷方式
│  ├─ build/sdk.zip                缓存好的 WebView2 SDK 1.0.2903.40（可离线重建）
│  ├─ tests/
│  │  ├─ TypingCoreTests.cs        打字节奏与避让算法单元测试（28 项）
│  │  └─ run-core-tests.ps1        编译并运行单元测试
│  └─ src/
│     ├─ Pet.cs                    内层 WebView2 宿主 + 托盘 + Raw Input + 避让接线
│     ├─ TypingMonitor.cs          纯打字节奏状态机（档位/连击/冷却/彩蛋）
│     ├─ InputRegion.cs            UIA 焦点输入框 / 光标行 Provider + 推离算法
│     ├─ Volume.cs                 系统音量变化读取
│     ├─ Portable.cs               单文件启动器（三级运行目录回退 + 真实写入探测）
│     ├─ view.html                 WebView2 画布宿主（原版引擎 + 65% 朝猫键盘/头眼跟随层）
│     └─ cat.ico                   应用图标
├─ docs/
│  ├─ original-contact-sheet.png   原版引擎实际输出帧总览（上方图片）
│  ├─ typing-fx-orange.png / typing-fx-black.png  打字特效实际输出帧
│  ├─ typing-core-selftest.txt     28 项核心单元测试报告
│  ├─ original-selftest.log        最终 EXE 的完整离线引擎测试日志
│  ├─ reverse-engineering.md       在线站逆向笔记（含原版实现原理）
│  ├─ clean-room-native.md         旧版说明存档
│  └─ selftest.txt / uitest.*     旧版自测报告
├─ research/site/                  原站抓取：index.html、app.js、app.readable.js、home.png
├─ build.ps1 / src/CatCursorWin/   旧版干净重写的构建与源码（备用）
└─ README.md
```

## 自己构建原版引擎版

需要 Windows 10/11 x64、.NET Framework 4.x 的 `csc.exe`（系统自带）、`powershell.exe`；构建只需一次 WebView2 SDK（当前已缓存在 `original-wrapper/build/sdk.zip`，也可自动下载并校验哈希）。

```powershell
cd cat-cursor-windows
powershell -NoProfile -ExecutionPolicy Bypass -File .\original-wrapper\build-original.ps1 -Test
```

脚本会：

1. 校验 `research/site/app.js` 的 SHA-256 是否为 `3305BF0F…37DCF`。
2. 校验/解压 WebView2 SDK `1.0.2903.40`，核对哈希 `EF128016…2AD74`。
3. 从 `app.js` 切片出原版 rig / clips / coats / 毛线球 / 音频运行时，注入 `view.html`。
4. 用系统 `csc.exe` 编译内层 `CatCursor.exe`（含 UIAutomation 引用并内嵌 `cat.ico`）与外层 `CatCursor-Offline.exe`，输出到 `dist\CatCursor-Original.exe`；如果旧文件正在运行被占用，则自动写到 `dist\CatCursor-Original-New.exe`（也可以用 `-OutputPath` 指定新文件名）。
5. 加 `-Test` 时先运行 `tests\run-core-tests.ps1`（28 项打字/避让测试），再在 `original-wrapper/build/test-run/` 运行 `--test`（双毛色 16 状态、音效、拖拽、毛线球、打字 FX 与特殊键 FX），任何一项失败都会以非零退出码结束。

构建完成后更新已安装版本：

```powershell
# 先从托盘退出正在运行的小猫（或手动结束 CatCursor-Original.exe 和 CatCursor.exe）
powershell -NoProfile -ExecutionPolicy Bypass -File .\original-wrapper\install.ps1
```

然后双击桌面上的 `Cat Cursor Original` 快捷方式。

## 旧版：原生矢量重写（备用）

第一版不使用浏览器运行时，完全用 C#/GDI+ 重画了一只俯视 Q 版猫。它更小、更快、自己可控，但外观和原版差距明显，所以现在只作为备用保留：

- 旧版 EXE：[dist/cleanroom/CatCursorWin.exe](dist/cleanroom/CatCursorWin.exe)
- 旧版说明：[docs/clean-room-native.md](docs/clean-room-native.md)
- 旧版源码：[src/CatCursorWin/](src/CatCursorWin/)、构建脚本 [build.ps1](build.ps1)

如果你只是想要原版那只猫，直接双击桌面上的 `Cat Cursor Original` 快捷方式（或运行 `%LOCALAPPDATA%\Programs\CatCursorOriginal\CatCursor-Original.exe`）就好；不要从工作区的 `dist` 目录直接启动，否则托盘图标会被 Windows 的低完整性策略拦住。
