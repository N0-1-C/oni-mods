# GasHeatRegulator 项目创建过程记录

> 整理日期：2026-12-18
> 对应最终版本：v1.0.3
> 游戏版本：《缺氧》Build 766861（2026.12.17.02）
> 说明：本文按实际开发对话的时间顺序整理，只记录真实执行过的操作、写过的文件与改过的代码，不把“设计目标”写成“已验证结果”。

---

## 一、项目最终成果概览

最终完成的 Mod：**气体恒温调节器（Gas Heat Regulator，建筑 ID `GasHeatRegulator`）**。

- 2×2 建筑，不可旋转，加入 HVAC 建造分类「温度调节（TemperatureModulation）」科技。
- 耗电 1W，可接自动化信号控制启停，过热温度 1000°C。
- 气体从左下角进气口进入、右下角出气口排出；气体经过建筑时**直接变为面板设定的目标温度**（不再限速）。
- 选中建筑后右侧出现控制面板：
  - 温度滑块（整数摄氏度，-272°C ~ 1726°C）
  - 手动输入整数温度 + 「设定」按钮（支持负数）
  - 实时显示目标温度、上次进气温度、上次出气温度、运行状态
- 中文建筑名、描述与效果说明正常显示。
- 源码已上传 GitHub 公开仓库：<https://github.com/N0-1-C/oni-mods>（Mod 位于 `GasHeatRegulator/` 子目录）。

---

## 二、开发环境与工具链

### 2.1 从零复现所需软件清单

**必需：**

1. **《缺氧》游戏本体**（Steam 版，本机路径 `D:\SteamLibrary\steamapps\common\OxygenNotIncluded`）
   - 本次开发对应游戏 Build 766861（2026.12.17.02）
   - 游戏自带的程序集（`Assembly-CSharp.dll`、`Assembly-CSharp-firstpass.dll`、`0Harmony.dll`、Unity 各模块 DLL）就是编译引用来源，无需另行下载
   - 运行环境实际通过 OniMoono 加载，但 Mod 本身是标准 ONI Mod（`mod_info.yaml` + DLL）
2. **C# 编译器 / .NET Framework 4.8 开发工具**
   - 本机使用 **Visual Studio 18 Community**，安装工作负载「.NET 桌面开发」，并勾选「.NET Framework 4.7.2 与 4.8 开发工具」
   - 实际编译用其中的 MSBuild：`C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe`
   - 目标框架必须是 **.NET Framework 4.8**（游戏自带 Harmony 2.4.2 是 net48 编译的，4.7.1 加载不了）
   - 不使用 .NET Core / .NET 6+ 工程
3. **PowerShell 7（pwsh 7.6）**
   - 用于编译、文件部署、哈希校验、反编译脚本和 GitHub API 调用
   - 注意：github-operations 技能脚本要求 PowerShell 7，Windows 自带的 5.1 无法运行
4. **PLib 4.26.0（`PLib.dll`）**
   - 游戏 UI 依赖库，提供 `PUtil`、`PUIUtils`、`PPanel`、`PLabel`、`PSliderSingle`、`PTextField`、`PButton` 等
   - 仓库中已附带 `libs\PLib.dll`（编译引用）和 `GasHeatRegulator\PLib.dll`（部署时与 Mod DLL 同目录），**无需单独下载**
   - 若自行更新：NuGet / 官方发布渠道获取 PLib.dll 放入 `libs\`

**可选（只在需要查证游戏/PLib API 时使用）：**

5. **ICSharpCode.Decompiler 9.1.0.7988**（NuGet 包）
   - 本机没有 dnSpy / ILSpy / dotnet SDK，因此下载该 NuGet 包并解压出 `ICSharpCode.Decompiler.dll`（位于 `%TEMP%\oni-decompiler\pkg\lib\netstandard2.0\`）
   - 配合 `decompile-type.ps1` 反编译 `Assembly-CSharp.dll`、`Assembly-CSharp-firstpass.dll`、`PLib.dll`
   - 仅用于开发期查 API，**编译和运行 Mod 不需要它**
6. **Git**（本机未安装，不是必需）
   - 本机没有 git，GitHub 上传改用 github-operations 技能的 REST API（`gh.ps1` / Git Data API）完成
   - 如要本地 clone/push，请安装 Git for Windows（技能提供了 `git-auth.ps1` 注入令牌的方式）
7. **GitHub 账号与 Personal Access Token**（仅上传 GitHub 时需要）
   - 本机使用 `github-operations` 技能，账号 `N0-1-C`，令牌存于长期记忆/本地配置，不写入文档与仓库

**不需要安装的：**

- 不需要安装 .NET Framework 4.8 运行时来跑游戏（游戏自带运行时环境；只有“开发工具/编译引用”需要 VS 的 .NET Framework 4.8 Developer Pack）
- 不需要专门安装 Harmony（游戏自带 `0Harmony.dll`，已在工程中引用）
- 不需要 Unity 编辑器

### 2.2 本次实际环境记录

| 项目 | 实际情况 |
| --- | --- |
| 操作系统 | Windows，PowerShell 7.6 |
| 游戏安装目录 | `D:\SteamLibrary\steamapps\common\OxygenNotIncluded` |
| 游戏程序集目录 | `D:\SteamLibrary\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed` |
| 游戏加载器 | OniMoono（进程名 `OniMoono`） |
| 工程目录 | `C:\Users\57764\WorkBuddy\spaces\2026_12_18_19-47-27\GasHeatRegulator\` |
| Mod 部署目录 | `C:\Users\57764\Documents\Klei\OxygenNotIncluded\mods\local\GasHeatRegulator\` |
| 游戏日志 | `C:\Users\57764\AppData\LocalLow\Klei\Oxygen Not Included\Player.log` |
| IDE / 编译器 | Visual Studio 18 Community（含 .NET 桌面开发、.NET Framework 4.7.2/4.8 开发工具） |
| MSBuild | `C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe` |
| 目标框架 | .NET Framework 4.8（游戏自带 Harmony 2.4.2 需 4.8） |
| UI 库 | PLib 4.26.0（`libs\PLib.dll`） |
| 反编译工具 | NuGet 包 `ICSharpCode.Decompiler 9.1.0.7988`（本机无 dnSpy/dotnet，解压到 `%TEMP%\oni-decompiler\`） |

**标准编译命令：**

```powershell
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" `
  "C:\Users\57764\WorkBuddy\spaces\2026_12_18_19-47-27\GasHeatRegulator\Source\GasHeatRegulator.csproj" `
  /t:Rebuild /p:Configuration=Release /nologo /v:minimal
```

输出 `GasHeatRegulator.dll` 到工程根目录；游戏运行中会占用 DLL，必须完全退出游戏后复制到 Mod 部署目录，并用 `Get-FileHash` 核对工程文件与部署文件一致。

### 2.3 日志排查方法（Player.log）

> **官方参考**：《缺氧》官网《故障排除指南》<https://www.workbuddy.cn/space/d/9Ue8OZ7vls4ekytAOk5tIY>（遇到游戏崩溃、Mod 加载失败、文件校验等通用问题时，可先对照官方指南排查，再结合下方 Player.log 定位本 Mod 的问题。）

**日志位置：**

```
C:\Users\57764\AppData\LocalLow\Klei\Oxygen Not Included\Player.log
```

- 每次启动游戏会重新生成/覆盖该日志，因此排查“刚才那次启动/运行”的问题时要在退出游戏后查看（退出时日志才完整写入）。
- 它主要记录游戏与 Mod 的加载过程、Mod 主动打的日志、警告/异常堆栈等，**不是操作录像，也不会完整记录游玩过程**；但可能包含少量世界/存档/系统调试信息，发给别人前建议先快速浏览或脱敏。

**PowerShell 快速查看：**

```powershell
$log = "$env:USERPROFILE\AppData\LocalLow\Klei\Oxygen Not Included\Player.log"

# 看最后 100 行
Get-Content -LiteralPath $log -Tail 100

# 搜索与 Mod 相关或报错的行
Select-String -LiteralPath $log -Pattern "GasHeatRegulator|PLib|Exception|Missing|MISSING|ERROR|WARNING" |
  Select-Object -Last 50 | ForEach-Object { $_.Line }
```

**常见搜索关键词与含义：**

| 关键词 | 含义 |
| --- | --- |
| `[GasHeatRegulator]` | 本 Mod 自己打印的日志，如 `Mod loaded successfully`、`All mods loaded. 1 mods active.`、`Added to tech tree: TemperatureModulation`、`Registered strings + plan screen entry (once).`、`Side screen registered.` |
| `Loading MOD dll:` / `Loading mod content DLL` | 游戏加载 Mod DLL 的记录；本次日志中可见 `GasHeatRegulator.dll` 与 `PLib.dll` 都被加载 |
| `Exception` / `NullReferenceException` / `Error` | 异常堆栈，定位崩溃/空引用 |
| `requires a component of type` | 缺少前置组件（本次曾由 `ConduitDispenser` 报缺少 `Storage`，后改为官方 `Storage` + `ConduitConsumer` 结构） |
| `Missing Anim` / `First anim file needs to be non-null` | 动画资源名不存在（本次由 `liquid_conditioner_kanim` 修正为 `liquidconditioner_kanim`） |
| `multiple times` / `ArgumentException` / `duplicate` | 重复注册（本次由 `LoadGeneratedBuildings`/`Db.Initialize` 被调用两次引发，用幂等守卫修复） |
| `MISSING.STRINGS` / `MissingKeys` | 文本键缺失（本次因 `Strings.Add` 一次传多对键值被解析成嵌套路径，改为每对单独调用后修复） |
| `WARNING` | 警告不一定会崩溃，但常能提示问题，例如本次出现过 `Building GasHeatRegulator has not been added to plan screen subcategory organization in BuildingTuning.cs`（不影响使用） |

**本次开发中通过 Player.log 定位/确认的问题：**

1. 注册两次导致 Codex/PlanScreen 重复 key 崩溃：日志里科技树添加日志出现两遍 → 给注册补丁加静态守卫与 `Contains` 判重；
2. `requires a component of type Storage as requested by ConduitDispenser`：确认缺 `Storage` 组件 → 补齐并按官方调温建筑改写组件组合；
3. 动画资源名错误导致启动崩溃：核对日志后从 DLL 字符串查到真实 kanim 名并修正；
4. 阶段 A 完成后检查日志无 `GasHeatRegulator` 相关报错，确认建筑可正常放置；
5. 阶段 C 检查日志确认 `PLib.dll` 加载成功、`Side screen registered.` 打印且无异常，随后侧屏显示正常。

---

## 三、起点：需求咨询与初始代码检查

### 3.1 用户背景与知识地图

用户此前没有《缺氧》Mod 开发经验，先询问“做一个缺氧 mod 需要学什么”。整理并给出了所需知识清单，包括：

