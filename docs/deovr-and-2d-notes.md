# 奇遇 2Pro 播放器与 2D 放大 实测笔记

> 适用设备：奇遇 2Pro（`iQIYI-A4`，骁龙 835，Android 7.1.2，VIVE Wave 平台）
> 记录时间：2026-12
> 结论分两类，**请区分**：`[实测]` = 设备上跑出来的结果；`[推断]` = 未经证实，别当结论用。

这份文档记录两件事：在头显上装第三方 VR 播放器（DeoVR）为什么用不了，以及普通 2D 应用在
「2D 单屏投射」模式里怎么放大。

---

## 一、设备事实

| 项 | 值 |
|---|---|
| 型号 / SoC | `iQIYI-A4` / 骁龙 835 |
| 系统 | Android 7.1.2 |
| 面板 | 3840×2160，单眼 1920×2160 |
| 刷新 | vsync 14285714 ns = 70.000 fps |
| 平台 | VIVE Wave（内置 `com.htc.vr.core.server` 3.1.4，本质是 Focus Plus 换壳） |
| 桌面 | `com.iqiyi.KiwiPlayer`（`KiwiAndroidActivity` 是默认 HOME） |
| 无 GMS | 系统里没有任何 Google 服务 |

系统里几个容易搞混的包：

- `com.iqiyi.airmouseservice` — 系统级 AirMouse，画那个"圈圈"光标
- `com.iqiyi.singlescreenservice/com.iqiyi.CastService` — 2D 单屏投射（黑底悬浮平面）
- `com.qiyi.vr.wave.oemservice` — OEM 适配层
- `com.htc.vive.rrclient` — Wave 运行时

---

## 二、DeoVR 为什么在这台机器上用不了

四个硬伤，**全部卡在系统层，没有 root 改不动**。

### 1. 扫码页直接崩 `[实测]`

```
java.lang.ClassNotFoundException:
  com.google.android.gms.vision.barcode.BarcodeDetector$Builder
  at com.google.cardboard.sdk.QrCodeCaptureActivity.createCameraSource(:160)
  at com.google.cardboard.sdk.QrCodeCaptureActivity.onResume(:200)
```

`onResume` 里无条件初始化扫码器，设备没有 GMS 就必崩。想禁掉这个 Activity 需要 root
（`pm disable-user` 会被拒绝）。

### 2. 视频列表解析崩 `[实测]`

```
com.google.gson.stream.JsonReaderException: Bad JSON escape sequence: \W
  at scenes[0].list[14958].title
```

在线列表 3.8 MB，里面有一条 title 带非法转义，整个列表解析失败。不是网络问题。

### 3. WebView 锁死在 52.0.2743.100 `[实测]`

装 WebView 119 能装上，但 `WebViewFactory` 日志永远是 `Loading com.android.webview version 52`。
禁用系统包也不回退到新版。**ROM 写死了，这条路不通**，119 已卸载。

### 4. 设置界面崩 `[实测]`

和第 1 条同源（Cardboard SDK 初始化路径）。

> 结论：不 root、不重打包 APK 的前提下，DeoVR 在这台机器上不可能正常用。

---

## 三、凝视点击为什么"时灵时不灵"

这一节只写用户实测确认过的现象。

### 已确认

1. **不是落点坐标问题。** 点到了但没反应；历史里成功那次和失败那次用的是同一个坐标。
2. **不是抖动或悬停计时。** 已排除。
3. **"界面内元素点不动"和"整屏点不动"是两种不同故障。** 有一次是旁边的设置能点到，
   只有那个界面里的东西点不到。
4. **底部工具栏设置从未成功点开过。** 所以"DeoVR 自己的 UI 能点"这个说法没有依据，撤回。
5. **奇遇自带桌面在 DeoVR 里无效，3D 内容也没用。**

### 现象分层 `[推断]`

- **网页 / 2D 平面内**：圈会跟着整页一起缩放，点完屏幕白一下就没下文 → 像是 WebView 层
  把点击吞了。
- **设置页**：只有可点击元素处圈才变大，按确定无反应 → 元素本身收到了焦点但没触发。

两条路径机制不同，所以表现为"有时候行有时候不行"。

### 那个"圈圈"是谁画的

不是 DeoVR 的。是系统 `com.qiyi.airmouseservice` 画的：

