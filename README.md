<p align="center"><img src="PetSnip.png" width="88" height="88" alt="蓝底白猫取景框"></p>

<h1 align="center">PetSnip · 桌宠截图助手</h1>

<p align="center">
  保留 Bongo Cat 和小黑桌宠，用 Win + Shift + S、Alt + Shift + S 或 Print Screen 截取单个窗口。
</p>
<p align="center">
  <a href="https://github.com/nuanjuu/PetSnip/releases/latest/download/PetSnip.exe"><strong>下载 Windows x64 版</strong></a> ·
  <a href="https://github.com/nuanjuu/PetSnip/releases/latest">版本说明与校验文件</a>
</p>

## 为什么窗口截图会选中整个桌面？

有些桌宠看起来只有一只小猫，实际使用的透明窗口却覆盖了大半个屏幕。Windows 截图工具在「窗口」模式下可能先选中这层透明窗口，连背景和其他应用一起截进去。

PetSnip 在截图时暂时收起这两款桌宠的透明窗口。截图完成或按下 Esc 取消后，桌宠会自动回来，进程持续运行。截图、复制和自动保存都由 Windows 自带的截图工具完成。

## 快速开始

1. 在 Windows 11 x64 上下载并运行 `PetSnip.exe`。右下角托盘出现蓝底白猫图标就准备好了，图标可能在隐藏图标区。
2. 保持桌宠运行，按 **Win + Shift + S**、**Alt + Shift + S** 或单按 **Print Screen（PrtSc）**，在系统截图工具中选择 **窗口**。
3. 将鼠标移到目标窗口上，确认只有它高亮，再单击截图。按 **Esc** 可以取消。

Alt + Shift + S 和单按 PrtSc 都会先收起桌宠，等约 0.3 秒再打开系统截图工具。v1.1.1 修复了部分电脑上 PrtSc 注册成功但直接触发系统截图的问题。原有的 Win + Shift + S 仍由 Windows 启动。助手不接管 Alt + PrtSc 和 Win + PrtSc。

免安装，程序本身不会添加开机自启。右键托盘图标即可查看可用快捷键、暂停或退出。暂停或退出时会释放两个新快捷键并恢复桌宠。重复启动只会打开菜单。

## 如果截图不如预期

| 现象 | 处理方法 |
| --- | --- |
| 托盘菜单显示快捷键注册失败 | 检查其他截图软件是否占用该按键，释放后在助手菜单里暂停并恢复快捷键检测，即可重新注册。 |
| 按快捷键后仍选中整个桌面 | 双击白猫图标。助手会先收起桌宠，等约 0.3 秒再打开系统截图工具。 |
| 想保留键盘操作，但截图工具启动得太快 | 右键白猫勾选「按住 Win + Shift 时提前收起」。先按住这两个键，等桌宠消失后再按 S。启用后，其他 Win + Shift 组合键也会让桌宠短暂消失。 |
| 截图结束后桌宠没有回来 | 右键白猫选择「立即恢复桌宠」。若助手被强制结束，重新打开可尝试恢复。之前在小黑里选择了「躲起来」的，需要用小黑自己的快捷键叫回。 |
| 有一只桌宠没有收起 | 检查桌宠和助手是否都以普通用户权限运行。桌宠版本改变窗口结构时可能影响识别。 |

如果助手没有检测到截图界面，会在约 6 秒后恢复桌宠。进入选区后的等待上限为 90 秒。托盘菜单的选项只在本次运行期间生效。

## 工作方式与隐私

- 检查 Win、Shift 和 S 的按下状态，使用 Windows 的 RegisterHotKey 注册 Alt + Shift + S。
- 为使桌宠在系统响应 PrtSc 之前收起，助手启用时会安装 Windows 低级键盘钩子。回调会收到键盘事件，仅接管单按 PrtSc，其他按键直接放行。暂停或退出时卸载钩子。不模拟按键，不记录输入，不修改 Windows 键盘设置。
- 按进程名、窗口属性和屏幕覆盖范围筛选 `BongoCat.exe` 和 `xiaohei-pet.exe` 的透明窗口。恢复前检查进程和窗口标记。
- 不读取窗口文字、截图像素或剪贴板，不联网，不写文件日志。诊断计数保存在当前会话的共享内存中。
- 本项目是独立的 Windows 辅助程序，不包含桌宠本体或游戏资源。发布的可执行文件未做代码签名。

## 校验下载文件

在下载目录运行以下 PowerShell 命令，将结果与同一版本的 `SHA256SUMS.txt` 对照。

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath .\PetSnip.exe
```

## 从源码构建

在 Windows 11 x64 上下载源码并解压，进入项目目录，用 PowerShell 运行以下命令。构建使用系统的 .NET Framework 4.x 64 位 C# 编译器，无需下载 NuGet 包。

```powershell
.\Build.ps1
```

脚本先构建命令行诊断程序 `PetCheck.exe`，通过离线测试后生成托盘程序 `PetSnip.exe`。仓库已包含 `PetSnip.ico`，只有重新绘制图标时才需要 `BuildIcon.ps1`。

| 诊断命令 | 用途 |
| --- | --- |
| `./PetCheck.exe --test` | 测试快捷键匹配、窗口筛选、屏幕坐标和恢复时机 |
| `./PetCheck.exe --list` | 查看符合条件的桌宠窗口与截图界面状态 |
| `./PetCheck.exe --status` | 查看运行计数、AltShiftS 注册状态和 PrtSc 钩子启用状态。State 为 0 表示就绪，1 表示正在避让，2 表示暂停 |
| `./PetCheck.exe --probe` | 在助手未运行时，实际短暂收起桌宠并验证恢复 |
| `./PetCheck.exe --exit` | 请求当前会话的助手恢复桌宠并退出 |