- C# 与 .NET Framework 4.8 基础；
- Harmony 补丁框架（`HarmonyLib`，游戏自带 2.4.2）；
- 如何查看/反编译游戏程序集 `Assembly-CSharp.dll`、`Assembly-CSharp-firstpass.dll`；
- 游戏 Mod 接口（`UserMod2`、`IBuildingConfig`、`KMonoBehaviour` 等）与 PLib UI 库；
- 工具链（dnSpy/ILSpy、MSBuild、Visual Studio）；
- 推荐学习顺序与最小可运行目标。

随后用户安装了 Visual Studio 18 Community 并安装 .NET 桌面开发及 .NET Framework 4.7.2/4.8 工具。

### 3.2 检查另一 Agent 写的初始 Mod

工程目录下已有另一 Agent 生成的初版项目，初版文件结构：

```
GasHeatRegulator/
├── mod_info.yaml
├── libs/PLib.dll
├── Source/
│   ├── GasHeatRegulatorMod.cs
│   ├── GasHeatRegulatorConfig.cs
│   ├── GasHeatRegulatorComponent.cs
│   ├── GasHeatRegulator.csproj
│   ├── Patches/RegisterBuildingPatch.cs
│   └── UI/GasHeatRegulatorSideScreen.cs
├── strings/zh-CN.po
└── README.md
```

逐项核对游戏 DLL 后发现：架构看起来正规，但存在**大量不存在的编造 API**；README 声称“已修复 6 个问题”，其中至少 3 个是假修复。确认为不存在的 API 包括：

- `GameHashes.OnConduitUpdate`、`GameHashes.OnConduitTemperatureChange`
- `ConduitSystem`、`ConduitAccessor`、`GetConduitSystem()`、`CurrentElementHash`
- `ElementLoader.elementsTable`
- `BuildingDef.ConstructionMass`
- `KMonoBehaviour.GetSimObject()`
- `Tech.techName`
- `SimHashes.None`
- `PermittedRotations.HorizontalFlip`
- `ConduitDispenser.capacityKg`
- `PoweredActiveController.IsPowered`、`LogicOperationalController.IsOperational`
- `Strings.Add(string, string)`（真实签名为 `Strings.Add(params string[])`）
- `gameObject.Subscribe(hash, 方法组)` 重载不匹配

**产出的文件：**

- `C:\Users\57764\Doubao\chats\2026-12-18\new-chat-1\缺氧Mod检查报告.md`：给用户的可读检查报告。
- `C:\Users\57764\Doubao\chats\2026-12-18\new-chat-1\GasHeatRegulator修复指令.md`：给修复 Agent 的四阶段工作简报，含虚构 API 对照表与验收标准。

### 3.3 科技节点查证

通过读取游戏本地化文件 `strings_preinstalled_zh_klei.po` 确认：

- `STRINGS.RESEARCH.TECHS.TEMPERATUREMODULATION.NAME = "温度调节"`（`TemperatureModulation` 节点确实存在当前版本）；
- `HVAC` 分类中文名为「暖通空调」。

初版候选科技数组只有第一项正确，其余为猜测项，应删除；最终固定为 `TemperatureModulation`。该结论同步写入检查报告与修复指令两份文档。

---

## 四、阶段 A：让建筑可注册、可建造

本阶段目标：先不编译调温组件与 UI，只让建筑能被游戏正确加载、出现在科技树与建造菜单、能放到地图上。

### 4.1 编译错误修复

| 问题 | 修改 |
| --- | --- |
| 目标框架 v4.7.1，加载不了游戏自带 Harmony 2.4.2 | `Source\GasHeatRegulator.csproj` 改为 `v4.8`，补充 `UnityEngine.CoreModule` 引用 |
| Mod 入口使用旧 Harmony 1.x API | `GasHeatRegulatorMod.cs` 改用 `using HarmonyLib;` / `using KMod;`，`OnLoad(Harmony harmony)` 中 `harmony.PatchAll(GetType().Assembly)` |
| 缺少命名空间 | Component 补 `using KSerialization;`；UI 补 `using PeterHan.PLib.UI;`；Patch 补 `using STRINGS;` 等 |
| `Strings.Add` 与 `FormatAsLink` 编译错误 | 反射确认真实签名：`Strings.Add(params string[])`（firstpass 全局命名空间）与 `STRINGS.UI.FormatAsLink(string, string)`（需 `using STRINGS;`） |

首次编译通过。

### 4.2 配置与加载问题修复

1. **`mod.yaml` 解析警告**
   - 我误建了一个 `mod.yaml`，其中非法字段导致解析警告；已删除，之后不再重建。
2. **「模组过期 v1.0.1 无法勾选」**
   - `mod_info.yaml` 缺少 `APIVersion: 2`；参照 Moono 的可用格式重写为：

   ```yaml
   minimumSupportedBuild: 766861
   APIVersion: 2
   requiredDlcIds: []
   forbiddenDlcIds: []
   version: "1.0.1"
   ```

   （最终版本号后来升到 `1.0.3`。）
3. **阶段 A 暂时去掉 PLib 依赖**
   - `Mod.cs` 中暂时删除 PLib 初始化，避免缺依赖时无法加载；阶段 C 再恢复。

### 4.3 游戏内崩溃/报错逐一修复

1. **崩溃：`Missing Anim` / `First anim file needs to be non-null`**
   - 初版猜测动画名 `liquid_conditioner_kanim` 不存在；从 DLL 字符串查得真实资源名 `liquidconditioner_kanim`（液温调节器动画），修正 `GasHeatRegulatorConfig.cs` 的 `CreateBuildingDef(... anim: ...)`。
2. **崩溃：`Tried to add GASHEATREGULATOR to the Codex screen multiple times` / `PlanScreen ArgumentException 重复 key`**
   - 日志显示游戏启动时 `GeneratedBuildings.LoadGeneratedBuildings` 与 `Db.Initialize` 各被调用两次（科技树添加日志出现两遍）。
   - 修复：`RegisterBuildingPatch.cs` 中给 `RegisterBuilding_Patch` 增加 `private static bool registered;` 守卫；`AddToTechTree_Patch` 添加前用 `unlockedItemIDs.Contains(...)` 判重。
3. **报错：`GameObject 'GasHeatRegulatorComplete' requires a component of type Storage as requested by ConduitDispenser!`**
   - 初版组件组合缺少 `Storage`；先补了 `Storage`（阶段 B 改为官方 `BuildingTemplates.CreateDefaultStorage` 结构并移除 `ConduitDispenser`）。

### 4.4 部署流程与确认

- 游戏运行时（`OniMoono` 进程）无法覆盖 DLL，需用户完全退出后部署；
- 部署后检查 `mods\mods.json`：崩溃或异常退出后 `GasHeatRegulator` 可能被标为 `enabled: false`，需要改回 `true` 或在游戏 Mods 菜单重新勾选；
- 通过比较工程 DLL 与部署 DLL 的 SHA256 哈希，确认不是旧文件（曾发现用户没等部署就重开游戏，对比哈希确认部署目录仍是旧 DLL 后重新部署）。

用户反馈「建筑可以放下了」，`Player.log` 无 GasHeatRegulator 相关报错，阶段 A 验收通过。

---

## 五、阶段 B：核心调温逻辑

### 5.1 自己搭起反编译手段

本机没有 dnSpy / dotnet SDK，于是：

1. 从 NuGet 下载 `ICSharpCode.Decompiler 9.1.0.7988` 的 `.nupkg` 并解压，得到 `%TEMP%\oni-decompiler\pkg\lib\netstandard2.0\ICSharpCode.Decompiler.dll`；
2. 在 `C:\Users\57764\Doubao\chats\2026-12-18\new-chat-1\decompile-type.ps1` 写出反编译脚本（参数 `-TypeName`、`-Dll`，默认反编译 `Assembly-CSharp.dll`；本脚本随后也用于反编译 PLib.dll）；
3. 另外写了反射探查脚本 `api-probe.ps1`，用于批量确认类型、字段、方法签名是否存在。

### 5.2 研究游戏官方实现

反编译并阅读了：

- `LiquidConditionerConfig`（液温调节器配置）
- `AirConditionerConfig`（温控器配置）
- `AirConditioner`（完整 312 行，保存为 `decompiled-AirConditioner.cs`）
- `Building` / `Building.GetUtilityOutputCell()`
- 参考文件：`decompiled-AirConditionerConfig.cs`、`decompiled-Building.cs`

确认官方调温模式：

- `ConduitConsumer` 把进气管道里的气体收进建筑 `Storage`；
- 建筑组件实现 `KMonoBehaviour, ISaveLoadable, ISim200ms`，每 200ms 的 `Sim200ms(dt)` 遍历 `storage.items` 里的 `PrimaryElement`；
- 计算新温度后调用 `Game.Instance.gasConduitFlow.AddElement(outputCell, pe.ElementID, pe.Mass, newTemp, pe.DiseaseIdx, pe.DiseaseCount)` 把气体送回输出格；
- 气体从 Storage 扣除：`pe.KeepZeroMassObject = true; ratio = moved / pe.Mass; pe.Mass -= moved; pe.ModifyDiseaseCount(-(int)(DiseaseCount * ratio), ...)`；
- 热量记账：`heatKj = (newTemp - pe.Temperature) * pe.Element.specificHeatCapacity * moved`，再 `GameComps.StructureTemperatures.ProduceEnergy(structureTemperature, 0f - heatKj, "GasHeatRegulator", dt)`；
- `operational.SetActive(active)` 控制工作状态。

### 5.3 重写 `GasHeatRegulatorConfig.cs`

改为官方 `AirConditionerConfig` / `LiquidConditionerConfig` 同款结构：

- 移除 `ConduitDispenser`；
- `ConfigureBuildingTemplate`：
  - `go.AddOrGet<GasHeatRegulatorComponent>()`
  - `BuildingTemplates.CreateDefaultStorage(go)`（`showInUI = true`，`capacityKg = 2f`，默认存储修饰 `Hide`/`Seal`/`Insulate`）
  - `go.AddOrGet<ConduitConsumer>()`：`conduitType = Gas`、`consumptionRate = 1f`、`capacityKG = 2f * consumptionRate`、`wrongElementResult = Dump`、`forceAlwaysSatisfied = true`
- 端口位置：
  - 进气 `UtilityInputOffset = (0, 0)`（左下）
  - 出气 `UtilityOutputOffset = (1, 0)`（右下）
  - 电力 `PowerInputOffset = (1, 1)`（原 `(0, 0)` 与进气口重叠，已改）
  - 自动化 `LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(new CellOffset(0, 1))`
- `DoPostConfigureComplete`：`LogicOperationalController`、`PoweredActiveController.Def`、`KPrefabID.AddTag(GameTags.OverlayBehindConduits)`；
- 其他属性：2×2、`liquidconditioner_kanim`、`BUILDINGS.*.TIER2`、`MATERIALS.RAW_MINERALS`、`OnFloor`、`Overheatable = true`、`OverheatTemperature = 1273.15f`、`ExhaustKilowattsWhenActive = 0`、`SelfHeatKilowattsWhenActive = 0`、`Floodable = false`、`Entombable = true`、`ViewMode = OverlayModes.GasConduits.ID`、`AudioCategory = "HollowMetal"`、`PermittedRotations.Unrotatable`。

