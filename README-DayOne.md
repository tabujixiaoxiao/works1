# Arena：第一天原型

## 打开和运行

- Unity：2022.3.62f3c1，工程 `E:\unity\works1`。
- 场景：`Assets/Arena/Scenes/Arena.unity`，打开后点击 Play。
- Windows 客户端：`Builds/DayOne/ArenaDayOne.exe`。必须保留同目录的 Data、MonoBleedingEdge 和 DLL 文件。
- 这是第一天的移动与场景原型，不是完整战斗 Demo。

## 操作

| 按键 | 功能 |
|---|---|
| WASD / 方向键 | 移动，斜向速度归一化 |
| 鼠标 | 瞄准方向、角色转向、镜头轻微前探 |
| 空格 | 翻滚；优先移动方向，没有移动输入时沿瞄准方向 |
| Esc | 暂停 / 恢复；窗口失去焦点也自动暂停 |
| R | 返回出生点，重置移动和翻滚状态 |
| F1 / F2 / F3 | 帧率上限 30 / 60 / 120 |

## 已实现

- 独立竞技场：28×18 可活动区域、四面边界、中央障碍、窄通道、L 形墙角、箱子与简易碰撞。
- 复用 Arts 中的 Neo 角色、原动画控制器和木箱素材；原始 Arts 资源与 SampleScene 不改写。
- WASD 移动、鼠标朝向、镜头平滑跟随和边界限制。
- Kinematic Rigidbody2D + CircleCollider2D 扫掠检测：普通移动可以沿墙滑动，翻滚撞墙停止。
- 待机、跑步、翻滚动画；翻滚动画播放速度按实际翻滚时长调整。
- 暂停、位置重置、翻滚冷却、准星、帧率及 SQLite 验证状态界面。
- SQLite 原生读写验证：建表、事务更新、关闭后重新打开读取；独立客户端多次启动计数累计。
- Windows x64 Development Build，以及可重复运行的独立客户端自动检查。

## 参数和结构

`Assets/Arena/Config/MovementSettings.asset` 集中设置：移动速度 5 单位/秒，翻滚距离 3 单位、时长 0.25 秒、冷却 1 秒，翻滚前 0.15 秒暴露无敌状态；镜头大小 6.2、平滑时间 0.13 秒、前探 0.7 单位。视觉素材朝向偏移也可调。

冷却从翻滚开始计时。翻滚方向在开始时锁定，冷却内的空格不排队，按住空格不连发。暂无伤害系统，因此无敌状态只是供后续伤害判定使用的接口。

- ArenaPlayer：输入、移动、翻滚、碰撞与角色动画。
- ArenaCamera：跟随、前探与边界限制。
- ArenaHud：原型调试界面，尚未采用最终 UGUI 界面。
- SqliteProbe：Windows 自带 winsqlite3 的 SQLite 可行性验证，不是背包模块。
- DayOneVerification：仅显式传入 `--day1-verify` 时运行，平常不接管输入。
- DayOneTools：Unity 菜单 `Arena > Day One` 的场景创建及 Windows 构建工具。已有场景不会被创建工具覆盖。

场景碰撞使用第 8 层 ArenaSolid。原 ProjectSettings、TagManager 和 EditorBuildSettings 已备份在 `Backups/BeforeDayOne`。

## SQLite

目标平台：Windows 10/11 x64，使用系统 `winsqlite3.dll`。无需下载 SQLite 插件，但不是跨平台方案。

数据库：`Application.persistentDataPath/day1-probe.sqlite`。
本机路径：`C:\Users\31520\AppData\LocalLow\LocalPrototype\Arena Day One\day1-probe.sqlite`。

表：`probe(id INTEGER PRIMARY KEY, value INTEGER NOT NULL)`。id=1 的 value 是成功启动累计次数。启动时事务更新，再关闭连接、重新打开并读回验证。数据库操作失败会显示 FAILED 并写日志，场景仍可操作。此文件与后续背包存档隔离。

## 复现验证

在 PowerShell 中运行：

```powershell
& 'E:\unity\works1\Builds\DayOne\ArenaDayOne.exe' --day1-verify 'E:\unity\works1\Builds\Verification\manual' -logFile 'E:\unity\works1\Builds\Verification\manual-player.log'
```

自动检查会接管角色、运行约 15 秒后退出，输出 verification.json 和 arena-preview.png。测试涵盖 30/60/120 帧率上限下的移动距离、斜向归一化、停止、翻滚距离与冷却，以及边界墙、中央障碍、窄通道、朝向、暂停、镜头、重置和 SQLite。它验证逻辑与独立客户端运行，不替代真人手感评估，也不是敌人压力测试。

## 尚未实现

射击、弹丸、伤害、敌人、掉落、背包、Excel 配置、实际背包 SQLite 存档、开始/胜负流程、压力测试和完整音效。鼠标目前控制角色与瞄准指示；具体枪口和武器射击动画的对齐留给第二天战斗系统。场景为可玩灰盒，尚未进行完整美术铺装。
