# Cat Cursor 在线站点逆向笔记

采集日期：2026-12-25。目标：`https://cat-cursor-xi.vercel.app/`。

本目录的 `research/site/` 保存了原始页面、脚本和截图；本笔记中的行号来自把 `app.js` 用 Prettier 展开后的分析副本（`research/site/app.readable.js`，只把超长 base64 字面量换成了占位符）。

## 1. 一句话结论

它不是一个 GIF / 雪碧图宠物，而是一个**纯前端、无后端、无 WebGL 的程序化骨骼动画**：

1. 网页全屏顶层放一个 `pointer-events:none` 的 Canvas，CSS 只在桌面鼠标环境隐藏原生指针。
2. 鼠标/触控事件交给 `CatController` 状态机；它计算跟随、点击、拖拽、滚轮、抖动和发呆/睡觉。
3. 每个状态由 `CatClips` 里对应的**姿态函数**按时间生成一份含 15 个关节/通道组的 `CatPose`。
4. `CatRig` 把姿态解成三维骨架：四腿两段 IK、身体/头部朝向、12 节尾巴链和地面约束；再按 22° 俯仰做正交投影，最后用 Canvas2D **逐帧画矢量形状**（不是预渲染图片）。
5. 声音是内嵌在 `app.js` 里的 base64 MP3，由 Web Audio 解码播放；完全没有任何 `fetch` / XHR / WebSocket 请求。

## 2. 采集证据

| 项目 | 结果 |
| --- | --- |
| HTML | `index.html`，30,783 字节；只引用一个脚本 `app.js` 和 Google Fonts 的 Figtree 字体 |
| 脚本 | `app.js`，706,326 字节，8 个物理行，单个打包后的 IIFE；无 source map（`app.js.map` 返回 404） |
| SHA-256（app.js） | `3305BF0F2995F1D3FEE572DC7F1DFE07731255032FF63A42FE1A642073837DCF` |
| 页面截图 | `research/site/home.png`（无头 Chrome，1280×820）；截到的是带动画的黑色猫、右侧毛线球和底部动作演示栏 |
| 其它探测 | `robots.txt`、`package.json`、`manifest.json`、`favicon.ico` 均 404；没有其它脚本注入 |
| 关键词计数（app.js） | `WebGL` 0；`getContext(` 1；`fetch(` 0；`XMLHttpRequest` 0；`WebSocket` 0；`AudioContext` 2；`requestAnimationFrame` 3；`pointerdown` 11；`addAnimal(` 5 |

一个值得注意的巧合：社区里的 Windows 移植项目 `scorvus99/cat-cursor-windows` 在 README 中声明的受支持 `app.js` SHA-256 与本目录抓到的完全一致，可以作为“这份脚本确实是在线原版”的旁证。

## 3. 页面骨架（HTML + CSS）

- `html.live, html.live * { cursor: none !important }` 只在 `(any-pointer: fine)` 下生效，所以桌面浏览器里看不见系统箭头，猫自己就是指针。
- 两个全屏固定 Canvas：`#cat`（z-index 10，主画面）和 `#over`（z-index 13，覆盖层），都是 `pointer-events:none`。输入事件监听挂在 `window` / `document` 上，不依赖 DOM 命中。
- 三个视图通过 hash 切换：
  - `#play`：主页，底部 11 个动作演示按钮（Move / Left click / Right click / Middle click / Drag yarn / Load / Scroll / Volume / Shake gently / Shake hard / Rest）。
  - `#sheet`：逐帧查看器。它不是读取静态图，而是按 32/16/… 个采样时刻调用同一套姿态函数，把每一帧画到小 Canvas 上。
  - `#x` / `#x-sheet` / `#x-mechanism`：把页面塞进 1:1 正方形并加“Play / Sprite sheet / Mechanism”页签，用于社交平台发布；`Mechanism` 可显示骨骼（`Show bones`）。