### 5.4 重写 `GasHeatRegulatorComponent.cs`（阶段 B 第一版）

- `[SerializationConfig(MemberSerialization.OptIn)]`
- `class GasHeatRegulatorComponent : KMonoBehaviour, ISaveLoadable, ISim200ms`
- `[Serialize] public float TargetTemperatureK = 293.15f;`（默认 20°C）
- 常量：`MIN_TEMPERATURE_K = 1f`、`MAX_TEMPERATURE_K = 2000f`；
- `[MyCmpReq]` 依赖：`Storage storage`、`Operational operational`、`ConduitConsumer consumer`、`BuildingComplete building`；
- `OnSpawn()` 获取建筑结构温度句柄 `GameComps.StructureTemperatures.GetHandle(gameObject)` 与 `outputCell = building.GetUtilityOutputCell()`；
- 阶段 B 初版带 `REGULATION_RATE_K_PER_S = 50f` 限速：每 200ms 最多改变 `50 * dt` K；
- 预留 UI 公共方法：`GetTargetTemperatureCelsius`、`SetTargetTemperatureCelsius`、`GetCurrentInputTemperatureCelsius`、`GetCurrentOutputTemperatureCelsius`、`IsRegulating`。

### 5.5 编译、部署与首次实测

- `Source\GasHeatRegulator.csproj` 恢复编译 `GasHeatRegulatorComponent.cs`；
- MSBuild 编译 0 错误（仅 4 个 `[MyCmpReq]` 字段未赋值的 CS0649 警告，属正常现象）；
- 部署到 Mods 目录：21:22:38，11776 字节，SHA256 前缀 `DD3B29C5EFF9`；
- 用户实测：**-25°C 的气体经过建筑后变成约 -2°C ~ 0°C**。方向正确（被加热约 23~25K），符合 50K/s × 约 0.5 秒停留时间的限速效果。

---

## 六、方案拍板：取消 50K/s 限速，一次到位

用户要求“温度必须变成面板设置的温度”，并授权我方选方案。最终给出并采用：

> **取消 50K/s 限速：气体单次经过直接把温度设为目标温度。**

保留部分：热量记账（`ProduceEnergy`）与安全范围钳制（1K ~ 2000K）、过热保护配置。

`GasHeatRegulatorComponent.cs` 的后续修改：

- 删除常量 `REGULATION_RATE_K_PER_S`；
- `TEMPERATURE_EPSILON` 由 0.5f 改为 0.01f；
- `UpdateState` 中移除 `step`/`maxStep` 渐近计算，改为：

```csharp
// 不限速：一次经过直接把气体温度设成面板设定的目标温度（只做安全范围钳制）
float newTemp = Mathf.Clamp(TargetTemperatureK, MIN_TEMPERATURE_K, MAX_TEMPERATURE_K);
```

---

## 七、阶段 C：控制面板（PLib 侧屏）

### 7.1 反编译核对 PLib 4.26 真实 API

使用 `decompile-type.ps1 -Dll ...\libs\PLib.dll` 与反射确认（所有 UI 类型在 `PeterHan.PLib.UI` 命名空间）：

- `PSliderSingle`：`MinValue`、`MaxValue`、`InitialValue`、`Increment`、`IntegersOnly`、`PreferredLength`、`FlexSize`、`ToolTip`、`OnValueChanged`（委托 `PUIDelegates.OnSliderChanged(GameObject source, float newValue)`）、`OnRealize` 事件、静态 `SetCurrentValue(GameObject realized, float value)`；**不存在** `Value`/`WholeNumber`/`StepSize`。
- `PLabel : PTextComponent`：`Text`、`TextStyle`、`TextAlignment`、`DynamicSize`、`FlexSize`、`AddOnRealize`；`PLabel.Build()` 真正创建的文本控件是子节点上的 `LocText`（继承 `TMPro.TextMeshProUGUI`）。
- `PPanel`：`Direction`、`Alignment`、`Spacing`、`Margin`、`FlexSize`、`BackColor`、`AddChild`、`AddOnRealize`、`Build`、`SetKleiBlueColor`/`SetKleiPinkColor`。
- `PUIDelegates` 委托签名：`OnSliderChanged(GameObject, float)`、`OnRealize(GameObject)`、`OnButtonPressed(GameObject)`、`OnTextChanged(GameObject, string)` 等。
- `PTextField`：`FieldType` 枚举（`Text`/`Integer`/`Float`）、`Text`、`PlaceholderText`、`MaxLength`、`MinWidth`、`OnTextChanged`、`OnRealize`、静态 `GetText(GameObject)`；注意 `FieldType.Integer` 底层用 `ContentType.IntegerNumber`，不允许输入负号。
- `PButton`：`Text`、`OnClick`、`AddOnRealize`、`SetKleiBlueStyle()` / `SetKleiPinkStyle()`。
- `PUIUtils.AddSideScreenContent<T>(GameObject uiPrefab = null) where T : SideScreenContent`：在 `DetailsScreen.Instance` 存在时创建 UI 根节点、挂 `BoxLayoutGroup` 与组件 `T` 并登记到 `SideScreenRef` 列表。
- `PUtil.InitLibrary(Boolean logVersion)`：初始化 PLib。
- `PUITuning.Fonts`：`TextDarkStyle`、`TextLightStyle`、`UIDarkStyle`、`UILightStyle`。
- 游戏侧：`SideScreenContent : KScreen`，虚方法 `IsValidForTarget(GameObject)`、`SetTarget(GameObject)`、`ClearTarget()`、`GetTitle()`；`DetailsScreen.OnPrefabInit()` 中会执行 `Instance = this;`，因此侧屏注册适合挂在 `OnPrefabInit` 的 Postfix。

### 7.2 重写 `Source\UI\GasHeatRegulatorSideScreen.cs`

- 继承 `SideScreenContent`，`GetTitle()` 返回「气体恒温调节器」；
- `OnPrefabInit()` 用 `PPanel` 垂直排列：
  - 目标温度 `PLabel`
  - 温度滑块 `PSliderSingle`（整数、-272 ~ 1726、默认 20、`Increment = 1`、`PreferredLength = 160`）
  - 上次进气温度、上次出气温度、状态 `PLabel`
- `SetTarget()` 取建筑上的 `GasHeatRegulatorComponent`；`ClearTarget()` 清空引用；
- `OnSliderValueChanged` 调用 `target.SetTargetTemperatureCelsius(newValue)` 并刷新面板；
- `Update()` 每帧节流 0.2 秒刷新读数；
- `RefreshSliderPosition()` 用 `PSliderSingle.SetCurrentValue` 同步滑条位置，并用 `suppressSliderCallback` 标志防止递归触发回调。

### 7.3 注册侧屏、初始化 PLib、打包依赖

- `Source\Patches\RegisterBuildingPatch.cs` 新增 `RegisterSideScreen_Patch`：

  ```csharp
  [HarmonyPatch(typeof(DetailsScreen), "OnPrefabInit")]
  public static class RegisterSideScreen_Patch
  {
      private static bool added;
      public static void Postfix()
      {
          if (added) return;
          if (DetailsScreen.Instance == null) return;
          added = true;
          PUIUtils.AddSideScreenContent<GasHeatRegulatorSideScreen>();
          Debug.Log("[GasHeatRegulator] Side screen registered.");
      }
  }
  ```

- `Source\GasHeatRegulatorMod.cs` 恢复 PLib 初始化：`using PeterHan.PLib.Core;` 并在 `OnLoad` 中 `PUtil.InitLibrary(false);`（在 `harmony.PatchAll` 之前）；
- `Source\GasHeatRegulator.csproj` 取消 UI 文件注释，把 `UI\GasHeatRegulatorSideScreen.cs` 加入编译；补 `UnityEngine.TextRenderingModule` 引用（`TextAnchor` 所需）；
- 把 `libs\PLib.dll` 复制到 Mod 部署目录与 `GasHeatRegulator.dll` 同目录，游戏加载本地 Mod 时会一并加载 `PLib.dll`；
- `mod_info.yaml` 版本升为 `1.0.2`；
- 部署（15872 字节，哈希前缀 `2FB1BD2934EC`），并把游戏重置为 `enabled: false` 的 `mods.json` 改回启用。

### 7.4 侧屏三轮实测修复

1. **第一轮：滑条可见，但所有文字都看不见**
   - 原因：面板是浅色背景，文字误用了 `PUITuning.Fonts.UILightStyle`（浅色字），白底白字。
   - 修改：`targetTempLabel` 改用 `PUITuning.Fonts.UIDarkStyle`，其余标签改用 `PUITuning.Fonts.TextDarkStyle`。
   - 部署哈希前缀 `F039D843FF12`。
2. **第二轮：文字能看见，但永远是初始值「目标温度: 20.0 °C / 暂无 / 待机」，拖滑条与气流都不更新**
   - 原因：构建后修改 PLib 的 `PLabel.Text` 属性不会刷新已创建的文本控件，真正显示的是子节点 `LocText`。
   - 修改：为四行文字各在 `AddOnRealize` 回调中用 `go.GetComponentInChildren<LocText>(true)` 保存 `LocText` 引用，刷新时直接写 `LocText.text`；新增 `using TMPro;` 与 csproj 引用 `Unity.TextMeshPro`、`UnityEngine.UI`（`LocText` 继承 `TextMeshProUGUI`→`MaskableGraphic`）。
   - 部署（16384 字节，哈希前缀 `937568456AC0`），用户确认文字随滑条和气流正常刷新。

---

## 八、名称、信息说明与 MISSING.STRINGS 修复

用户反馈选中建筑时界面显示：

```
MISSING.STRINGS.BUILDINGS.PREFABS.GASHEATREGULATOR.EFFECT
MISSING.STRINGS.BUILDINGS.PREFABS.GASHEATREGULATOR.DESC
```

并希望修改建筑名字与说明，解释机器如何用、如何运作。

### 8.1 根因

反编译 `Strings` 与 `StringTable` 后确认：`Strings.Add(params string[])` 会把传入数组当作“一串路径段 + 末尾值”递归写入 `StringTable.Add(idx, value)`。
初版一次调用传了 6 个字符串（三对 key, value），数组被错误解析成深层嵌套路径：`key1 → val1 → key2 → val2 → key3 → val3`，三个键实际都不存在，因此显示 `MISSING.STRINGS...`。

### 8.2 修复与最终文案

在 `Source\Patches\RegisterBuildingPatch.cs` 中改为**每条键值单独调用一次** `Strings.Add(key, value)`：

- **NAME**：`气体恒温调节器`（用 `UI.FormatAsLink("气体恒温调节器", id)`）
- **DESC**：
  > 一台可以直接改写管道气体温度的热交换装置。把气体管道接入左下角进气口和右下角出气口并通电，选中建筑后在右侧面板拖动滑条设定目标温度，气体经过一次就会被调整为设定值。
