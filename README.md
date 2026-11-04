# 奇遇 2Pro ALVR 无线串流套件

把爱奇艺奇遇 2Pro 头显接上 PC 的 SteamVR，做无线串流。

> **只支持 奇遇 2Pro（型号 `iQIYI-A4`，骁龙 835，Android 7.1.2）。**
> Quest、Pico、VIVE、其他奇遇型号**都不要用这个包** —— 客户端是绑定这台设备的，
> 换了机器装上去也连不上。用 Quest 请直接用官方 ALVR。

---

## 下载

**完整包在 [Releases](https://github.com/tddsb66666-sudo/qiyu2pro-alvr/releases) 页面** ——
下载 `qiyu2pro-release-v1.0.zip`（约 73 MB），解压后即可看到下面的目录结构。

> 本仓库只存放文档和源码。`server/`、`client/`、`tools/` 里的二进制体积过大
> （单是 `avcodec-59.dll` 就有 79 MB），不适合放进 git，所以全部放在 Releases 附件里。

---

## 包里有什么

```
tools/
  奇遇2Pro一键装应用.exe    PC 端。解禁头显 + 装侧载管家 + 拖拽装 APK
  奇遇侧载助手.exe          PC 端。纯 USB 侧载，可查看/卸载已装应用
  侧载管家.apk              头显端。装进头显后，脱离电脑也能从 Download\apk 装应用
client/
  alvr_client_qiyu2.apk     头显端 ALVR 客户端（包名 alvr.client.qiyu2）
server/                     PC 端 ALVR 服务端（SteamVR 驱动 + Dashboard）
config/
  session.json              调好的配置（帧率 / 码率 / FFR 等），**必须用这份**
```

---

## 安装

### 0. 前置条件

- Windows 10/11 64 位
- 已装 SteamVR
- 头显电量充足，USB 数据线一根
- PC 和头显在**同一个局域网**

### 1. 解禁头显

奇遇默认禁止安装第三方应用，这一步绕不过去。

1. 头显开机，在系统设置里打开 **开发者选项 → USB 调试**
2. USB 线连接头显和电脑，头显上会弹「允许 USB 调试吗」，勾选「始终允许」并确定
3. 双击 `tools/奇遇2Pro一键装应用.exe`
4. 等它显示检测到设备，点 **一键解禁**

它会写入这几个系统设置（全部可逆，恢复方法见文末）：

```
install_non_market_apps = 1      adb_enabled = 1
package_verifier_enable = 0      verifier_verify_adb_installs = 0
upload_apk_enable = 0            vr_air_mouse_enable = 1
```

同时会把「侧载管家」装进头显。**之后装应用就不再需要电脑了**：把 APK 拷到头显的
`Download\apk` 目录，在头显里打开「侧载管家」直接装。

### 2. 装 ALVR 客户端

还是连着 USB，用下面任一种方式：

- **方式 A**：在 `奇遇2Pro一键装应用.exe` 里直接把 `client/alvr_client_qiyu2.apk` 拖进去
- **方式 B**：打开 `奇遇侧载助手.exe`，把 APK 拖进去
- **方式 C**：把 APK 拷到头显 `Download\apk`，用头显里的「侧载管家」装

装完头显应用列表里会多一个 **ALVR**。

### 3. 装 PC 端服务端

1. 把整个 `server` 文件夹解压到**英文路径**下，例如 `D:\ALVR-QIYU`
   （路径带中文可能导致驱动加载失败）
2. 把 `config\session.json` **复制到 `server\` 目录里**，覆盖同名文件

   这一步不能省。官方默认配置在这块 4K 面板上跑不动，会严重卡顿。

3. 双击 `server\ALVR Launcher.exe`

### 4. 配网络（决定体验的关键一步）

串流对网络的要求比普通投屏高得多，**这一项配错，后面怎么调参数都没用**。

优先级从高到低：

| 方案 | 说明 |
|---|---|
| **PC 网线连路由器 + 头显连同一路由器的 5GHz** | 最好。路由器要支持 5GHz / WiFi6 |
| **PC 用 USB 网络共享上网，WiFi 网卡专职给头显开热点** | 单网卡笔记本的解法 |
| PC 和头显都连同一个 WiFi | 能用，但延迟和抖动明显更大 |

**不要**让一块网卡同时做「连手机热点上网」和「给头显开热点」—— 分时复用会
导致周期性丢帧，表现为画面一顿一顿地闪。

### 5. 连接

1. 在 `ALVR Launcher.exe` 里点 **Launch SteamVR**
2. 头显上打开 **ALVR** 应用
3. 客户端会自动搜索 PC。搜不到就手动填 PC 的局域网 IP（`ipconfig` 查）
4. 点 **Connect**

连上后 PC 浏览器打开 `http://localhost:8082` 就是 Dashboard，所有参数都在里面调。

---

## 画质与性能

**Video 页 → Foveated rendering 下面有一排档位按钮**，这是最需要动的开关：

| 档位 | 单眼编码区 | 说明 |
|---|---|---|
| 关闭 | 1.475 Mpx | 最清晰，但 835 的编码器会很吃力，容易闪 |
| 清晰 | 1.217 Mpx | 画质优先，网络好的时候用 |
| **平衡** | 0.829 Mpx | **默认，推荐** |
| 性能 | 0.589 Mpx | 卡的时候用，视野外围会明显变糊 |

改完**需要重启串流**才生效。

### 为什么必须开 FFR

奇遇 2Pro 的面板是单眼 1920×2160（4.15 Mpx），但骁龙 835 的解码上限约
4K@30fps。双眼 70fps 需要 581 Mpx/s，超出芯片能力 **2.3 倍**。
所以必须靠 FFR 把实际编码像素压到面板的 20% 左右才跑得动。

这不是参数没调好，是这颗芯片的物理上限。

### 其他不要乱动的

| 参数 | 值 | 原因 |
|---|---|---|
| 帧率 | **70** | 面板只有 70Hz 这一档，设别的会被拉回来 |
| 编码器 | **H264** | 这台机器的 HEVC 解码器缺低延迟支持，开了反而更卡 |
| 码率 | 90 Mbps | 再高 WiFi 扛不住，会丢包 |
| `maxBufferingFrames` | 2.5 | 改小会丢整帧，改大没用 |

---

## 常见问题

**Q：头显搜不到电脑**
先确认在同一个网段（都连同一个路由器）。Windows 防火墙可能拦了 UDP 9943，
第一次启动 SteamVR 时如果弹防火墙提示，要允许。

**Q：连上了但黑屏 / 一直转圈**
多半是 SteamVR 进了安全模式，把 ALVR 驱动封了。检查
`SteamVR\drivers\alvr_server` 是否存在 —— 如果存在，说明 SteamVR 加载了错误的驱动副本，
需要把它移出 `drivers` 目录（注意：改名加 `.disabled` 后缀**无效**，SteamVR 是按
`driver.vrdrivermanifest` 里的 `name` 字段判重的，不看目录名）。

**Q：画面偶尔整屏闪一下**
这是某帧没赶上 vsync，合成器拿旧帧重投影造成的，整幅画面歪一下。
单帧丢基本看不见，连丢 2~3 帧才明显。可以试着：
- 换「性能」档位
- 检查 WiFi 是否 5GHz、有没有隔墙
- 关掉 PC 上其他占带宽的程序

**Q：转头时物体有点抖**
帧间隔不均匀导致的（每帧转过的角度不一样）。客户端层改不动，属于这代硬件的固有表现。

**Q：锯齿严重**
单眼渲染 1152×1280 摊到 1920×2160 的面板上，欠采样 1.67 倍。
提高分辨率能改善，但算力不够，会换来更多丢帧。中心区的锯齿 FFR 救不了。

**Q：想恢复头显的默认设置**

```
adb shell settings put global install_non_market_apps 0
adb shell settings put secure install_non_market_apps 0
adb shell settings put global package_verifier_enable 1
adb shell settings put global verifier_verify_adb_installs 1
adb shell settings put global upload_apk_enable 1
adb shell settings put global vr_air_mouse_enable 0
adb shell settings put secure vr_air_mouse_enable 0
```

卸载 ALVR：`adb uninstall alvr.client.qiyu2`

**Q：想彻底卸掉 PC 端**
删除 `server` 文件夹即可，它不写注册表。SteamVR 里如果残留了驱动路径，
在 `SteamVR\config\openvrpaths.vrpath` 里删掉对应条目。

---

## 免责声明

- 本项目是**非官方**的第三方修改版，与爱奇艺、Valve、HTC 均无关联
- 「解禁」修改的是头显自身的系统设置，操作前请知悉风险，可用上面的命令还原
- `client/alvr_client_qiyu2.apk` 内含爱奇艺 Qiyu VR SDK 的二进制组件，
  版权归原厂商所有。**仅供个人学习测试，请勿商用、勿二次分发、勿用于任何商业产品**
- 本包**不包含**爱奇艺 SDK 原件。如需自行编译客户端，请前往
  [爱奇艺开发者站](https://dev-qiyu.iqiyi.com/) 下载并同意其许可协议
- 使用本套件产生的任何后果由使用者自行承担

## 致谢

- [ALVR](https://github.com/alvr-org/ALVR) —— MIT，本项目的服务端和客户端都基于它
- FFmpeg、adb 等依赖遵循各自的许可，见 `NOTICE.md`