- 首页还有可拖拽的假桌面文件图标（`meow.txt` 等）和一个带独立物理模拟的毛线球，属于演示层，不是猫骨骼本体的一部分。
- 响应式与 DPR：Canvas 宽高按 `devicePixelRatio` 放大（`JA(...)` 辅助函数），CSS 尺寸不变；低高度窗口切换成紧凑布局。

## 4. app.js 的内部结构

把 `app.js` 展开后，可以看到 5 个连续的功能段（行号是展开后的近似边界）：

| 段 | 约行号 | 职责 |
| --- | --- | --- |
| `CatPose` | 3–44 | 定义/复制/合并/线性插值姿态。默认姿态包含 `root`、`pelvis`、`chest`、`head`、`earL/R`、`legFL/FR/BL/BR`、`tail`、`eyes`、`mouth`、`spinner`、`shadow`、`fx`；对 yaw/roll/pitch/tail.phase 做角度环绕插值。 |
| `CatRig` | 45–2110 | 骨架求解 + 投影 + Canvas2D 矢量绘制 + 特效。导出 `solve`、`draw`、`project`、`ANIMALS`、`COATS`、`ELEVATION` 等。 |
| `CatClips` | 2111–3049 | 16 个姿态函数动画片段（表见下）及步幅、`meowAt`、`stretchAt` 等辅助。 |
| 扩展动物模块 | 3050–5978 | 用 `CatRig.addAnimal()` 注册更多动物：狗（brown dog / pug / dachshund）、仓鼠、兔子；也带各自的叫声/动画覆盖。界面上以灰色“coming soon”显示，实际没有启用。 |
| `CatController` | 5979–7512 | 行为状态机、跟手、闲置、爪击、拉伸、抖动识别、翻滚、加载、喵叫；`Shake` 笔画识别器；`TUNE` 调参表。 |
| 应用/音频/UI | 7513–9633 | base64 音频与 Web Audio 播放、音量 HUD、毛线球物理、假桌面文件、拖动/重命名/菜单、Sprite sheet / bones 查看器、hash 路由与 rAF 主循环。 |

`app.js` 里嵌入的猫语音效字段共 14 个：`meow1`–`meow4`、`mew1`–`mew2`、`pat`、`pats`、`rub`、`drop`、`fall`、`roll`、`purr`、`sleep`；另有狗、仓鼠、兔子的语音数据也打在同一份脚本里。

## 5. 每帧数据流

```text
mousemove / pointerdown / wheel / keydown / touch
        │
        ▼
  CatController（行为状态机 + Shake 识别 + TUNE 阈值）
        │  当前状态名 + 归一化进度 t + 辅助参数（如 paw 目标、roll 方向）
        ▼
  CatClips.clips[state].pose(t)            ← 纯函数式姿态生成
        │  CatPose（约 15 组骨骼通道）
        ▼
  CatRig.solve(pose)                       ← 四腿 IK、尾巴链、地面碰撞
        │  三维世界点
        ▼
  CatRig.draw(ctx, pose, options)          ← 22° 俯仰正交投影 + 轮廓/条纹/眼睛/胡须
        │
        ▼
  #cat Canvas (2D context, DPR 放大)       ← requestAnimationFrame，dt 上限 50 ms
```

主循环里 `requestAnimationFrame` 的 `dt = Math.min((now - last) / 1000, 0.05)`，所以即使掉帧，动画也不会一次跳太远。

## 6. 姿态动画（CatClips）

`cat` 基础片段表（`CatClips` 注册处）：

