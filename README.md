# 🗡️ 仙侠飞剑鼠标 & 凡人修仙传「大庚剑阵」桌面特效 (Flying Sword Cursor)

为 Windows 10 / Windows 11 与 macOS 打造的仙侠风高精细度动态飞剑鼠标套件 + GPU 硬件加速实时剑尾特效 + **3 秒画三圈触发《凡人修仙传》72 口青竹蜂云剑「大庚剑阵」**！

> **开箱即用**：仓库已包含预编译的 `FlyingSwordTrail.exe` 与全部 5 套超清动态飞剑指针，下载后双击 `启动飞剑鼠标.bat` 即可体验；并自带自动备份与一键还原。

---

## ✨ 效果预览

### 1. 五大仙侠神剑指针（最高 256×256 超清动态帧）
![五大神剑预览](preview/swords_gallery.png)

### 2. 实时丝滑体积辉光剑尾（移动轻尾 + 拖动双丝剑气爆发 + 点击涟漪）
![剑尾流光预览](preview/trail_preview.png)

### 3. 3 秒画三圈召唤：《凡人修仙传》大庚剑阵（72 口青竹蜂云剑 + 辟邪金雷 + 紫色落花瓣）
![大庚剑阵预览](preview/dageng_preview.png)

### 4. 更多内置精雕剑阵：八卦天罡剑阵 & 五行圣剑大阵
![八卦与五行剑阵](preview/sword_array_preview.png)

---

## 🌟 核心特性

- **5 套不同造型与属性的仙侠神剑（每套完整 14 个系统指针状态，毫秒级一键切换）**
  - 五把剑都是独立的三维模型：剑脊、血槽、护手浮雕、缠绳都是真实几何，按材质（玉、熔钢、寒铁、冰晶、黄金）离线光线求交渲染；指针与剑阵共用同一套模型
  - **青冥绝影剑（翡翠）**：青竹节玉剑，竹节包金、竹叶剑格，剑身刻「青竹蜂雲」、青金剑尾
  - **焚天赤霄剑（烈焰）**：双刃如火焰起伏的赤剑，中脊熔岩流淌、烈焰剑格、熔金剑尾
  - **紫电雷鸣剑（神雷）**：阶梯倒刺雷刃，血槽内电光游走、折翼剑格、紫青闪电剑尾
  - **霜华寒冰剑（极冰）**：折面冰晶剑，侧生冰棱、冰簇剑格、极冰霜华剑尾
  - **轩辕金龙剑（圣金）**：双血槽宽刃帝王金剑，剑身刻「日月星辰」、卷云龙角剑格、圣金剑尾
- **四档飞剑尺寸实时调节**：支持 `48` / `64` / `96` / `128 (至尊2倍)`，实际像素再乘以屏幕缩放（125% 时 128 为 160px）。动态 `.ani` 有 160 和 256 像素两套，程序按实际大小自动选用，200% 缩放下依然清晰。
- **GPU 硬件加速 5 层体积辉光剑尾**：Catmull-Rom 样条插值 + 无缝渐变光带 + 双生缠绕流光剑丝 + 星芒灵尘 + 剑气残刃 + 点击星环涟漪；静止自动休眠（空闲 CPU 占用 `< 0.5%`），Per-Monitor DPI v2 多屏像素级对齐，100% 鼠标穿透不抢焦点。
- **3 秒内快速画三个圆圈触发全屏霸气剑阵**：
  - 剑阵播放时按 **Esc** 即可立即收阵，飞剑和剑尾继续显示。画圈和菜单触发的三种剑阵都支持，当前应用也会收到 Esc。
  - **大庚剑阵 · 凡人 72 剑**（默认）：暮云压境，六股剑流裹着数百道剑光从屏幕外涌入，汇到一点后光环层层荡开，剑翻身落位，合成一轮密排的 72 剑轮：深玉剑身、一圈竹节剑柄、护手处一道金环、剑间夹金针，阵心是七支金杵的符轮。镜头先远观成阵，再从侧面推近，最后停在正前方；轮外悬着大剑，配辟邪金雷与紫色花瓣，蓄力后 72 剑逐一脱阵，连同漫天剑光掠过镜头！
  - **八卦天罡剑阵**：60 剑（8 口镇门剑 + 12 口环飞剑 + 8 口太极剑 + 外围 32 口远剑）+ 金环镶边的二十八宿与先天八卦阵盘 + 太极阴阳鱼。
  - **五行圣剑大阵**：5 把神剑同时登场（50 剑），木火雷冰金五个阵位各立一组三剑，另有 10 剑环飞、25 剑列于外围 + 五芒阵盘 + 天干地支阵环。

---

## 🚀 快速开始

