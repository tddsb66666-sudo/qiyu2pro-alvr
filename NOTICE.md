# 第三方组件声明

本套件包含或依赖以下第三方软件。各组件的版权与许可归其各自权利人所有。

## 随包分发

| 组件 | 许可 | 说明 |
|---|---|---|
| **ALVR** | MIT | 服务端驱动、Dashboard、客户端均基于它修改。完整许可见 `server/licenses/ALVR.txt` |
| **FFmpeg**（avcodec / avformat / avfilter / swscale 等 DLL） | LGPL 2.1+ | 视频编解码。许可见 `server/licenses/FFmpeg.txt`。源码可从 https://ffmpeg.org/ 获取 |
| **OpenVR / SteamVR API**（`openvr_api.dll`） | BSD-3-Clause | Valve 提供。许可见 `server/licenses/Valve.txt` |
| **Android Debug Bridge**（`adb.exe`、`AdbWinApi.dll`、`AdbWinUsbApi.dll`） | Apache 2.0 | 内嵌在侧载工具的 exe 资源里 |
| **侧载管家**（`com.dsh.sideloadhub`） | MIT | 本项目作者编写 |

## 含专有组件的部分

`client/alvr_client_qiyu2.apk` 内含以下**专有二进制库**，版权归原厂商所有，
**不受本项目的 MIT 许可覆盖**：

```
lib/arm64-v8a/libqiyivrsdkcore.so    爱奇艺 Qiyu VR SDK
lib/arm64-v8a/libqiyuapi.so          爱奇艺 Qiyu API
lib/arm64-v8a/libsvrapi.so           爱奇艺 SVR API
lib/arm64-v8a/libvrapi.so            爱奇艺 VR API
lib/arm64-v8a/libvrcore.so           爱奇艺 VR Core
lib/arm64-v8a/libashreader.so        爱奇艺 ASH Reader
lib/arm64-v8a/liboverlay_api.so      爱奇艺 Overlay API
lib/arm64-v8a/libwvr_*.so            Wave SDK 运行时（HTC/奇遇共用底层）
```

这些库来自爱奇艺官方发布的 Qiyu Native SDK。该 SDK 在
https://dev-qiyu.iqiyi.com/ 提供下载，下载即表示同意其
[许可协议](https://dev-qiyu.iqiyi.com/doc/develop/unity/sdklicense.html)。

**本仓库不提供该 SDK 的原件。** APK 中的二进制仅用于个人学习与测试，
请勿用于商业用途、请勿二次分发、请勿反编译或用于任何商业产品。
如需自行编译客户端，请前往上述地址获取 SDK 并遵守其协议。

## 未包含

以下组件在开发过程中曾使用，但**未**随本套件分发：

- **FMOD Studio API** —— 商业音频中间件，个人非商用可免费使用，但禁止单独分发库文件
- 从设备系统中提取的任何系统 APK（`_sysapk`、`_qiyisettings` 等）