| 片段 | 时长 | 帧数 | 循环 | 说明 |
| --- | ---: | ---: | --- | --- |
| `idle` | 4 s | 32 | 是 | 站立待机 |
| `walk` | 0.72 s | 16 | 是 | 走，带动步幅 `strideLength` |
| `run` | 0.44 s | 12 | 是 | 跑，步幅更大 |
| `sit` | 4 s | 32 | 是 | 坐下 |
| `loading` | 3.2 s | 32 | 是 | 加载转圈/头顶 spinner，按 `L` 或按钮触发 |
| `lieDown` | 2.1 s | 32 | 否，→ `sleep` | 趴下 |
| `sleep` | 3.6 s | 32 | 是 | 睡觉，带 Zzz/呼吸 |
| `wake` | 2.8 s | 42 | 否，→ `idle` | 醒来/伸懒腰 |
| `pawLeft` | 0.42 s | 16 | 否，→ `idle` | 左爪，带 `hit` 命中时刻和 `reach` 目标 |
| `pawRight` | 0.42 s | 16 | 否，→ `idle` | 右爪 |
| `pawBoth` | 0.52 s | 20 | 否，→ `idle` | 双爪 |
| `spinFall` | 3.6 s | 48 | 否，→ `idle` | 转圈摔倒，眼睛变晕、冒星星 |
| `purr360` | 2.6 s | 40 | 否，→ `idle` | 呼噜转一圈，带爱心/震动 |
| `stretch` | 2.8 s | 24 | 是 | 前爪前伸、身体拉长（拖动时保持） |
| `meow` | 1.1 s | 28 | 否，→ `idle` | 张嘴喵叫，带 MEOW 气泡 |
| `roll` | 0.64 s | 24 | 是 | 翻滚 |

狗、仓鼠、兔子会用自己的 `own[animal][clip]` 覆盖其中一部分函数，所以同一套触发器能驱动不同动物。

## 7. CatRig：它看起来像 3D，但其实是 Canvas 2D

- **投影**：`CatRig.ELEVATION = 22°`。投影函数 `project(o)` 计算 `x = o.x`，`y = o.z * sin(22°) - o.y * cos(22°)`，同时保留 `depth = o.z * cos(22°) + o.y * sin(22°)` 用于前后绘制顺序。也就是说猫在一个有纵深的“斜俯视地面”上运动，而不是平面旋转贴图。
- **骨架尺寸**：`skull: [26, 20, 21.5]`，`thigh: 11.5`，`shin: 11`，`upper: 10.5`，`fore: 10.5`，`tailN: 12`，`tailLen: 52`，`outline: 3.1`。这是它体型比例和“贴纸白边”的来源。
- **身体**：`root` 的 yaw/pitch/roll/squash 控制整体朝向和压扁；`pelvis`、`chest`、`head` 在世界空间中累加；头部用 `head: 0.8`、`headPull: 0.85` 从胸部向头部中心拉。
- **四条腿**：每条腿从髋/肩到目标落脚点，用**两段骨反向运动学**（大腿 + 小腿 / 上臂 + 前臂）求解膝盖位置；膝盖弯曲方向由地面法线和侧向向量约束，抬腿量 `curl` 影响脚掌朝向。这就是它走/跑/坐下/趴下时不像简单正弦摆腿的原因。
- **尾巴**：12 节链式求解。每节带 `lift / side / curlUp / curlSide / wave / phase / ground`；地面约束防止尾巴穿到地板下；波从根部向尾尖传播。
- **绘制**：`CatRig.draw` 把解出的骨架点和局部轮廓画成圆润的填充 + 描边路径（`lineJoin=round`），外层是贴纸白边，里面叠加毛色/橘猫虎斑/眼睛/高光/胡须/腮红等；`drawFx` 负责 Zzz、星星、爱心、冲击线等屏幕层特效。
- **眼睛**：`eyes.open/lookX/lookY/happy/dizzy/phase` 直接控制开合、看的方向、开心眯眼和转晕；黑猫是黄圈眼，橘猫是奶油色眼白。
- **配色**：`COATS` 里黑猫 `fur=#050505`、`rim=#414141`、`eye=#EAB73C`；橘猫 `fur=#EE8E35`、`rim=#B4520F`、`eye=#FFF3D6`、虎斑 `#C55F14`。网页上还有狗/仓鼠/兔子的灰色预览按钮。