- **EFFECT**：
  > • 出气温度精确等于面板设定值（一次经过直接到位，不限速）。
  > • 气体从左下口进、右下口出；耗电 1W，可接自动化信号控制启停。
  > • 调温所需热量由建筑自身承担：加热气体时建筑降温，冷却气体时建筑升温，建筑温度会随之变化，超过 1000°C 会过热损坏。
  > • 可设定范围：-272°C ~ 1726°C。

同步修改：

- `GasHeatRegulatorSideScreen.cs` 的 `GetTitle()` 改为「气体恒温调节器」；
- 源目录 `strings\zh-CN.po` 三条 msgstr 同步更新；
- `mod_info.yaml` 版本升为 `1.0.3`；
- 重新编译部署（16384 字节，哈希前缀 `C4236C0AF65D`）。

---

## 九、新增手动输入整数温度

用户要求面板除滑块外支持输入整数温度。

### 9.1 修改 `GasHeatRegulatorSideScreen.cs`

在滑块下方新增横向 `PPanel("GHRInputRow")`，包含：

- `PLabel`：`手动输入(°C):`
- `PTextField("GHRTempInput")`：`Type = FieldType.Text`、`MaxLength = 6`、`MinWidth = 56`、初始文本 `20`、占位文本 `温度`（不用 `FieldType.Integer`，因为其内容校验不允许负号）
- `PButton("GHRApplyButton")`：`Text = "设定"`、`SetKleiBlueStyle()`

逻辑：

- `inputField.OnTextChanged = OnInputFieldChanged`（PLib 实际挂在 `TMP_InputField.onEndEdit` 上：回车或失焦触发）；
- `applyButton.OnClick = OnApplyButtonPressed`（读取 `PTextField.GetText(inputFieldObject)` 后应用）；
- `OnInputFieldRealized` 保存 `inputFieldObject` 与 `inputFieldComponent = realized.GetComponent<TMP_InputField>()`；
- 新增 `ApplyTypedTemperature(string raw)`：
  - 用 `int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out typed)` 解析整数；
  - 输入非法或为空 → 调用 `RefreshInputFieldText()` 恢复显示当前目标温度；
  - 合法 → `Mathf.Clamp(typed, -272f, 1726f)` 后调用 `target.SetTargetTemperatureCelsius(clamped)`，再刷新目标温度标签、滑块位置、输入框文本和读数；
- 新增 `RefreshInputFieldText()`：`Mathf.RoundToInt(target.GetTargetTemperatureCelsius()).ToString()` 写回 `inputFieldComponent.text`；
- 滑条回调 `OnSliderValueChanged` 增加 `RefreshInputFieldText()`；`RefreshAll(true)` 增加 `RefreshInputFieldText()`；`SetTarget` 时输入框显示当前目标温度；
- 新增 `using System.Globalization;`、`using TMPro;`。

### 9.2 编译与部署

- 首次编译报 `CS0165 使用了未赋值的局部变量“typed”`，将 `int typed;` 改为 `int typed = 0;` 后编译通过；
- 第一次部署时游戏仍在运行（`OniMoono` 占用 DLL）未能覆盖，用户完全退出后部署成功；
- 最终部署：18432 字节，哈希前缀 `0A6758B56F20`；`mods.json` 同步设为启用；
- 用户测试后确认：「不错，这个 mod 完全可以使用了」。

---

## 十、GitHub 仓库创建与上传

1. 用户要求创建一个专门存放《缺氧》Mod 的 GitHub 仓库并上传本 Mod 项目；
2. 使用已配置的 `github-operations` 技能（账号 `N0-1-C`，令牌来自长期记忆，不写入仓库或文档）；
3. 调用 REST API 创建公开仓库 **`N0-1-C/oni-mods`**（默认分支 `main`，描述“《缺氧》游戏 Mod 集合 | Oxygen Not Included mods”）；
4. 本地整理干净的上传目录（排除 `.vs`、`Source/obj`、`.pdb`）：
   - 根目录：`README.md`（仓库说明 + Mod 列表 + 目录约定）、`.gitignore`
   - `GasHeatRegulator/`：`README.md`（重写为与最终实现一致的说明：功能、安装、编译、项目结构、实现原理、参考 API 注意事项、更新日志）、`GasHeatRegulator.dll`、`PLib.dll`、`mod_info.yaml`、`libs/PLib.dll`、`strings/zh-CN.po`、`Source/` 全部 6 个源文件；
5. 空仓库无法直接创建 Git blob（HTTP 409 Git Repository is empty），先用 Contents API 写入根 `README.md` 生成初始提交 `0357e71`；再用 Git Data API 创建所有 blob → tree → commit `fbf68f1`（提交信息 `feat: 添加气体恒温调节器 mod (v1.0.3)`）→ 更新 `refs/heads/main`；
6. 用 API 验证仓库为公开、文件列表与提交记录齐全；临时上传脚本（含令牌）已删除。

---

## 十一、最终项目文件清单与职责

### 11.1 工程与部署目录

```
GasHeatRegulator/
├── GasHeatRegulator.dll                 # 最终编译产物（18432 字节，可安装）
├── mod_info.yaml                        # minimumSupportedBuild 766861, APIVersion 2, version 1.0.3
├── PLib.dll                             # 部署目录中的运行依赖（与 DLL 同目录）
├── libs/
│   └── PLib.dll                         # 编译引用（PLib 4.26.0）
├── Source/
│   ├── GasHeatRegulator.csproj          # .NET Framework 4.8 工程，OutputPath=..\
│   ├── GasHeatRegulatorMod.cs           # UserMod2 入口：PUtil.InitLibrary(false) + Harmony PatchAll
│   ├── GasHeatRegulatorConfig.cs        # IBuildingConfig：建筑定义与官方 ConduitConsumer+Storage 组合
│   ├── GasHeatRegulatorComponent.cs     # ISim200ms 调温逻辑、热量记账、UI 公共方法
│   ├── Patches/
│   │   └── RegisterBuildingPatch.cs     # 建筑/文本/建造菜单/科技/侧屏注册补丁
│   └── UI/
│       └── GasHeatRegulatorSideScreen.cs# PLib 侧屏：滑块 + 整数输入 + 读数
├── strings/
│   └── zh-CN.po                         # 中文本地化文本（与代码键一致）
├── README.md                            # 项目说明（最终版）
└── （本机 VS 生成物：.vs/、Source/obj/、*.pdb，不过 GitHub）
```

### 11.2 代码文件职责与关键改动汇总

| 文件 | 最终状态 / 关键改动 |
| --- | --- |
| `mod_info.yaml` | 从缺 `APIVersion` 被判定过期 → 重写为标准格式；版本 1.0.1 → 1.0.2 → 1.0.3 |
| `GasHeatRegulatorMod.cs` | Harmony 1.x → `HarmonyLib` 2.x；阶段 A 暂删 PLib 初始化 → 阶段 C 恢复 `PUtil.InitLibrary(false)` |
| `GasHeatRegulatorConfig.cs` | 修正动画名 `liquidconditioner_kanim`；移除 `ConduitDispenser`；官方 `Storage` + `ConduitConsumer`；端口偏移修正为进气 (0,0)/出气 (1,0)/电力 (1,1)/自动化 (0,1)；PostConfigure 加 `LogicOperationalController`、`PoweredActiveController.Def`、`OverlayBehindConduits` |
| `GasHeatRegulatorComponent.cs` | 按 `AirConditioner` 重写；从 50K/s 限速改为单次经过直接设为目标温度；保留 `ProduceEnergy` 热量记账、`AddElement` 输出、疾病值按比例扣除、`operational.SetActive`；提供摄氏度读写与状态查询方法 |
| `RegisterBuildingPatch.cs` | `Strings.Add` 改为每对 key,value 单独调用一次（修复 MISSING.STRINGS）；增加 `registered` 守卫与科技节点 `Contains` 判重；新增 `RegisterSideScreen_Patch`（`DetailsScreen.OnPrefabInit` Postfix + 幂等守卫） |
| `GasHeatRegulatorSideScreen.cs` | 用 PLib 真实 API 全面重写；修复文字颜色（浅色→深色样式）；修复文字刷新（`PLabel.Text`→`LocText.text`）；新增手动整数输入框与「设定」按钮、非法输入恢复、数值钳制与双向同步；0.2 秒节流刷新读数 |
| `GasHeatRegulator.csproj` | 目标框架 4.7.1 → 4.8；新增 `UnityEngine.CoreModule`、`UnityEngine.TextRenderingModule`、`Unity.TextMeshPro`、`UnityEngine.UI` 引用；编译包含 Mod/Config/Component/Patch/UI 全部 5 个源文件 |
| `strings/zh-CN.po`、`README.md` | 同步最终中文名称与说明；README 重写为最终版功能/安装/编译/原理文档 |

### 11.3 开发辅助文件（聊天目录，未部署进游戏）

- `C:\Users\57764\Doubao\chats\2026-12-18\new-chat-1\缺氧Mod检查报告.md`
- `C:\Users\57764\Doubao\chats\2026-12-18\new-chat-1\GasHeatRegulator修复指令.md`
- `C:\Users\57764\Doubao\chats\2026-12-18\new-chat-1\decompile-type.ps1`（支持 `-TypeName`、`-Dll`）
- `C:\Users\57764\Doubao\chats\2026-12-18\new-chat-1\api-probe.ps1`
- `C:\Users\57764\Doubao\chats\2026-12-18\new-chat-1\decompiled-AirConditioner.cs`
- `C:\Users\57764\Doubao\chats\2026-12-18\new-chat-1\decompiled-AirConditionerConfig.cs`
- `C:\Users\57764\Doubao\chats\2026-12-18\new-chat-1\decompiled-Building.cs`

---

## 十二、实测验证记录

### 已实测通过

1. **阶段 A**：MSBuild 编译通过；游戏加载无相关报错；用户确认「建筑可以放下了」（可选中、可放置，名称/说明尚未修复前曾显示 MISSING，后于第八节修复）。
2. **阶段 B（50K/s 限速版）**：-25°C 气体经过后约 -2°C ~ 0°C，说明进/出管道、Storage、调温方向与热量记账路径工作正常。
3. **取消限速后**：用户测试「能正常使用，温度正常变化」。
4. **侧屏**：修复颜色与 `LocText` 刷新后，滑块拖动时目标温度文字实时变化；进气/出气读数与状态随运行刷新。
5. **名称与说明**：修复 `Strings.Add` 后界面不再出现 MISSING.STRINGS。
6. **手动输入**：整数输入 + 设定按钮可用；用户最终确认「不错，这个 mod 完全可以使用了」。

### 已按官方模式实现、但未单独做过专项实测的内容

- 自动化信号控制启停（沿用 `LogicOperationalController` + `PoweredActiveController.Def` 官方组合）；
- 1000°C 过热损坏、建筑自身吸热/放热后的温度变化幅度；
- 存档/读档后 `TargetTemperatureK` 的序列化恢复（字段已标 `[Serialize]`）；
- 不同气体种类（仅按 `pe.Element.IsGas` 过滤，未逐种测试）。

---

## 十三、踩坑与经验总结

