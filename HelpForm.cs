using System;
using System.Drawing;
using System.Windows.Forms;

namespace AdbTool
{
    public class HelpForm : SoftForm
    {
        public HelpForm()
        {
            Text = "ADB 常用命令速查";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(860, 600);
            Font = new Font("Microsoft YaHei UI", 9F);
            RichTextBox rtb = new RichTextBox();
            rtb.Dock = DockStyle.Fill;
            rtb.ReadOnly = true;
            rtb.BackColor = Color.White;
            rtb.Font = new Font("Consolas", 10F);
            rtb.Text = BuildText();
            Controls.Add(rtb);
        }

        private static string BuildText()
        {
            string s = "";
            s += "一、ADB 基础命令（在 cmd 中执行，需先 cd 到 tools\\x64 或把 adb 加入 PATH）\r\n";
            s += "  adb start-server                 启动 adb 服务\r\n";
            s += "  adb kill-server                  结束 adb 服务\r\n";
            s += "  adb devices [-l]                 查看已连接设备（-l 显示型号）\r\n";
            s += "  adb connect 192.168.1.100:5555   通过网络连接设备\r\n";
            s += "  adb disconnect 192.168.1.100:5555 断开网络设备\r\n";
            s += "  adb -s <序列号> shell            进入设备的 shell\r\n";
            s += "  adb root                         adb 以 root 权限重启（debug 版）\r\n";
            s += "  adb remount                      重新挂载 system 为可读写\r\n";
            s += "  adb reboot [bootloader|recovery] 重启设备\r\n";
            s += "  adb version / adb help           版本 / 帮助\r\n\r\n";
            s += "二、应用（APK）相关\r\n";
            s += "  adb install -r app.apk           覆盖安装，保留数据\r\n";
            s += "  adb install -r -d app.apk        允许降级安装\r\n";
            s += "  adb uninstall <包名>             卸载应用\r\n";
            s += "  adb uninstall -k <包名>          卸载但保留数据缓存\r\n";
            s += "  adb shell pm list packages -3    列出第三方应用包名\r\n";
            s += "  adb shell pm path <包名>         查看 APK 在设备上的路径\r\n";
            s += "  adb shell pm clear <包名>        清除应用数据\r\n";
            s += "  adb shell dumpsys package <包名> 查看应用详细信息\r\n";
            s += "  adb shell am force-stop <包名>   强行停止应用\r\n";
            s += "  adb shell am start -n <包名>/<Activity>  启动指定 Activity\r\n";
            s += "  adb pull /data/app/xxx/base.apk  导出 APK 到电脑\r\n\r\n";
            s += "三、模拟按键与输入\r\n";
            s += "  adb shell input keyevent 3        HOME\r\n";
            s += "  adb shell input keyevent 4        BACK\r\n";
            s += "  adb shell input keyevent 66       ENTER\r\n";
            s += "  adb shell input keyevent 26       POWER\r\n";
            s += "  adb shell input keyevent 24 / 25  音量加 / 音量减\r\n";
            s += "  adb shell input text hello        输入文本（空格用 %s 代替）\r\n";
            s += "  adb shell input tap 500 800       点击屏幕坐标\r\n";
            s += "  adb shell input swipe 300 800 300 200 300   滑动\r\n";
            s += "  adb shell screencap -p /sdcard/a.png   截图\r\n";
            s += "  adb exec-out screencap -p > a.png      截图直接存到电脑\r\n\r\n";
            s += "四、信息查看\r\n";
            s += "  adb shell getprop ro.product.model     查看型号\r\n";
            s += "  adb shell getprop ro.build.version.release  Android 版本\r\n";
            s += "  adb shell wm size                      屏幕分辨率\r\n";
            s += "  adb shell wm density                   屏幕密度\r\n";
            s += "  adb shell dumpsys battery              电池信息\r\n";
            s += "  adb shell ip addr                      IP 地址\r\n";
            s += "  adb shell df -h                        存储空间\r\n";
            s += "  adb shell logcat -v time > log.txt     抓日志\r\n";
            s += "  adb shell settings get global airplane_mode_on  飞行模式开关\r\n\r\n";
            s += "五、常用按键代码\r\n";
            s += "  3=HOME  4=BACK  19=上 20=下 21=左 22=右\r\n";
            s += "  61=Tab  66=Enter  67=Del  82=Menu  26=电源\r\n";
            s += "  7~16 = 数字键 0~9  24=音量+  25=音量-\r\n";
            return s;
        }
    }
}