## 8. CatController：行为逻辑与调参

`TUNE` 是控制器里的集中调参表。下表是源码中的值（单位是它缩放/世界坐标下的抽象单位，不等同于 CSS 像素）：

| 参数 | 值 | 作用 |
| --- | ---: | --- |
| `walkOn` / `walkOff` | 20 / 9 | 从静止进入/退出 walk 的速度阈值（带迟滞） |
| `runOn` / `runOff` | 185 / 130 | 进入/退出 run 的速度阈值 |
| `walkRate` / `runRate` | 3.5 / 4.6 | 步频系数 |
| `stretch` | [1.32, 1.8] | 拖拽拉伸的长度/幅度 |
| `sitAfter` | 1 s | 停止后多久坐下 |
| `sleepAfter` | 2.2 s | 趴下/睡着的等待 |
| `wakePx` / `runWakePx` | 5 / 26 | 指针移动多少唤醒/惊醒 |
| `hard.strokes` / `within` / `len` / `speed` / `each` / `even` | 4 / 1 s / 55 / 1100 / 420 / 0.25 | 快速抖动的“硬”判据：4 个笔画、1 秒内、每笔足够长、平均速度够高、长度比较均匀 |
| `soft.strokes` / `within` / `lenMin..lenMax` / `durMin..dur` / `speedMin..speed` / `even` / `grow` | 3 / 2.6 s / 7..200 / 0.06..0.36 s / 40..1100 / 0.3 / 1.5 | 慢一点抖动的“软”判据 |
| `straight` / `cooldown` | 1.27 / 1.2 s | 抖动笔画要近似一条直线；触发后冷却 |
| `roll.px` / `quiet` / `finish` / `up` | 250..4500 / 0.16 s / 3.3 s / 0.9 | 滚轮累计位移、安静窗口和翻滚参数 |
| `tapMs` / `longPressMs` / `slop` | 260 / 480 / 10 | 触屏轻点/长按/滑动阈值 |

行为映射：

- **跟随**：控制器把指针位置换算到猫的世界坐标，计算朝向、速度和步态状态（idle/walk/run）；`run` 时用更大的步幅和步频。如果指针一次跳得太远（> `jumpPx=150`），会重置抖动/历史轨迹，避免“瞬移”被误判成抖动。
- **点击**：左/右/中键（触屏对应轻点/长按/三指）映射到 `pawLeft` / `pawRight` / `pawBoth`。点击会排入短队列，快速连点时会做交替/合并；`hit` 时刻同时触发声音和冲击线。
- **拖拽**：按住拖动时进入 `stretch`，两只前爪前伸、身体拉长；松手回到 idle。
- **滚轮**：轮子位移累加到 `roll` 输入（带方向和速率），在安静窗口内触发 `roll`；网页版还会根据 `roll` 音效循环做滚动声。
- **抖动**：`Shake` 类把指针轨迹拆成往返“笔画”，对长度、时长、均匀度、直线度和速度做判定；软抖动 → `purr360`（呼噜转圈），硬抖动 → `spinFall`（转晕摔倒）。
- **闲置**：指针不动后 `idle → sit → lieDown → sleep`；`wake` 是回 idle 的过渡动作。睡觉时 `sleep` 音效循环会淡入。
- **加载**：`L` 键或 Load 按钮进入 `loading`（约 4 秒演示窗口）。
- **喵叫**：系统音量键（VolumeUp/Down/Mute）或音量 HUD 改变会触发 `meow`；黑猫/橘猫会用不同的播放速率微调音高。
- **毛线球**：球的运动在页面应用层单独模拟（重力、滚动、弹跳、线头拖拽）；猫爪命中检测会计算猫和球的距离，命中后把球推开；按住球拖动进入 `stretch`，松手把球抛出去。