| 问题 | 原因 | 正确做法 |
| --- | --- | --- |
| 编造 API 导致编译/运行失败 | 凭印象写接口 | 每个游戏/PLib API 先用反编译或反射核对真实签名与存在性 |
| `mod_info.yaml` 模板过期 | 缺 `APIVersion: 2` | 按当前版本可用 Mod 的标准格式填写 |
| 动画崩溃 `First anim file needs to be non-null` | 动画名 `liquid_conditioner_kanim` 不存在 | 从 DLL 字符串查得 `liquidconditioner_kanim` |
| 重复注册崩溃 | `LoadGeneratedBuildings`/`Db.Initialize` 各调用两次 | 静态标志 + `Contains` 判重 |
| 缺 `Storage` 报错 | `ConduitConsumer` 需要 Storage | 用 `BuildingTemplates.CreateDefaultStorage(go)` |
| 改 DLL 失败/仍是旧行为 | 游戏运行时 DLL 被占用 | 完全退出游戏再部署，并用 `Get-FileHash` 核对 |
| 部署后 Mod 未生效 | 崩溃后 `mods.json` 中 `enabled: false` | 改回 `true` 或在游戏 Mods 菜单重新勾选 |
| 界面显示 `MISSING.STRINGS...` | `Strings.Add` 一次传了多对键值，被解析成嵌套路径 | 每个键值单独调用一次 `Strings.Add(key, value)` |
| 侧屏文字看不见 | 浅色面板上用 `UILightStyle` 白字 | 浅色背景用 `TextDarkStyle` / `UIDarkStyle` |
| 面板文字不刷新 | 改 `PLabel.Text` 不会刷新已构建的控件 | 保存实现后的 `LocText` 并改 `LocText.text` |
| `FieldType.Integer` 不能输负数 | 底层 `ContentType.IntegerNumber` 不接受 `-` | 用 `FieldType.Text` + 自行 `int.TryParse` 校验 |
| PLib `OnSliderChanged` 回调类型不匹配 | 不是 `Action<float>` | 使用 `(GameObject source, float newValue)` 委托 |
| 空仓库创建 blob 报 409 | Git Data API 在空仓库上不能直接建 blob | 先用 Contents API 写一个文件初始化分支，再建树提交 |

---

## 十四、对原始《GasHeatRegulator 开发文档.md》的校正

用户提供的原文档（生成时间 2026-12-18 23:00）对最终代码的摘录大体与工程一致，但以下过程描述与实际执行情况不符，阅读时请以本记录为准：

1. **阶段 B 当时并未实现“气体经过一次直接调节至目标温度”**：阶段 B 第一版实现了 `REGULATION_RATE_K_PER_S = 50f` 的限速（所以 -25°C 气体只变成约 -2~0°C）；“取消限速、一次到位”是在用户要求“温度必须变成面板设置的温度”之后才做的后续改动。
2. **热量记账方式**：实际调用的是 `GameComps.StructureTemperatures.ProduceEnergy(structureTemperature, 0f - heatKj, "GasHeatRegulator", dt)` 记到建筑结构温度上，并非“记到建筑 PrimaryElement 的 InternalEnergy 上”。
3. **“未编译验证 / 未游戏内测试 / 需用户在 VS 中编译验证 / 当前环境无法运行 MSBuild”均不成立**：本机已安装 VS 18 Community 的 MSBuild，全程实际执行了多次编译（0 错误）并部署进游戏由用户实测；原文档的“已知限制”是过时状态。
4. **原文档声称的测试项（“进气 100°C 氧气、目标 20°C 出口收敛；断电/红信号停止；存档读档保留”）未实际执行**：实际测试记录是 -25°C 气体在 50K/s 版本下变为约 -2~0°C，以及最终版本用户确认温度正常变化、面板可用。其余功能只是按官方模式实现，未经专项测试。
5. **版本号时间线**：`mod_info.yaml` 在阶段 A 修复后为 `1.0.1`，阶段 C 侧屏完成后升为 `1.0.2`，改名与文案更新后升为 `1.0.3`；原文档把 v1.0.2 写成“修复指令文档”、v1.0.3 写成“阶段 A/B/C 重构”，与实际版本号使用不一致。
6. **`Strings.Add` 签名的表述**：原文档写“第二参数应为 `string[]`”容易误导；实际 signature 是 `Strings.Add(params string[])`，一次调用只应传一对 `(key, value)`，否则会被 `StringTable.Add` 当成嵌套路径解析（这正是 `MISSING.STRINGS` 的根因）。
7. **`README.md`、`strings/zh-CN.po` 已是最终版本**：最终 README 已按 v1.0.3 重写，`strings/zh-CN.po` 三条文本与代码一致；另外 GitHub 仓库中新增了根目录 `README.md` 与 `.gitignore`。
---

## 附录 A：最终源码全文（自包含复现用）

> 说明：本附录收录 v1.0.3 的完整最终文件内容，配合第二节的软件环境即可从零复现。二进制文件 `PLib.dll` 无法以文本内嵌，获取方式见 A.9。

### A.1 mod_info.yaml

文件路径：`mod_info.yaml`

```yaml
minimumSupportedBuild: 766861
APIVersion: 2
requiredDlcIds: []
forbiddenDlcIds: []
version: "1.0.3"
```

### A.2 Source/GasHeatRegulatorMod.cs

文件路径：`Source/GasHeatRegulatorMod.cs`

```csharp
using System.Collections.Generic;
using HarmonyLib;
using KMod;
using PeterHan.PLib.Core;
using UnityEngine;

namespace GasHeatRegulator
{
    /// <summary>
    /// Mod entry point. Inherits from UserMod2 for the latest modding API.
    /// Applies all Harmony patches on load.
    /// Phase C: initializes PLib before applying patches (side screen uses PLib UI).
    /// </summary>
    public class GasHeatRegulatorMod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);

            // 初始化 PLib（必须在任何 PLib UI 组件被创建之前调用）
            PUtil.InitLibrary(false);

            // Patch all Harmony patches in this assembly
            harmony.PatchAll(GetType().Assembly);

            UnityEngine.Debug.Log($"[GasHeatRegulator] Mod loaded successfully.");
        }

        public override void OnAllModsLoaded(Harmony harmony, IReadOnlyList<Mod> mods)
        {
            base.OnAllModsLoaded(harmony, mods);
            UnityEngine.Debug.Log($"[GasHeatRegulator] All mods loaded. {mods.Count} mods active.");
        }
    }
}
```

### A.3 Source/GasHeatRegulatorConfig.cs

文件路径：`Source/GasHeatRegulatorConfig.cs`

```csharp
using System.Collections.Generic;
using TUNING;
using UnityEngine;

namespace GasHeatRegulator
{
    /// <summary>
    /// Building configuration for the Gas Heat Regulator.
    /// Phase B: follows the official AirConditionerConfig / LiquidConditionerConfig pattern:
    /// ConduitConsumer + Storage (gas buffered there) + custom GasHeatRegulatorComponent
    /// that pushes temperature-adjusted gas back into the pipe via gasConduitFlow.AddElement.
    /// No ConduitDispenser is used (the official conditioner buildings don't use one either).
    /// </summary>
    public class GasHeatRegulatorConfig : IBuildingConfig
    {
        public const string ID = "GasHeatRegulator";

        private static readonly List<Storage.StoredItemModifier> StoredItemModifiers = new List<Storage.StoredItemModifier>
        {
            Storage.StoredItemModifier.Hide,
            Storage.StoredItemModifier.Seal,
            Storage.StoredItemModifier.Insulate
        };

        public override BuildingDef CreateBuildingDef()
        {
            BuildingDef def = BuildingTemplates.CreateBuildingDef(
                id:                     ID,
                width:                  2,
                height:                 2,
                anim:                   "liquidconditioner_kanim",  // verified real kanim asset name
                hitpoints:              BUILDINGS.HITPOINTS.TIER2,
                construction_time:      BUILDINGS.CONSTRUCTION_TIME_SECONDS.TIER2,
                construction_mass:      BUILDINGS.CONSTRUCTION_MASS_KG.TIER2,
                construction_materials: MATERIALS.RAW_MINERALS,
                melting_point:          BUILDINGS.MELTING_POINT_KELVIN.TIER3,
                build_location_rule:    BuildLocationRule.OnFloor,
                decor:                  BUILDINGS.DECOR.PENALTY.TIER1,
                noise:                  NOISE_POLLUTION.NOISY.TIER1
            );

            // --- Power ---
            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = 1f;
            def.PowerInputOffset = new CellOffset(1, 1);   // top-right (was (0,0), which overlapped the gas input port)

            // --- Gas pipeline input ---
            def.InputConduitType = ConduitType.Gas;
            def.UtilityInputOffset = new CellOffset(0, 0);  // bottom-left

            // --- Gas pipeline output ---
            def.OutputConduitType = ConduitType.Gas;
            def.UtilityOutputOffset = new CellOffset(1, 0); // bottom-right

            // --- Automation port ---
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(
                new CellOffset(0, 1));

            // --- Thermal properties: heat-neutral ---
            def.ExhaustKilowattsWhenActive = 0f;
            def.SelfHeatKilowattsWhenActive = 0f;
            def.Overheatable = true;
            def.OverheatTemperature = 1273.15f;  // 1000 °C

            // --- Misc ---
            def.Floodable = false;
            def.Entombable = true;
            def.ViewMode = OverlayModes.GasConduits.ID;
            def.AudioCategory = "HollowMetal";
            def.PermittedRotations = PermittedRotations.Unrotatable;

            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            // Room constraint tag
            go.GetComponent<KPrefabID>().AddTag(
                RoomConstraints.ConstraintTags.IndustrialMachinery);

            // --- Runtime behavior component (Phase B) ---
            go.AddOrGet<GasHeatRegulatorComponent>();

            // --- Storage (required by ConduitConsumer; gas waits here between ticks) ---
            Storage storage = BuildingTemplates.CreateDefaultStorage(go);
            storage.showInUI = true;
            storage.capacityKg = 2f;   // = 2 x consumptionRate (same ratio as LiquidConditionerConfig)
            storage.SetDefaultStoredItemModifiers(StoredItemModifiers);

            // --- Gas conduit input consumer ---
            ConduitConsumer consumer = go.AddOrGet<ConduitConsumer>();
            consumer.conduitType = ConduitType.Gas;
            consumer.consumptionRate = 1f;           // 1 kg/s gas intake rate
            consumer.capacityKG = 2f * consumer.consumptionRate;
            consumer.wrongElementResult = ConduitConsumer.WrongElementResult.Dump;
            consumer.forceAlwaysSatisfied = true;    // accept any gas element
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGetDef<PoweredActiveController.Def>();
            go.GetComponent<KPrefabID>().AddTag(GameTags.OverlayBehindConduits);
        }
    }
}
```

### A.4 Source/GasHeatRegulatorComponent.cs

文件路径：`Source/GasHeatRegulatorComponent.cs`

