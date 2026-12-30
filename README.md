# ADB 设备管理工具 1.1（AdbTool）

按 `AdbScan 2.2.0`（JWX，2024）的功能自行实现的一个同类小工具。纯 C# WinForms，单 exe，绿色免安装。

![主界面](screenshots/main.png)

## 运行

1. 解压 `AdbTool_v1.1_多模式投屏版.zip` 到任意目录（建议纯英文路径，如 `D:\AdbTool`）。
2. 双击 `AdbTool.exe`。
3. `tools\x64\` 里已带 ADB 37.0.3 和 scrcpy 2.1.1；`tools\x32\` 包含 ADB 37.0.3 和 scrcpy 2.4。

> 不用安装 .NET：Win10/Win11 自带 .NET Framework 4.x。
> 若放在中文路径下 adb 出现奇怪的路径错误，请换到英文路径。

## 选择控制方式

选中设备后点击对应模式。三档实时投屏均支持鼠标和键盘控制。切换档位时先关闭原投屏窗口，再点另一档。码率为视频目标值，实际网络流量和帧率随设备和画面变化。
双击设备可打开截图控制。画面只在打开、手动刷新或操作后更新，设备自行变化时请点“刷新截图”。

## 功能

| 功能 | 说明 |
|---|---|
| ADB 设备发现 | 扫描 `a.b.c.1~254` 的 5555 端口（默认带出本机网段，自动跳过 VPN/虚拟网卡），双击结果直接 `adb connect` |
| 指定 IP 连接 | 输入 IP + 端口连接网络 ADB |
| 已连接设备 | `adb devices -l`：序号 / 序列号 / 状态 / 型号 / Product；可刷新、断开所选、断开全部 |
| 高清投屏 | 8 Mbps，最高 60 FPS，适合局域网 |
| 流畅投屏 | 2 Mbps，最高 30 FPS，适合日常操作 |
| 低带宽投屏 | 500 Kbps，最高 15 FPS，长边最多 800 像素，关闭音频转发，适合 VPN |
| 截图控制 | 截图式控制窗口：刷新预览、点击、拖动、通知栏/导航键/音量/数字键盘、文本输入、设置/开发者/无障碍/桌面 |
| 遥控器 | 只发按键不带画面（小窗） |
| 安装 APK | 选择 apk → `adb -s x install -r <文件>` |
| 卸载 / 清除应用数据 | 用包名 `adb uninstall` / `shell pm clear` |
| 应用列表 | 列出第三方应用（`pm list packages -3`），选中可导出 APK 到 `导出APK` 目录 |
| adb root / adb shell | 执行 `adb -s x root`；打开一个 adb shell 控制台窗口 |
| ADB 常见命令 | 内置命令速查窗口 |
| 端口扫描工具 | 扫描任意网段的任意端口（默认 8080） |
| 屏显地址（UDP） | 发送 `MSG_TYPE_URL` 广播到 8077 端口，修改免疫云屏显的 http/ws 地址 |

界面里的默认包名提示（在线版 / 免疫云数字化包名）也一并保留了。

![截图控制](screenshots/remote.png)

## 与旧版的不同 / 尚未复刻

* 旧版里若干**业务专属按钮**没有做：打开/退出免疫云屏显、重启应用、取号机重置白名单、获取老数字化屏显信息、同步时间(需 root)。需要的话可以补。
* 旧版强制要求不能放 C 盘/中文路径，本工具没有这个限制（仍建议英文路径）。
* 新增“导出已安装 APK”的功能。

## 风险提示

“卸载应用”“清除应用数据”会真的删除设备上的数据，先确认包名再用。
`adb root` 只对 debug 版或已 root 的设备有效，普通零售机可能提示 unable to root。

## 重新编译

```powershell
cd D:\工作平台\AdbTool
.\build.ps1
```

源码：`Program.cs` `MainForm.cs` `DeviceForm.cs` `PortScanForm.cs` `ConnectForm.cs`
`AppListForm.cs` `BroadcastForm.cs` `HelpForm.cs` `Prompt.cs` `Tools.cs` `Theme.cs`
（C# 5 语法，用 .NET Framework 自带的 csc.exe 编译，无需 SDK。）

## 来源

界面、功能与命令逻辑参考本地 `AdbScan2.2.0` 的 .NET 程序（作者 JWX，非公开项目，无官网/更新源）。
本工具为重新实现，代码为本次新写。