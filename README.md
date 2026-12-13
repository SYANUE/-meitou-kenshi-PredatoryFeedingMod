# PredatoryFeeding（捕食进食）· Meitou 代码模组

从 **Playable Hivers** 的雾人进食里单独提取出来的一套「啃食」功能：长按右键吃掉尸体、昏迷者或笼中俘虏，真实掉血肉和肢体，同时恢复饥饿值。蜂后生育、蜂巢势力、种族注册等其它内容都没有带过来。

> Download：见仓库 `Releases` 页的 `PredatoryFeeding-v0.1.1.zip`，解压到 `Kenshi\mods\`。
> 需要 **MeitouClient ≥ 0.27.1**。原版 Kenshi 不能运行代码模组。

## 它做什么

- **啃食尸体**：长按右键点击非机械尸体 → 菜单出现「进食」，角色自动跑过去、播原版 `cannibaleating` 动画、头顶进度条，尸体掉血肉、断肢，按吃掉的肉量回饥饿值。
- **啃食失能目标**：昏迷、被束缚、关在笼子里的非机械目标同样可以吃，造成真实肢体伤害（会死人，和原版一样）。
- **引擎原生路径**：走 `MedicalState.BeingEaten`，所以断肢、流血、死亡记录（`Eaten`）、雾人进食音效、受害者惨叫、目击者与犯罪判定（吃合法阵营的人算**袭击**）都和原版一致。
- **潜行**：潜行中进食会临时破潜，吃完没被发现就自动恢复潜行。
- **血迹**：进食者头、胸、手臂会沾上受害者的血，随时间干涸、褪色，雨里和下水洗得更快。
- **吃饱就停 / 被打断就停**：饥饿值满、玩家下新命令、进战斗都会干净地结束进食；吃完的尸体会被移除。

## 设置（设置 → 模组 → Predatory feeding）

| 项 | 说明 |
|---|---|
| Enable predatory feeding | 总开关。关：任何界面都不出现「进食」，正在进食的角色立刻停；开：角色可以进食。（默认开） |
| Feed on corpses | 允许啃食尸体。（默认开） |
| Feed on the downed | 允许啃食昏迷 / 被束缚 / 笼中目标。（默认开） |
| Only the listed races may feed | **白名单开关**。关（默认）：所有会饿的角色都能吃；开：只有下面名单里的种族能吃。局内即时生效。 |
| Races that may feed (; separated) | 白名单内容。默认 `僵尸蜂巢族; 食人族`（英文环境 `Deadhive; Cannibal`）。 |
| Fill the Fogman and Cannibal races | 把名单恢复成上面那两个词。 |
| Feeding speed (x) | 0.05–3.0，吃掉血肉/肢体的速度；约 0.15 接近原版食人柱。 |
| Hunger per flesh (x) | 0.25–3.0，每点血肉恢复多少饥饿。 |
| Feeder picks up blood | 是否沾染血迹；下面是累积倍率与消退倍率（0.25–5.0）。 |
| Write the race list to the log | 把每个种族、记录 ID、是否可进食写进日志，用来查名字有没有填对。 |
| Log feeding | 每次进食开始/结束写一行日志。 |

### 白名单怎么匹配

- 可以填**种族全名**、**名字的一部分**或**记录 ID**（如 `42027-rebirth.mod`），用 `;` `,` `|` 或中文 `；，｜` 分隔。
- 匹配对象是该种族的**显示名 + FCS 原名 + 记录 ID**，按**子串**匹配，忽略大小写、全角/半角、空格差异。
- 数据加载时会把**所有 mod 新增的种族**一起收进名单，所以填自定义种族名也能命中。
- 名单为空 = 谁都不能吃；填错一个字都匹配不上时，日志会写 `whitelist on, 0 of N races may feed`，用 `Write the race list to the log` 对照即可。

## 安装

1. 把压缩包里的 `PredatoryFeeding` 整个文件夹放到 `Kenshi\mods\`（含 `PredatoryFeeding.dll`、`meitou.json`、`PredatoryFeeding.mod`、`locale`）。
2. 在 Meitou Launcher 里勾选它；如果用预设，记得把勾选存进预设（启动器会按预设重写 `data\mods.cfg`）。
3. 进游戏，日志里出现下面一行就说明加载成功：

```
predatoryfeeding: ready: 66 race records, 2 list entries, switch on, corpses on, downed on, whitelist off, speed 1.00x, hunger 1.00x, blood on
predatoryfeeding: races: whitelist off, all 66 races may feed
```

日志位置：`<Meitou 安装目录>\versions\<版本>\log.txt`，搜 `predatoryfeeding`。

## 从源码构建

需要 .NET 11 SDK。引用的是本机安装的 Meitou 程序集（`Private=false`，绝不把游戏 DLL 打进模组）：

```powershell
dotnet build .\PredatoryFeeding.csproj -c Release -p:MeitouDir="<Meitou>\versions\0.27.1-nightly.20261211.2"
```

`build.ps1` 会读 `%LOCALAPPDATA%\Meitou\launcher.json` 自动找版本目录，构建、暂存并安装到 `Kenshi\mods\PredatoryFeeding`：

```powershell
.\build.ps1            # 构建 + 安装 + 在 mods.cfg 里启用
.\build.ps1 -NoInstall # 只构建
```

## 已知行为（设计如此）

- 任务类型占用 `400003`（`400002` 是 Playable Hivers 的）；进食进度存在存档的模组数据里（magic `PFD1`），存档中途保存会接着吃。
- 只有**会饿**的种族能进食（`hunger rate > 0`），机器人不会；即使白名单关了也一样。
- 目标排除机械体和玩家阵营成员；**己方阵营的尸体仍然可以吃**（原版语义）。
- 吃合法阵营的人会挂上袭击罪并惊动目击者；吃罪犯、土匪、敌对阵营不算犯罪。
- 尸体被吃干净会被移除（原版食人柱行为）。

## 兼容性

- 与 `Playable Hivers` **不兼容**（`meitou.json` 里声明了 `incompatible`）：两个模组都会给右键菜单加「进食」、抢同一套进食任务，同时启用时后加载的那个会被拒绝。要用本模组请先取消勾选 Playable Hivers。
- 不修改任何 FCS 记录、不改存档结构、不动 navmesh 缓存键；设置全部局内即时生效。
- 血迹只影响渲染，不写进模拟状态，也不参与存档哈希。

## 版本

- `0.1.1` — 默认名单简化为 `僵尸蜂巢族; 食人族`；新增「只允许名单上的种族进食」开关（默认关 = 所有种族可用）。
- `0.1.0` — 首个发布版，对应 MeitouClient `0.27.1-nightly.20261211.2`（`gameVersion: >=0.27.1`，无上限）。