```csharp
using System;
using System.Collections.Generic;
using KSerialization;
using UnityEngine;

namespace GasHeatRegulator
{
    /// <summary>
    /// Runtime behavior for the Gas Heat Regulator building.
    ///
    /// Phase B: rewritten after the official <c>AirConditioner</c> component
    /// (used by the game's Aquatuner "LiquidConditioner" and Thermo Regulator "AirConditioner")
    /// decompiled from Assembly-CSharp.dll:
    ///   - ConduitConsumer moves gas from the input pipe into this building's Storage.
    ///   - Every Sim200ms tick, gas in Storage is pushed back into the gas conduit
    ///     network at the building's output cell via
    ///     <c>Game.Instance.gasConduitFlow.AddElement(...)</c> with its temperature
    ///     set DIRECTLY to the player-set target (no rate limit: one pass through
    ///     the regulator is enough to reach the exact target temperature).
    ///   - The heat energy taken from / given to the gas is accounted against the
    ///     building's own thermal mass via <c>StructureTemperatures.ProduceEnergy</c>,
    ///     so the operation is heat-neutral towards the environment:
    ///     cooling gas warms the building, heating gas cools the building.
    /// </summary>
    [SerializationConfig(MemberSerialization.OptIn)]
    public class GasHeatRegulatorComponent : KMonoBehaviour, ISaveLoadable, ISim200ms
    {
        // --- Serialized state (persisted across saves) ---
        [Serialize] public float TargetTemperatureK = 293.15f;   // Default: 20 °C

        // --- Constants ---
        public const float MIN_TEMPERATURE_K = 1.0f;             // 1 K = -272.15 °C
        public const float MAX_TEMPERATURE_K = 2000.0f;          // 2000 K = 1726.85 °C
        private const float TEMPERATURE_EPSILON = 0.01f;

        // --- Required components (resolved automatically by the game at spawn) ---
        [MyCmpReq] private Storage storage;
        [MyCmpReq] private Operational operational;
        [MyCmpReq] private ConduitConsumer consumer;
        [MyCmpReq] private BuildingComplete building;

        // --- Runtime state ---
        private HandleVector<int>.Handle structureTemperature;
        private int outputCell = -1;
        private float lastInputTempK = float.NaN;
        private float lastOutputTempK = float.NaN;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            structureTemperature = GameComps.StructureTemperatures.GetHandle(base.gameObject);
            outputCell = building.GetUtilityOutputCell();
        }

        /// <summary>
        /// Called by the simulation every 200 ms. Mirrors AirConditioner.Sim200ms.
        /// </summary>
        public void Sim200ms(float dt)
        {
            if (operational != null && !operational.IsOperational)
            {
                operational.SetActive(false);
                return;
            }
            UpdateState(dt);
        }

        private void UpdateState(float dt)
        {
            bool active = consumer.IsSatisfied;

            List<GameObject> items = storage.items;
            for (int i = 0; i < items.Count; i++)
            {
                PrimaryElement pe = items[i].GetComponent<PrimaryElement>();
                if (pe == null || pe.Mass <= 0f || !pe.Element.IsGas)
                    continue;

                active = true;
                lastInputTempK = pe.Temperature;

                // 不限速：一次经过直接把气体温度设成面板设定的目标温度（只做安全范围钳制）
                float newTemp = Mathf.Clamp(TargetTemperatureK, MIN_TEMPERATURE_K, MAX_TEMPERATURE_K);

                // Push the regulated gas back into the gas conduit at the output cell.
                float moved = Game.Instance.gasConduitFlow.AddElement(
                    outputCell, pe.ElementID, pe.Mass, newTemp, pe.DiseaseIdx, pe.DiseaseCount);

                pe.KeepZeroMassObject = true;
                float ratio = (pe.Mass > 0f) ? moved / pe.Mass : 0f;
                int diseaseDelta = (int)(pe.DiseaseCount * ratio);
                pe.Mass -= moved;
                pe.ModifyDiseaseCount(-diseaseDelta, "GasHeatRegulator.UpdateState");

                // Heat energy (kJ) exchanged with the gas:
                //   negative heatKj -> gas was cooled  -> building absorbs the heat
                //   positive heatKj -> gas was heated  -> building supplies the heat
                float heatKj = (newTemp - pe.Temperature) * pe.Element.specificHeatCapacity * moved;
                GameComps.StructureTemperatures.ProduceEnergy(
                    structureTemperature, 0f - heatKj, "GasHeatRegulator", dt);

                lastOutputTempK = newTemp;
                break;
            }

            operational.SetActive(active);
        }

        // --- Public API for the UI side screen (Phase C) ---

        public float GetTargetTemperatureCelsius()
        {
            return TargetTemperatureK - 273.15f;
        }

        public void SetTargetTemperatureCelsius(float celsius)
        {
            TargetTemperatureK = Mathf.Clamp(celsius + 273.15f, MIN_TEMPERATURE_K, MAX_TEMPERATURE_K);
        }

        public float GetCurrentInputTemperatureCelsius()
        {
            return float.IsNaN(lastInputTempK) ? float.NaN : lastInputTempK - 273.15f;
        }

        public float GetCurrentOutputTemperatureCelsius()
        {
            return float.IsNaN(lastOutputTempK) ? float.NaN : lastOutputTempK - 273.15f;
        }

        public bool IsRegulating()
        {
            if (!operational.IsOperational || float.IsNaN(lastInputTempK))
                return false;
            return Math.Abs(TargetTemperatureK - lastInputTempK) >= TEMPERATURE_EPSILON;
        }
    }
}
```

### A.5 Source/Patches/RegisterBuildingPatch.cs

文件路径：`Source/Patches/RegisterBuildingPatch.cs`

```csharp
using HarmonyLib;
using KMod;
using PeterHan.PLib.UI;
using STRINGS;
using UnityEngine;

namespace GasHeatRegulator
{
    /// <summary>
    /// Harmony patches to register the Gas Heat Regulator building.
    /// Phase A: registration only, no UI side screen yet.
    ///
    /// NOTE: the game calls GeneratedBuildings.LoadGeneratedBuildings / Db.Initialize
    /// more than once during startup (observed twice in Player.log), so every
    /// registration step below MUST be idempotent (guard flags / Contains checks).
    /// </summary>

    // --- Register display strings and add to build menu ---
    [HarmonyPatch(typeof(GeneratedBuildings), "LoadGeneratedBuildings")]
    public static class RegisterBuilding_Patch
    {
        private static bool registered;

        public static void Prefix()
        {
            if (registered)
                return;
            registered = true;

            string id = GasHeatRegulatorConfig.ID;
            string upperId = id.ToUpperInvariant();

            // 注意：Strings.Add(params string[]) 的每个数组会被 StringTable.Add 当作
            // “一段路径 + 结尾的值”递归解析，因此一次调用只能传一对 key,value：
            //   Strings.Add("完整键名", "文本")
            // 之前传 6 个元素（三对）会被错误地当成深层嵌套路径，导致界面显示 MISSING.STRINGS...
            Strings.Add(
                $"STRINGS.BUILDINGS.PREFABS.{upperId}.NAME",
                UI.FormatAsLink("气体恒温调节器", id));
            Strings.Add(
                $"STRINGS.BUILDINGS.PREFABS.{upperId}.DESC",
                "一台可以直接改写管道气体温度的热交换装置。把气体管道接入左下角进气口和右下角出气口并通电，选中建筑后在右侧面板拖动滑条设定目标温度，气体经过一次就会被调整为设定值。");
            Strings.Add(
                $"STRINGS.BUILDINGS.PREFABS.{upperId}.EFFECT",
                "• 出气温度精确等于面板设定值（一次经过直接到位，不限速）。\n• 气体从左下口进、右下口出；耗电 1W，可接自动化信号控制启停。\n• 调温所需热量由建筑自身承担：加热气体时建筑降温，冷却气体时建筑升温，建筑温度会随之变化，超过 1000°C 会过热损坏。\n• 可设定范围：-272°C ~ 1726°C。");

            ModUtil.AddBuildingToPlanScreen("HVAC", id);
            Debug.Log("[GasHeatRegulator] Registered strings + plan screen entry (once).");
        }
    }

    // --- Add to tech tree ---
    [HarmonyPatch(typeof (Db), "Initialize")]
    public static class AddToTechTree_Patch
    {
        public static void Postfix()
        {
            Db db = Db.Get();
            Tech targetTech = db.Techs.Get("TemperatureModulation");
            if (targetTech == null)
            {
                Debug.LogWarning("[GasHeatRegulator] TemperatureModulation tech not found.");
                return;
            }

            if (!targetTech.unlockedItemIDs.Contains(GasHeatRegulatorConfig.ID))
            {
                targetTech.unlockedItemIDs.Add(GasHeatRegulatorConfig.ID);
                Debug.Log("[GasHeatRegulator] Added to tech tree: TemperatureModulation");
            }
        }
    }

    // --- Phase C: register the PLib control-panel side screen ---
    // DetailsScreen.OnPrefabInit 之后 DetailsScreen.Instance 才可用，
    // 此时调用 PLib 的 AddSideScreenContent<T>() 注册侧屏。
    // 该补丁必须幂等（防止重复注册同一个侧屏）。
    [HarmonyPatch(typeof(DetailsScreen), "OnPrefabInit")]
    public static class RegisterSideScreen_Patch
    {
        private static bool added;

        public static void Postfix()
        {
            if (added)
                return;
            if (DetailsScreen.Instance == null)
                return;

            added = true;
            PUIUtils.AddSideScreenContent<GasHeatRegulatorSideScreen>();
            Debug.Log("[GasHeatRegulator] Side screen registered.");
        }
    }
}
```

### A.6 Source/UI/GasHeatRegulatorSideScreen.cs

文件路径：`Source/UI/GasHeatRegulatorSideScreen.cs`

