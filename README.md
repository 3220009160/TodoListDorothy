# TodoListDorothy · 桌面清单

📝 一款轻量的 Windows 桌面待办清单，便携包仅约 7 MB 📦。支持半透明背景、自定义配色 🎨、位置锁定 🔒、开机启动 🚀 和中英切换 🌐，任务自动保存，离线使用，解压即用。

📝 A lightweight Windows desktop to-do list in an approximately 7 MB portable package 📦. Features a translucent background, custom colors 🎨, position locking 🔒, launch at sign-in 🚀, and Chinese/English interfaces 🌐. Tasks save automatically. Works offline—just extract and run.

**[下载便携版 / Download portable app](https://github.com/3220009160/TodoListDorothy/releases/latest)** · [源代码 / Source code](https://github.com/3220009160/TodoListDorothy)

清单固定在桌面层，其他软件窗口可以盖住它。免费、离线、便携，不需要 Rainmeter、浏览器引擎、账号或云端。

**语言 / Language:** 打开设置，在 **Language / 语言** 中选择 **简体中文** 或 **English**；立即生效并自动保存，重启及迁移后保留。任务内容不会翻译或改变。 Open Settings and choose **简体中文** or **English** under **Language / 语言**. The interface changes immediately, and your choice is saved across restarts and migration. Task text stays exactly as entered.

## Quick start (English)

1. Download `TodoListDorothy-<version>-portable.zip` from **Releases**, extract the entire folder to a writable location, then open `DesktopTodo.exe`. Requires Windows 10/11 with .NET Framework 4.8; no editor, SDK, or font installation is needed.
2. Click **+**, type a task, and press **Enter**. Click its checkbox to complete or restore it. The task's **···** menu offers edit and delete.
3. Drag the short lines at the top to move the widget; click the lock icon to lock or unlock its position. Settings control language, opacity, background/icon colors, and optional launch at Windows sign-in. When upgrading from a Chinese-only version, select **English** in the **Language / 语言** row.
4. Tasks and settings save automatically in `Data` next to the program. To move to another computer, quit from the system tray and copy the entire folder including `Data`. Enable launch at sign-in again on the destination computer.

The clean release ZIP contains no personal tasks or settings. To share the app, send that ZIP; your own running folder contains your data. The app itself makes no network requests and has no telemetry. Files are stored locally as unencrypted JSON. Source code uses the MIT license; the bundled Noto Sans SC font uses SIL OFL 1.1. See `LICENSE` and `THIRD-PARTY-NOTICES.txt` for details, including the supplied icon's separate rights.

The portable ZIP is about 7 MB and extracts to about 8 MB, mostly the bundled font; this excludes Windows/.NET and your task data. Migration has been tested between folders on one Windows 11 computer; other computers, English Windows installations, and OS versions have not been individually tested.

## 使用

解压整个文件夹到可写的位置，例如 `D:\TodoListDorothy`，双击 `DesktopTodo.exe`。不要直接从 ZIP 内运行。

- 先点击左上角加号展开输入框，写任务后按回车或点击对勾添加；添加后输入框自动收起，Esc 取消输入。点击任务方框完成，再点一次恢复。
- 任务右侧的 `···` 可以编辑或删除；删除后可以点击右下角撤销。编辑时回车保存，Esc 取消。
- **拖动顶部中间的空白或短线区域移动。右上角锁形按钮切换锁定 / 解锁。** 锁定只限制移动，仍可添加和完成任务。
- 主界面没有标题、日期或空白提示语；宽度为 300 个逻辑像素，高度随内容自动收缩，任务较多时在列表内滚动。
- 设置中的 **Language / 语言** 可即时切换中英文，包括菜单、托盘、提示和任务计数。旧版数据升级后保留中文；全新安装按 Windows 显示语言选择中文或英文，其他系统语言回退到英文。之后以手动选择为准。
- 设置里可以用滑条调整背景不透明度，也可以直接输入 **0–100** 的数值（支持一位小数），按回车或点击别处确认。文字不会随背景一起变透明。
- 点击“背景颜色”旁的色块展开色盘：下方彩条选择色相，上方色盘选择饱和度和明度。也可以直接输入六位十六进制颜色值，如 `#486A82`。颜色和不透明度会自动保存，浅色背景会配深色文字。
- 点击“图标颜色”旁的色块，用色盘选择加号、锁、设置、任务勾选等图标的统一颜色；也可输入六位颜色值。它与背景颜色分别保存，重启后保留。点击旁边的“自动”恢复随背景配色。
- 勾选“登录 Windows 后自动显示”，即可开机登录后启动。
- 清单保持在桌面层；普通软件可以盖住它，点击清单也不会让它盖住其他软件。按 `Win+D` 返回桌面时仍可见。
- 右下角系统托盘菜单可退出、锁定位置、打开数据文件夹或移回主屏幕。位置锁定时先解锁再执行“移回主屏幕”。

清单不显示在锁屏、登录界面或任务栏中。字体采用随包分发的 Noto Sans SC，无需安装字体。

## 数据与迁移

所有任务、完成状态、界面语言、窗口位置、位置锁定、透明度、背景颜色和图标颜色保存在程序旁边：

```text
TodoListDorothy/
  DesktopTodo.exe
  DesktopTodo.exe.config
  assets/fonts/                字体及其 OFL 许可证
  Data/
    tasks.json                当前任务和设置
    tasks.json.bak            上一次保存的备份
  README.md
  LICENSE
  THIRD-PARTY-NOTICES.txt
```

**迁移到另一台 Windows 电脑：先从托盘退出，再复制整个文件夹（包括 Data）过去，双击运行。** 任务文件没有绑定原电脑、账户、绝对路径或联网服务。新电脑的屏幕布局不同时，清单会移回可见区域。

**升级 / Upgrade:** 先退出程序，将新版便携包内的文件复制到现有程序文件夹并替换同名程序文件，保留已有 `Data` 文件夹。退出前可先备份 `Data`。 Quit the app, copy the new portable package contents into the existing app folder, and replace application files while keeping `Data`. You can back up `Data` before upgrading.

开机启动是每台电脑的设置，不会随文件夹迁移。到新电脑后重新勾选开机启动；在同一台电脑移动程序文件夹后也需重新勾选。开机启动只创建当前用户 Startup 文件夹中的 `DesktopTodo.lnk`，不需要管理员权限。

应用每次修改时先写入同目录临时文件，再替换正式文件并保留上一份备份。若主文件损坏，会提示并从备份恢复，保留损坏原件；两份都无法读取时会明确报错，不会悄悄生成空清单覆盖任务。

任务只在本地保存。本程序没有自动云同步；请定期复制 Data 文件夹进行备份。

**分享给别人：发送生成的 `TodoListDorothy-版本号-portable.zip`，对方完整解压后双击 `DesktopTodo.exe` 即可。** 干净便携包不含 `Data`，不会带入你的任务、完成记录、颜色、透明度或位置设置；对方首次运行会创建空清单并使用默认设置，开机启动由对方自行勾选。不要直接压缩你正在使用的整个程序文件夹发给别人，因为其中的 `Data` 包含你的任务和设置。

## 隐私与访问范围

已检查当前版本的全部业务代码：没有个人文件扫描、浏览记录、密码、剪贴板、摄像头、麦克风、屏幕截图或全局键盘记录功能；没有联网请求、遥测、广告或自动更新代码。

程序会读取自己的任务与设置、随附字体和程序资源；默认写入程序旁的 `Data` 文件夹。命令行 `--data-dir` 可指定另一处任务目录，不会据此扫描其他文件。任务是普通本地 JSON 文件，没有加密，应按自己的文件管理权限保护。

为固定到桌面、处理拖动和开机启动，程序会查询桌面窗口句柄及窗口类名、显示器工作区、拖动时的鼠标位置，以及当前用户启动文件夹内本程序的 `DesktopTodo.lnk`。不会读取其他窗口的标题、内容或截图，也不会上传这些信息。勾选或取消开机启动时，只修改本程序的启动快捷方式。

上述说明针对程序自身逻辑；Windows 和 .NET 仍会正常加载系统组件。迁移验证采用同一台电脑中的独立目录，不能代替对所有其他电脑环境的实机测试。

## 系统要求

- Windows 10 / 11，Windows Explorer 标准桌面。
- .NET Framework 4.8（当前 Windows 10 / 11 通常已包含）。无需在使用电脑安装 VS Code、Visual Studio 或开发 SDK。
- 主程序为 AnyCPU，可在已具备上述框架的 Windows 上运行。已实测当前 Windows 11 x64、150% 缩放；其他系统版本、多显示器和替代桌面环境尚未逐一实机测试。
- 连接桌面失败时，程序会定期尝试重新连接；也可以使用托盘的“重新连接桌面”。Explorer 重启、替代桌面外壳和 Windows 未来更新的行为尚未逐一验证，必要时可重新打开程序。

## 源码与构建

源代码：C# + WPF + Windows 原生窗口接口。没有 NuGet 依赖或额外运行引擎。

可以直接在 VS Code 中打开项目文件夹。运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Build.ps1 -Test
```

构建脚本使用系统 .NET Framework 的 `csc.exe`，输出到 `dist\TodoListDorothy`。字体文件随源码提供，构建时不需要联网。工程文件为 `TodoListDorothy.csproj`，供安装了对应 .NET Framework 开发工具的 Visual Studio / MSBuild 使用。程序文件名保留为 `DesktopTodo.exe`。

程序图标来自提供的 `assets/TodoListDorothyIcon.png`，保留透明背景。运行 `scripts\Update-Icon.ps1` 可重新生成 16–256 像素的多尺寸 `assets/TodoListDorothyIcon.ico`，再构建程序即可。

测试：

```powershell
# 存储、备份、损坏恢复、迁移，以及编译
.\scripts\Build.ps1 -Test

# 在实际桌面上测试输入、完成、锁定拖动、窗口覆盖、Win+D 和重启恢复
.\scripts\Test-Desktop.ps1

# 中英切换、草稿与撤销保留、菜单提示和重启恢复
.\scripts\Test-Desktop.ps1 -LanguageOnly

# 生成干净便携包和源码包
.\scripts\Package.ps1

# 解压启动、异路径迁移、数据恢复与进程网络端点采样
.\scripts\Test-Portable.ps1
```

桌面测试会短暂切换到桌面、移动鼠标并显示一个测试窗口，随后恢复；测试数据放在独立临时目录，结束后自动清理。请在没有鼠标操作或文字输入时运行。最近一次测试报告和截图在 `artifacts`，可按需删除。打包时从程序读取版本号，只保留当前版本的两个压缩包，并自动清理打包临时目录。

## GitHub 与许可证

- 应用源码与原创界面：MIT，见 `LICENSE`。可公开、修改和商业使用。另行提供的程序图标权利说明见 `THIRD-PARTY-NOTICES.txt`。
- 随附的 **Noto Sans SC Regular**：SIL Open Font License 1.1，可商用并随软件再分发；必须保留 `assets/fonts/OFL.txt` 和字体原有版权信息。字体继续遵循 OFL，不改为 MIT。见 `THIRD-PARTY-NOTICES.txt`。
- `.gitignore` 已排除 `Data`、构建结果和测试文件。发布源码请使用生成的源码包或本项目源码目录，不要把个人任务文件一起上传。
- 便携发行包不包含个人任务；需要迁移自己的任务时，手工复制正在使用的完整程序目录。

本项目不会自动上传到 GitHub，也不收集使用数据。

## 1.4.0

新增简体中文 / English 即时切换并保存选择，覆盖设置、任务操作、计数、提示、托盘和无障碍名称；兼容已有任务与外观设置。新增语言迁移与界面操作检查。

Adds persistent Chinese/English switching for settings, task actions, counts, messages, tray menus, and accessibility names. Existing tasks and appearance settings are preserved. Includes language persistence and UI interaction checks.

## 1.3.2

程序和托盘图标替换为提供的黑白虚线圆环图片，保留透明背景；补充访问范围与迁移说明。正式程序不包含演示、自测代码，发布包只保留当前版本。
