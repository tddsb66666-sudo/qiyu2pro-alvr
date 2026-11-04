# tools 目录

这里的可执行文件**不放在 git 仓库里**，请到本项目的 **Releases** 页面下载完整包
（`qiyu2pro-release-vX.X.zip`），解压后即可得到：

| 文件 | 作用 |
|---|---|
| `奇遇2Pro一键装应用.exe` | 解禁头显 + 装侧载管家 + 拖拽装 APK |
| `奇遇侧载助手.exe` | 纯 USB 侧载，可查看/卸载已装应用 |
| `侧载管家.apk` | 头显端，脱离电脑从 `Download\apk` 装应用 |

## 自己编译

两个 exe 是 C# WinForms 单文件程序，用 Windows 自带的 .NET 编译器即可，**不需要装任何开发环境**：

```bat
csc /target:winexe /out:奇遇2Pro一键装应用.exe ^
    /resource:payload\adb.exe,adb.exe ^
    /resource:payload\AdbWinApi.dll,AdbWinApi.dll ^
    /resource:payload\AdbWinUsbApi.dll,AdbWinUsbApi.dll ^
    /resource:payload\sideloadhub.apk,sideloadhub.apk ^
    ..\src\qiyu2pro_installer\Qiyu2ProInstaller.cs
```

`payload\` 里的 adb 可从 [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools) 获取。

侧载管家（`com.dsh.sideloadhub`）的编译见 `src/sideloadhub/build.ps1`，
需要 JDK + Android build-tools（aapt / d8 / zipalign / apksigner）。
签名密钥请自己用 `keytool` 生成，**不要使用他人的 keystore**。