`CatController` 通过事件把状态外发给音效/UI：`state`、`hit`、`meow`。`CatRig` 另外发出 `state` 事件回调，用于驱动对应音效循环和切换。

## 9. 音频

- 14 个猫用音频（4 个大喵、2 个小喵、pat/pats、rub、drop、fall、roll、purr、sleep）以 base64 MP3 存在 `JV` 对象中。
- 首次用户手势时创建 `AudioContext`，`decodeAudioData` 解码；每次播放新建 `AudioBufferSourceNode + GainNode`。
- 叫声有随机 `playbackRate` 抖动；黑猫速率 1.06、橘猫 0.88（音色粗细）；喵叫分 loud 和 soft 两档，部分 big meow 会在 `again` 延迟后再接一声。
- 长音有 `loops` 循环区间：`roll [0.1, 0.46]`、`purr [0.1, 8.03]`、`sleep [0.1, 5.37]` 等（单位秒）；`visibilitychange` 或静音时停止并挂起。

## 10. 给 Windows 版的两条路线

### 路线 A：WebView2 包一层，直接跑原版引擎

适合“我要原版那只猫，动作和声音一点不变”。

- 用 WebView2 当透明无边框置顶窗口渲染原页面，Win32 鼠标钩子把事件转发进页面或驱动一个精简的 `CatController` 适配层。
- 社区项目 `scorvus99/cat-cursor-windows` 已经走了这条路：`CatCursor-Builder.exe` 读取你自己本地的原版 `app.js`（校验上面的 SHA-256）生成便携 EXE；使用原版模型/动作/音效，因此视觉最接近。
- 代价：需要 WebView2 Runtime（Win10/11 多数已预装）；原站脚本和素材未见明确开源许可证，若要再分发产物，需要确认作者授权；页面/脚本更新后适配层可能也要跟着改。

### 路线 B：干净重写原生桌宠（本仓库实现）

适合“我想在 Windows 上得到一个独立、轻量、可控的同类鼠标伙伴”。

- 不运行浏览器，不复用原站脚本/素材/音频；用 WinForms + GDI+ 重画一套原创的俯视 Q 版猫。
- 透明窗口用 `WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`，通过 `UpdateLayeredWindow(ULW_ALPHA)` 上传每像素 alpha 的 32 位 DIB；窗口不抢占焦点，鼠标点击直接穿透到底下窗口。
- 用 `WH_MOUSE_LL` 低级鼠标钩子获取全局移动/左中右键/滚轮，回调里只记录/分发，不拦截事件，最后照常 `CallNextHookEx`；每帧再用 `GetCursorPos` 轮询兜底。
- 行为状态机、笔画抖动检测和毛线球物理均用 C# 重写；声音改为运行时合成的 WAV（不依赖外部素材）。

## 11. 逆向得到的核心启示

1. “像 3D 的灵动感”来自**姿态函数 + 骨骼约束**，不是海量逐帧图片；16 个 clip 就能覆盖走路、跑步、坐、睡、挥爪、翻滚、转晕等全部行为。
2. 动画质量的关键不是单个片段，而是**状态机与物理阈值**：迟滞的速度阈值、抖动判据、滚动累计、唤醒距离，让猫看起来“有性格”。
3. 在桌面上做，不需要替换系统光标；保留系统箭头、让猫在旁跟随是更稳妥的交互（网页版是因为要当页面里的 cursor 才隐藏指针）。
4. 要最接近原版，用路线 A；要独立原生、无运行时依赖、方便自己改，路线 B 更合适。本仓库当前主推**路线 A**（`dist/CatCursor-Original.exe`，基于上游 WebView2 包装并做了汉化与运行目录回退）；路线 B 的干净重写仍保留在 `src/CatCursorWin/` 与 `dist/cleanroom/CatCursorWin.exe` 作为备用。