```
vr_air_mouse : <off> packageName = com.deo.cardboard, spliteScreen = false
```

它按 `spliteScreen` 判定开关，**全屏 VR 应用一律 `disableAirMouse`**。所以圈还在，
但只是它自己在画，不代表输入通道是通的。

### 试过但没解决的方案

| 方案 | 结果 |
|---|---|
| `input tap` 按绝对坐标注入 | 部分场景有效（关窗口能关掉），界面内元素仍无反应 |
| 按键桥（logcat 抓 `enter key` → `input tap`） | 能触发，但"点不上"和"停不下来"交替出现，已弃用 |
| 改 Cardboard 参数文件 | `current_device_params` 必须是 protobuf 二进制，JSON 报 `incorrect sentinel`；改完未验证成功 |
| 装 WebView 119 | 系统不加载，无效 |

---

## 四、替代方向

- **奇遇自家 VR 服务已停。**
- **VIVEPORT 串流**：要无限会员（约 ¥40/月），且按 Focus Plus 的 1440×1600@75Hz 设计，
  还有设备白名单 —— 付费墙 + 白名单双锁，不考虑。
- **VIVE Business Streaming**：只支持 Focus 3 / Vision / XR Elite（XR2），835 装不上。
- **PC 串流 + 本地播放**：ALVR 那条线已经把丢帧压到 0.11~0.21/s，可以跑 SteamVR，
  但那是给 SteamVR 用的，不解决本地 3D 文件播放。

---

## 五、2D 应用怎么放大

普通应用（比如云视听小电视 `com.xiaodianshi.tv.yst`）在 VR 里走的是「2D 单屏投射」，
也就是那个**黑底悬浮平面**。它有两层尺寸，必须分清：

| 层 | 由什么控制 | 现状 |
|---|---|---|
| **框**（平面本身） | `persist.sys.2ddisplay.width/height` = 720 / 1280 | 未找到公开可调参数 |
| **框内内容** | `wm density` | 已从 800 改成 1600 |

换算关系：

```
3840 px ÷ (density / 160) = dp 画布宽度
```

- `density=800` → 768 dp（常规手机 360 dp 的两倍，元素偏小）
- `density=1600` → 384 dp（正好是常规手机的量级）

### 实测效果 `[实测]`

云视听小电视，`density=1600` 后元素尺寸翻倍：

- 「在追」tab：80×54 → 160×107
- 「牧神纪-第1话」条目：620×76
- 140 个节点无溢出

### 命令

```bash
# 放大
adb shell wm density 1600

# 回滚
adb shell wm density 800
# 或彻底恢复默认
adb shell wm density reset
```

改完要重启应用（或重启头显）才生效。

> **未验证**：`density=1600` 后框内是否填满，还是框本身太小留下黑边。
> 如果还有黑边，说明瓶颈在 CastService 平面尺寸那一层，改 density 救不了。

相关系统属性：

```
persist.sys.enable.2ddisplay = 0
persist.sys.2ddisplay.width  = 720
persist.sys.2ddisplay.height = 1280
persist.sys.test_2d_whitelist = 1
persist.sys.display_density_forced = 800
```

---

## 六、当前设备上的改动（回滚参考）

| 改动 | 状态 | 回滚 |
|---|---|---|
| `wm density` 800 → 1600 | 生效中 | `adb shell wm density 800` |
| DeoVR 存储权限 | 已授予 | `adb shell pm revoke com.deo.cardboard android.permission.READ_EXTERNAL_STORAGE` |
| WebView 119 | 已卸载，系统包已恢复 | — |
| `/data/local/tmp/enter_tap8.sh` | 部署但未运行 | `adb shell rm /data/local/tmp/enter_tap8.sh` |
| `/sdcard/Cardboard/current_device_params` | 已删除 | — |

---

## 七、给后来人的建议

1. **别在 DeoVR 上耗时间。** 四个硬伤里三个在系统层，没有 root 全是死路。
2. **先分清是"点不到"还是"点到了没反应"。** 这两种故障的修法完全不同，混在一起查会一直原地转。
3. **改输入之前先确认圈是谁画的。** 这台机器的圈是系统 AirMouse 画的，它的存在不代表输入通道通。
4. **2D 放大分两层。** 内容小改 `wm density`，框小只能动 CastService，别搞混。