```csharp
using System;
using System.Globalization;
using PeterHan.PLib.UI;
using TMPro;
using UnityEngine;

namespace GasHeatRegulator
{
    /// <summary>
    /// 气体热量调节器的“控制面板”侧屏（Phase C）。
    ///
    /// 基于 PLib 4.26 的真实 API（已反编译核对）：
    ///   - PPanel：Direction / Alignment / Spacing / Margin / FlexSize / AddChild
    ///   - PLabel：Text / TextStyle / TextAlignment / DynamicSize，构建后其子节点上
    ///     挂着游戏真正的文本控件 LocText（TMPro）——注意：构建完成后改 PLabel.Text
    ///     不会刷新屏幕，必须改 LocText.text！
    ///   - PSliderSingle：MinValue / MaxValue / InitialValue / IntegersOnly / Increment /
    ///                    PreferredLength / OnValueChanged(GameObject, float) /
    ///                    OnRealize(GameObject) / 静态 SetCurrentValue(GameObject, float)
    ///
    /// 工作方式：
    ///   - 当玩家选中“气体热量调节器”建筑时，DetailsScreen 会调用 SetTarget()；
    ///   - 拖动滑条 -> 直接调用组件 SetTargetTemperatureCelsius() 修改目标温度；
    ///   - 面板实时显示目标温度、上次进气温度、上次出气温度与运行状态。
    /// </summary>
    public class GasHeatRegulatorSideScreen : SideScreenContent
    {
        // 与 GasHeatRegulatorComponent 的范围保持一致（开尔文 1K ~ 2000K）
        private const float MIN_TEMP_C = -272f;   // 约 1K
        private const float MAX_TEMP_C = 1726f;   // 约 2000K
        private const float DEFAULT_TEMP_C = 20f; // 默认 20°C

        private GasHeatRegulatorComponent target;

        // UI 元素（由 PLib 构建）
        private GameObject sliderObject;          // 滑条根节点，用于 SetCurrentValue
        private LocText targetTempText;           // 界面上真正显示的文本控件
        private LocText inputTempText;
        private LocText outputTempText;
        private LocText statusText;
        private GameObject inputFieldObject;         // 手动输入框根节点
        private TMP_InputField inputFieldComponent; // 输入框的 TMP 组件（用于程序刷新显示的数值）

        // 防止“程序刷新滑条显示”反过来触发 OnValueChanged 造成递归
        private bool suppressSliderCallback;
        // 控制面板读数刷新节流（每 0.2 秒刷新一次）
        private float refreshTimer;
        private bool built;

        // 侧屏标题（显示在右侧面板标题栏）
        public override string GetTitle()
        {
            return "气体恒温调节器";
        }

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();

            // --- 主面板：竖直排列 ---
            PPanel panel = new PPanel("GHRPanel")
            {
                Direction = PanelDirection.Vertical,
                Alignment = TextAnchor.UpperLeft,
                Spacing = 6,
                Margin = new RectOffset(6, 6, 6, 6),
                FlexSize = new Vector2(0f, 1f)
            };

            // --- 目标温度文本 ---
            PLabel targetLabel = new PLabel("GHRTargetLabel")
            {
                Text = "目标温度: " + DEFAULT_TEMP_C.ToString("0.0") + " °C",
                TextStyle = PUITuning.Fonts.UIDarkStyle,
                TextAlignment = TextAnchor.MiddleLeft,
                DynamicSize = true,
                FlexSize = new Vector2(1f, 0f)
            };
            targetLabel.AddOnRealize(go => targetTempText = FindLocText(go, targetTempText));
            panel.AddChild(targetLabel);

            // --- 温度滑条：整数摄氏度（-272 ~ 1726 °C） ---
            PSliderSingle slider = new PSliderSingle("GHRTargetSlider")
            {
                IntegersOnly = true,
                MinValue = MIN_TEMP_C,
                MaxValue = MAX_TEMP_C,
                InitialValue = DEFAULT_TEMP_C,
                Increment = 1f,
                PreferredLength = 160f,
                FlexSize = new Vector2(1f, 0f),
                ToolTip = "拖动设置目标气体温度，单位为摄氏度（°C）"
            };
            // 注意：PLib 的 OnValueChanged 是 PUIDelegates.OnSliderChanged(GameObject, float)
            slider.OnValueChanged = OnSliderValueChanged;
            slider.OnRealize += OnSliderRealized;
            panel.AddChild(slider);

            // --- 手动输入整数温度：输入框 + “设定”按钮 ---
            PPanel inputRow = new PPanel("GHRInputRow")
            {
                Direction = PanelDirection.Horizontal,
                Alignment = TextAnchor.MiddleLeft,
                Spacing = 6,
                FlexSize = new Vector2(1f, 0f)
            };

            PLabel inputTip = new PLabel("GHRInputTip")
            {
                Text = "手动输入(°C):",
                TextStyle = PUITuning.Fonts.TextDarkStyle,
                TextAlignment = TextAnchor.MiddleLeft,
                DynamicSize = true
            };
            inputRow.AddChild(inputTip);

            // 注意：FieldType.Integer 的内容校验不允许负号，所以用普通文本 + 自己解析整数
            PTextField inputField = new PTextField("GHRTempInput")
            {
                Text = DEFAULT_TEMP_C.ToString("0"),
                PlaceholderText = "温度",
                Type = PTextField.FieldType.Text,
                MaxLength = 6,
                MinWidth = 56,
                FlexSize = new Vector2(1f, 0f),
                TextStyle = PUITuning.Fonts.TextDarkStyle,
                ToolTip = "输入整数摄氏度（例如 20 或 -25），按回车或点击“设定”生效"
            };
            // 回车 / 失焦时触发（PLib 的 OnTextChanged 实际挂在 onEndEdit 上）
            inputField.OnTextChanged = OnInputFieldChanged;
            inputField.AddOnRealize(OnInputFieldRealized);
            inputRow.AddChild(inputField);

            PButton applyButton = new PButton("GHRApplyButton")
            {
                Text = "设定",
                ToolTip = "把输入框中的整数温度设为目标温度"
            };
            applyButton.SetKleiBlueStyle();
            applyButton.OnClick = OnApplyButtonPressed;
            inputRow.AddChild(applyButton);

            panel.AddChild(inputRow);

            // --- 读数/状态文本 ---
            PLabel inputLabel = new PLabel("GHRInputLabel")
            {
                Text = "上次进气温度: 暂无",
                TextStyle = PUITuning.Fonts.TextDarkStyle,
                TextAlignment = TextAnchor.MiddleLeft,
                DynamicSize = true,
                FlexSize = new Vector2(1f, 0f)
            };
            inputLabel.AddOnRealize(go => inputTempText = FindLocText(go, inputTempText));
            panel.AddChild(inputLabel);

            PLabel outputLabel = new PLabel("GHROutputLabel")
            {
                Text = "上次出气温度: 暂无",
                TextStyle = PUITuning.Fonts.TextDarkStyle,
                TextAlignment = TextAnchor.MiddleLeft,
                DynamicSize = true,
                FlexSize = new Vector2(1f, 0f)
            };
            outputLabel.AddOnRealize(go => outputTempText = FindLocText(go, outputTempText));
            panel.AddChild(outputLabel);

            PLabel statusLabel = new PLabel("GHRStatusLabel")
            {
                Text = "状态: 待机",
                TextStyle = PUITuning.Fonts.TextDarkStyle,
                TextAlignment = TextAnchor.MiddleLeft,
                DynamicSize = true,
                FlexSize = new Vector2(1f, 0f)
            };
            statusLabel.AddOnRealize(go => statusText = FindLocText(go, statusText));
            panel.AddChild(statusLabel);

            // 把 PLib 面板挂到侧屏根节点上（DetailsScreen 会把该 GameObject 当作侧屏内容）
            ContentContainer = panel.AddTo(gameObject, 0);
            built = true;
        }

        /// <summary>
        /// 在 PLib 构建出来的标签节点下找到真正负责渲染文字的 LocText（TMPro.TextMeshProUGUI）。
        /// </summary>
        private static LocText FindLocText(GameObject root, LocText fallback)
        {
            if (root == null)
                return fallback;
            LocText found = root.GetComponentInChildren<LocText>(true);
            return found != null ? found : fallback;
        }

        /// <summary>
        /// 修改一行标签显示的文字（必须改 LocText.text，而不是 PLabel.Text）。
        /// </summary>
        private static void SetLabelText(LocText textControl, string value)
        {
            if (textControl != null && textControl.text != value)
                textControl.text = value;
        }

        /// <summary>
        /// PLib 真正把滑条构建出来后会回调这里，此时才能对滑条调用 SetCurrentValue。
        /// </summary>
        private void OnSliderRealized(GameObject realized)
        {
            sliderObject = realized;
            RefreshAll(true);
        }

        /// <summary>
        /// PLib 把输入框构建出来后回调这里，保存根节点和 TMP_InputField 组件引用。
        /// </summary>
        private void OnInputFieldRealized(GameObject realized)
        {
            inputFieldObject = realized;
            inputFieldComponent = (realized != null) ? realized.GetComponent<TMP_InputField>() : null;
        }

        /// <summary>
        /// 输入框按回车或失去焦点时触发（PLib 将其绑定在 TMP_InputField.onEndEdit 上）。
        /// </summary>
        private void OnInputFieldChanged(GameObject source, string text)
        {
            ApplyTypedTemperature(text);
        }

        /// <summary>
        /// 点击“设定”按钮时触发：读取输入框当前文本并应用。
        /// </summary>
        private void OnApplyButtonPressed(GameObject source)
        {
            if (inputFieldObject == null)
                return;
            ApplyTypedTemperature(PTextField.GetText(inputFieldObject));
        }

        /// <summary>
        /// 解析玩家输入的整数温度（摄氏度）并写入组件；
        /// 非法输入则把输入框恢复为当前目标温度。
        /// </summary>
        private void ApplyTypedTemperature(string raw)
        {
            if (target == null)
                return;

            int typed = 0;
            bool ok = !string.IsNullOrEmpty(raw) &&
                      int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out typed);
            if (!ok)
            {
                RefreshInputFieldText();
                return;
            }

            float clamped = Mathf.Clamp(typed, MIN_TEMP_C, MAX_TEMP_C);
            target.SetTargetTemperatureCelsius(clamped);

            RefreshTargetLabel();
            RefreshSliderPosition();
            RefreshInputFieldText();
            RefreshReadouts();
        }

        /// <summary>
        /// 把输入框里显示的文字同步成当前目标温度（整数）。
        /// </summary>
        private void RefreshInputFieldText()
        {
            if (inputFieldObject == null || target == null)
                return;

            string value = Mathf.RoundToInt(target.GetTargetTemperatureCelsius()).ToString();
            if (inputFieldComponent != null)
            {
                if (inputFieldComponent.text != value)
                    inputFieldComponent.text = value;
            }
        }

        /// <summary>
        /// 玩家拖动滑条（或键盘微调）时触发。
        /// </summary>
        private void OnSliderValueChanged(GameObject source, float newValue)
        {
            if (suppressSliderCallback)
                return;

            if (target == null)
                return;

            target.SetTargetTemperatureCelsius(newValue);
            RefreshTargetLabel();
            RefreshInputFieldText();
            RefreshReadouts();
        }

        public override bool IsValidForTarget(GameObject newTarget)
        {
            return newTarget != null && newTarget.GetComponent<GasHeatRegulatorComponent>() != null;
        }

        public override void SetTarget(GameObject newTarget)
        {
            target = (newTarget != null) ? newTarget.GetComponent<GasHeatRegulatorComponent>() : null;
            RefreshAll(true);
        }

        public override void ClearTarget()
        {
            target = null;
            base.ClearTarget();
        }

        /// <summary>
        /// Unity 每帧回调：节流刷新面板上的读数（进气/出气温度、状态）。
        /// </summary>
        private void Update()
        {
            if (!built || target == null)
                return;

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer < 0.2f)
                return;
            refreshTimer = 0f;

            RefreshReadouts();
        }

        private void RefreshAll(bool resetSliderPosition)
        {
            if (!built)
                return;

            RefreshTargetLabel();
            RefreshReadouts();

            if (resetSliderPosition)
                RefreshSliderPosition();

            if (resetSliderPosition)
                RefreshInputFieldText();
        }

        private void RefreshTargetLabel()
        {
            if (target == null)
                return;
            SetLabelText(targetTempText, "目标温度: " + target.GetTargetTemperatureCelsius().ToString("0.0") + " °C");
        }

        /// <summary>
        /// 让滑条显示当前组件里的目标温度（程序设置，不触发 OnValueChanged）。
        /// </summary>
        private void RefreshSliderPosition()
        {
            if (sliderObject == null || target == null)
                return;

            suppressSliderCallback = true;
            try
            {
                PSliderSingle.SetCurrentValue(sliderObject, target.GetTargetTemperatureCelsius());
            }
            finally
            {
                suppressSliderCallback = false;
            }
        }

        private void RefreshReadouts()
        {
            if (target == null)
                return;

            float inC = target.GetCurrentInputTemperatureCelsius();
            float outC = target.GetCurrentOutputTemperatureCelsius();

            SetLabelText(inputTempText, float.IsNaN(inC)
                ? "上次进气温度: 暂无"
                : "上次进气温度: " + inC.ToString("0.0") + " °C");

            SetLabelText(outputTempText, float.IsNaN(outC)
                ? "上次出气温度: 暂无"
                : "上次出气温度: " + outC.ToString("0.0") + " °C");

            SetLabelText(statusText, target.IsRegulating() ? "状态: 正在调节" : "状态: 待机");
        }
    }
}
```