### 单文件版（Windows，双击即用）
从 [Releases](https://github.com/shuaishuaiZhu-ai/flying-sword-cursor/releases) 下载 `FlyingSword.exe`，只有这一个文件。双击后自动备份原来的鼠标指针、换上飞剑并启动特效。
- 素材和指针备份放在 `%LOCALAPPDATA%\FlyingSwordTrail`。飞剑指针在用时不要删除这个文件夹。
- 「退出特效」只关闭特效，指针仍是飞剑。不想用了，先在托盘菜单点「一键恢复系统默认鼠标」，再退出。

### 文件夹版（无需安装任何依赖）
1. 下载或克隆本仓库：
   ```bash
   git clone https://github.com/shuaishuaiZhu-ai/flying-sword-cursor.git
   ```
2. 双击 **`启动飞剑鼠标.bat`** 即可自动备份你原来的鼠标设置、启用飞剑指针并启动剑尾/剑阵特效。
3. 在屏幕任意位置 **3 秒内快速画 3 个圆圈** 即可召唤全屏剑阵！
4. 右键右下角系统托盘的**飞剑图标**可随时切换：
   - 5 把飞剑类型 / 4 档飞剑大小
   - 剑阵类型 / 立即释放剑阵 / 开关 3 秒画圈触发
   - 剑尾模式（灵动御剑 / 狂飙剑仙 / 仅拖动显示）与长度
   - 开机自动启动 / **一键恢复系统默认鼠标**
5. 随时想彻底恢复原样，双击 **`恢复默认鼠标.bat`** 即可秒还原。

### macOS（12 及以上，Apple 芯片与 Intel）
> Mac 版与 Windows 版共用同一份特效源码，剑尾、手势和三大剑阵的画面一致。已在 GitHub Actions 的 Mac 云主机（macOS 15、26 的 Apple 芯片，macOS 15 的 Intel）上测试通过；Retina 屏和多显示器还没有测过，欢迎反馈。

1. 从 [Releases](https://github.com/shuaishuaiZhu-ai/flying-sword-cursor/releases) 下载 `FlyingSword-mac-arm64.zip`（Apple 芯片）或 `FlyingSword-mac-x64.zip`（Intel），解压后把 `FlyingSword.app` 拖进「应用程序」。
2. 程序没有付费的开发者签名，第一次打开会被系统拦下。到「系统设置 → 隐私与安全性」点「仍要打开」，或在终端执行：
   ```bash
   xattr -dr com.apple.quarantine /Applications/FlyingSword.app
   ```
3. 启动后没有 Dock 图标，点菜单栏右侧的**飞剑图标**切换飞剑、大小、剑阵和剑尾，也可以设为登录时启动。不需要「辅助功能」或「输入监控」权限。

与 Windows 版的区别：
- macOS 没有公开接口可以更换系统鼠标，所以程序是隐藏系统箭头，再在同一位置画出飞剑。隐藏时用到一个系统私有接口，将来的 macOS 可能会让它失效；失效时系统箭头会和飞剑同时显示。
- 飞剑始终是同一个样子，文字输入、调整窗口等场合不会变形。不习惯可以在菜单里关掉「飞剑指针」，只保留剑尾和剑阵。
- 退出程序后系统鼠标自动恢复，不改动任何系统设置。

---

## 🛠️ 从源码重新构建

- **仅重新编译 `FlyingSwordTrail.exe` 和单文件版 `dist/FlyingSword.exe`**（仅需 Windows 自带的 .NET Framework 4.8，零第三方依赖）：
  ```powershell
  .\build.ps1 -SkipCursors
  ```
- **完整重新生成全部 5 套飞剑指针 + 剑阵素材 + 编译主程序**（需要 Python 3 + `Pillow` 9.1 以上 + `numpy`，约需几分钟）：
  ```powershell
  pip install pillow numpy
  .\build.ps1
  ```

- **构建 macOS 版**（在 Mac 或 Linux 上都可以，需要 [.NET 10 SDK](https://dotnet.microsoft.com/download)；在 Linux 上签名还需要 [`rcodesign`](https://github.com/indygreg/apple-platform-rs/releases)）：
  ```bash
  ./mac/build.sh          # 两种芯片都构建，结果在 mac/dist/
  ./mac/build.sh arm64    # 只构建 Apple 芯片版，Intel 用 x64
  ```

---

## 📁 目录结构

```text
flying-sword-cursor/
├── FlyingSwordTrail.exe          # 预编译 GPU 硬件加速剑尾 & 剑阵桌面引擎 (C# WPF + Win32)
├── 启动飞剑鼠标.bat               # 一键备份、应用飞剑指针并启动特效
├── 恢复默认鼠标.bat               # 一键关闭特效并恢复原 Windows 鼠标
├── apply_cursor.ps1              # 飞剑指针切换与大小设置脚本
├── restore_cursor.ps1            # 原指针配置恢复脚本
├── build.ps1                     # 一键从源码构建脚本
├── src/
│   ├── FlyingSwordTrail.cs       # 剑尾、手势识别、三大剑阵（两个系统共用）与 Windows 托盘控制
│   ├── generate_swords.py        # 5 大仙侠神剑高清 .ani/.cur/.ico 生成器
│   ├── sword_model.py            # 五把神剑的三维模型与离线渲染器
│   ├── generate_array_assets.py  # 剑阵素材：各角度剑图、阵盘、灵雾、神光、雷电、花瓣
│   └── app.manifest              # Per-Monitor DPI v2 清单
├── mac/
│   ├── build.sh                  # 构建 FlyingSword.app
│   ├── WpfShim.cs                # 用 Skia 实现特效源码用到的那部分 WPF 绘图接口
│   ├── Native.cs                 # 鼠标位置、显示器、透明穿透窗口、隐藏系统箭头
│   └── MacApp.cs                 # 菜单栏程序、飞剑指针、渲染循环
├── effects/                      # 剑阵阵盘、光效、雷电、花瓣贴图（主程序运行时读取）
├── cursors/                      # 5 套神剑预生成指针与剑阵剑图 (qingming/chixiao/zidian/shuanghua/xuanyuan)
└── preview/                      # 实机效果预览图
```
