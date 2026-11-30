# 左殇护眼提醒

Windows 桌宠：每工作 20 分钟提醒休息 20 秒。

## 预览

| 距离下次休息 | 双击桌宠对话 |
| :---: | :---: |
| <img src="render/pet-countdown.png" height="300" alt="桌宠显示距离下次休息的时间"> | <img src="render/pet-dialogue.png" height="300" alt="双击桌宠后显示对话气泡"> |

### 休息屏保

![休息屏保预览](render/overlay.png)

## 使用

1. 下载 `左大人护眼提醒.exe`。
2. 双击运行，无需安装。
3. 右键桌宠或托盘图标，打开设置、暂停计时、立即休息或退出。

默认每 20 分钟提醒一次，看向 6 米外休息 20 秒。首次运行若出现 SmartScreen 提示，选择「更多信息 → 仍要运行」。

## 设置与素材

- 设置窗口可调整工作时长、休息时长、提示音、是否允许跳过和开机启动。
- 自定义桌宠图片放在 `%APPDATA%\EyePet\pet\`，使用 `idle.gif` 或 `idle.png`；可选 `rest.gif`、`click.gif`。
- 配置文件：`%APPDATA%\EyePet\config.json`。

## 从源码编译

双击 `build.cmd`。使用 Windows 自带的 C# 编译器，无需安装 Visual Studio 或 .NET SDK。生成的程序为 `左大人护眼提醒.exe`。

## 项目文件

- `src/`：程序源码
- `assets/`：内置桌宠图片
- `render/`：桌宠与休息屏保预览图
- `build.cmd`：一键编译