### A.7 Source/GasHeatRegulator.csproj

文件路径：`Source/GasHeatRegulator.csproj`

```xml
<?xml version="1.0" encoding="utf-8"?>
<Project ToolsVersion="15.0" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <Import Project="$(MSBuildExtensionsPath)\$(MSBuildToolsVersion)\Microsoft.Common.props" Condition="Exists('$(MSBuildExtensionsPath)\$(MSBuildToolsVersion)\Microsoft.Common.props')" />
  <PropertyGroup>
    <Configuration Condition=" '$(Configuration)' == '' ">Debug</Configuration>
    <Platform Condition=" '$(Platform)' == '' ">AnyCPU</Platform>
    <ProjectGuid>{A1B2C3D4-E5F6-7890-ABCD-EF1234567890}</ProjectGuid>
    <OutputType>Library</OutputType>
    <RootNamespace>GasHeatRegulator</RootNamespace>
    <AssemblyName>GasHeatRegulator</AssemblyName>
    <TargetFrameworkVersion>v4.8</TargetFrameworkVersion>
    <FileAlignment>512</FileAlignment>
    <DebugSymbols>true</DebugSymbols>
    <DebugType>full</DebugType>
    <Optimize>false</Optimize>
    <OutputPath>..\</OutputPath>
    <BaseIntermediateOutputPath>obj\</BaseIntermediateOutputPath>
  </PropertyGroup>
  <PropertyGroup Condition=" '$(Configuration)' == 'Debug' ">
    <DebugSymbols>true</DebugSymbols>
    <DebugType>full</DebugType>
    <Optimize>false</Optimize>
    <OutputPath>..\</OutputPath>
    <DefineConstants>DEBUG;TRACE</DefineConstants>
    <ErrorReport>prompt</ErrorReport>
    <WarningLevel>4</WarningLevel>
  </PropertyGroup>
  <PropertyGroup Condition=" '$(Configuration)' == 'Release' ">
    <DebugType>pdbonly</DebugType>
    <Optimize>true</Optimize>
    <OutputPath>..\</OutputPath>
    <DefineConstants>TRACE</DefineConstants>
    <ErrorReport>prompt</ErrorReport>
    <WarningLevel>4</WarningLevel>
  </PropertyGroup>
  <ItemGroup>
    <!-- Reference game DLLs - update paths to your game installation -->
    <Reference Include="Assembly-CSharp">
      <HintPath>D:\SteamLibrary\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed\Assembly-CSharp.dll</HintPath>
      <Private>false</Private>
    </Reference>
    <Reference Include="Assembly-CSharp-firstpass">
      <HintPath>D:\SteamLibrary\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed\Assembly-CSharp-firstpass.dll</HintPath>
      <Private>false</Private>
    </Reference>
    <Reference Include="UnityEngine">
      <HintPath>D:\SteamLibrary\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed\UnityEngine.dll</HintPath>
      <Private>false</Private>
    </Reference>
    <Reference Include="UnityEngine.CoreModule">
      <HintPath>D:\SteamLibrary\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed\UnityEngine.CoreModule.dll</HintPath>
      <Private>false</Private>
    </Reference>
    <Reference Include="UnityEngine.TextRenderingModule">
      <HintPath>D:\SteamLibrary\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed\UnityEngine.TextRenderingModule.dll</HintPath>
      <Private>false</Private>
    </Reference>
        <Reference Include="Unity.TextMeshPro">
      <HintPath>D:\SteamLibrary\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed\Unity.TextMeshPro.dll</HintPath>
      <Private>false</Private>
    </Reference>    <Reference Include="UnityEngine.UI">
      <HintPath>D:\SteamLibrary\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed\UnityEngine.UI.dll</HintPath>
      <Private>false</Private>
    </Reference><Reference Include="0Harmony">
      <HintPath>D:\SteamLibrary\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed\0Harmony.dll</HintPath>
      <Private>false</Private>
    </Reference>
    <!-- FIX #6: PLib dependency - download from https://github.com/pardeike/ONI-Plugins -->
    <!-- Place PLib.dll in a libs/ folder next to the project -->
    <Reference Include="PLib">
      <HintPath>..\libs\PLib.dll</HintPath>
      <Private>false</Private>
    </Reference>
  </ItemGroup>
  <ItemGroup>
    <Compile Include="GasHeatRegulatorMod.cs" />
    <Compile Include="GasHeatRegulatorConfig.cs" />
    <!-- Phase B: runtime component restored -->
    <Compile Include="GasHeatRegulatorComponent.cs" />
    <Compile Include="Patches\RegisterBuildingPatch.cs" />
    <!-- Phase C: PLib control-panel side screen -->
    <Compile Include="UI\GasHeatRegulatorSideScreen.cs" />
  </ItemGroup>
  <Import Project="$(MSBuildToolsPath)\Microsoft.CSharp.targets" />
</Project>
```

### A.8 strings/zh-CN.po

文件路径：`strings/zh-CN.po`

```po
msgid ""
msgstr ""
"Content-Type: text/plain; charset=UTF-8\n"

msgid "STRINGS.BUILDINGS.PREFABS.GASHEATREGULATOR.NAME"
msgstr "气体恒温调节器"

msgid "STRINGS.BUILDINGS.PREFABS.GASHEATREGULATOR.DESC"
msgstr "一台可以直接改写管道气体温度的热交换装置。把气体管道接入左下角进气口和右下角出气口并通电，选中建筑后在右侧面板拖动滑条设定目标温度，气体经过一次就会被调整为设定值。"

msgid "STRINGS.BUILDINGS.PREFABS.GASHEATREGULATOR.EFFECT"
msgstr "出气温度精确等于面板设定值（一次经过直接到位，不限速）。气体从左下口进、右下口出，耗电 1W，可接自动化信号控制启停。调温所需热量由建筑自身承担：加热气体时建筑降温，冷却气体时建筑升温，超过 1000°C 会过热损坏。可设定范围：-272°C ~ 1726°C。"
```

### A.9 二进制依赖与成品说明

以下二进制文件无法用 Markdown 文本内嵌，需要从 GitHub 仓库获取或使用本机原文件：

| 文件 | 用途 | 本机来源 / 获取方式 | 大小 | SHA256 |
| --- | --- | --- | --- | --- |
| `libs/PLib.dll` | 编译引用（PLib 4.26.0） | GitHub 仓库 `N0-1-C/oni-mods` 的 `GasHeatRegulator/libs/PLib.dll`；或从 PLib 4.26.0 发布包获取 | 342528 字节 | `7C7AEE8529BA3AFAF71304A958B88EE57180F7867D8C896187383C41ED1A0790` |
| `PLib.dll`（部署目录/项目根） | 运行依赖，需与 `GasHeatRegulator.dll` 放在同一 Mod 目录 | 复制 `libs/PLib.dll` 即可（两者完全相同） | 342528 字节 | `7C7AEE8529BA3AFAF71304A958B88EE57180F7867D8C896187383C41ED1A0790` |
| `GasHeatRegulator.dll` | 编译成品，可直接安装；也可由下方源码重新编译得到 | 由 `Source/GasHeatRegulator.csproj` 编译生成；GitHub 仓库亦附带成品 | 18432 字节 | `0A6758B56F20F68E6D980A34F9DC7F179F00A6EEE1BB14D1192C2F4BE74FB1FA` |

### A.10 按本附录从零复现的完整步骤

1. 按 2.1 安装 Visual Studio 18 Community（.NET 桌面开发 + .NET Framework 4.7.2/4.8 开发工具）与 PowerShell 7，确认游戏已安装。
2. 新建工程目录 `GasHeatRegulator\`，按 A.1 ~ A.8 创建下列文件：`mod_info.yaml`、`Source\GasHeatRegulatorMod.cs`、`Source\GasHeatRegulatorConfig.cs`、`Source\GasHeatRegulatorComponent.cs`、`Source\Patches\RegisterBuildingPatch.cs`、`Source\UI\GasHeatRegulatorSideScreen.cs`、`Source\GasHeatRegulator.csproj`、`strings\zh-CN.po`。
3. 从 `https://github.com/N0-1-C/oni-mods` 下载 `GasHeatRegulator/libs/PLib.dll` 放到工程目录的 `libs\PLib.dll`（或使用本机原文件，校验 SHA256 与 A.9 一致）。
4. 如果游戏不在 `D:\SteamLibrary\steamapps\common\OxygenNotIncluded`，修改 `Source\GasHeatRegulator.csproj` 中所有 `HintPath` 的游戏路径。
5. 用 2.2 的 MSBuild 命令编译，应输出 `GasHeatRegulator.dll` 到工程根目录（0 错误，4 个 CS0649 警告属正常）。
6. 完全退出游戏，把 `GasHeatRegulator.dll`、`PLib.dll`、`mod_info.yaml` 复制到 `文档\Klei\OxygenNotIncluded\mods\local\GasHeatRegulator\`；若 `mods\mods.json` 中该项为 `enabled: false`，改为 `true` 或在游戏 Mods 菜单勾选。
7. 启动游戏验证：建造菜单 HVAC 下出现「气体恒温调节器」，科技树「温度调节」可解锁；放置并接通气体管道与电后，选中建筑右侧出现控制面板；拖动滑块或输入整数点击「设定」，通入气体，出气温度应等于设定值；Player.log 中可见 `[GasHeatRegulator] Mod loaded successfully.`、`Added to tech tree: TemperatureModulation`、`Registered strings + plan screen entry (once).`、`Side screen registered.` 且无异常。

> 参考成品（可选）：也可以直接使用 GitHub 仓库中已编译好的 `GasHeatRegulator/GasHeatRegulator.dll`（SHA256 `0A6758B56F20F68E6D980A34F9DC7F179F00A6EEE1BB14D1192C2F4BE74FB1FA`）跳过第 2~5 步。
