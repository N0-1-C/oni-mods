# GasHeatRegulator 缺氧 Mod 复现指导文档（无源码版）

> **文档定位**
>
> ：本文件面向需要从零复现「气体恒温调节器」Mod 的 Agent。全文只描述环境、规格、接口、行为、构建与验收标准，
>
> **不包含源码**
>
> ；Agent 需根据本规格自行编写实现。若允许参考成品实现，可在 
>
> `C:\Users\57764\Desktop\GasHeatRegulator_项目创建过程记录.md`
>
>  附录 A 或 GitHub 仓库 
>
> `https://github.com/N0-1-C/oni-mods`
>
> （
>
> `GasHeatRegulator/`
>
>  目录）查看完整源码与二进制文件。
> **目标成品**
>
> ：Mod 内部 ID 
>
> `GasHeatRegulator`
>
> ，中文名「气体恒温调节器」，版本 
>
> `1.0.3`
>
> ，适配《缺氧》Build 
>
> `766861`
>
> （U60 Corpus 构建），为游戏新增一台可建造、可接入气体管道与电网、带右侧控制面板的气体调温建筑，可把经过的气体
>
> **一次性精确调整到玩家设定温度**
>
> 。



***

## 一、最终交付物与验收目标

复现完成后应满足以下全部条件：



1. **可加载**：游戏启动加载 Mod 无异常，Player.log 出现加载成功与本 Mod 注册日志，且没有 `GasHeatRegulator` 相关的报错 / 异常堆栈。

2. **可建造**：建造菜单「HVAC（暖通空调）」子分类出现「气体恒温调节器」；科技树「温度调节」（内部 ID `TemperatureModulation`）可解锁该建筑；建筑占地 2×2，可放置在固体地面上，能正常选中与拆除。

3. **端口连接**：左下角为气体输入口、右下角为气体输出口；右上角为电力输入口；左上角为自动化信号输入口。

4. **名称与文案**：名称、描述（DESC）、效果说明（EFFECT）正确显示中文，绝不出现 `MISSING.STRINGS...`。

5. **调温精确**：通入气体后，出气温度**等于**面板设定的目标温度（理论上仅受 1 K \~ 2000 K 安全范围钳制，不做速率限制、不需要多次循环）。例如目标设 -25°C，出气即为 -25°C 附近（浮点误差范围内），而不是缓慢逼近。

6. **控制面板**：选中建筑后右侧出现控制侧屏，包含：

* 标题「气体恒温调节器」；

* 目标温度标签（1 位小数，如「目标温度: 20.0 °C」）；

* 整数滑条，范围 -272 \~ 1726°C，步长 1；

* 手动输入整数温度区域（含输入框与「设定」按钮），支持负数输入；

* 滑条、输入框、目标标签三者互相同步；

* 显示「上次进气温度」「上次出气温度」「状态（正在调节 / 待机）」并约每 0.2 秒刷新；

* 文字清晰可见（深色字，适配游戏浅色侧屏面板），拖动滑条时文字实时刷新。

1. **热量守恒**：加热气体时建筑自身降温，冷却气体时建筑自身升温；建筑不向外排放 / 凭空产生热量（自身发热与排热均为 0），通过结构温度系统记账；超过 1000°C 会过热损坏。

2. **存档兼容**：目标温度字段参与序列化，读档后保留设定值。



***

## 二、开发环境与必需文件

### 2.1 必需软件与环境



| 项目     | 要求                                                                         | 本机参考路径 / 版本                                                                                                               |
| ------ | -------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------- |
| 操作系统   | Windows，PowerShell 7（pwsh）                                                 | PowerShell 7.6.4                                                                                                          |
| 游戏本体   | 《缺氧》Steam 版，带 DLC 兼容（本 Mod 不依赖也不禁止 DLC）                                    | `D:\SteamLibrary\steamapps\common\OxygenNotIncluded`                                                                      |
| 游戏构建   | Build 766861                                                               | `mod_info.yaml` 的 `minimumSupportedBuild: 766861`                                                                         |
| 游戏程序集  | 直接引用游戏安装目录下的托管 DLL，无需下载                                                    | `...\OxygenNotIncluded_Data\Managed\`                                                                                     |
| C# 工具链 | Visual Studio 18 Community，工作负载「.NET 桌面开发」+「.NET Framework 4.7.2/4.8 开发工具」 | `C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe`                                   |
| 目标框架   | **.NET Framework 4.8**（必须；游戏内置 Harmony 2.4.2 为 net48 编译，4.7.1 无法加载）        | `TargetFrameworkVersion v4.8`                                                                                             |
| UI 依赖  | PLib **4.26.0** 的 `PLib.dll`（必需）                                           | 工程 `libs\PLib.dll`、部署目录 `PLib.dll`，均为 342528 字节，SHA256 `7C7AEE8529BA3AFAF71304A958B88EE57180F7867D8C896187383C41ED1A0790` |
| 游戏加载器  | 标准 ONI Mod 容器即可（本机实际用 OniMoono 加载，但 Mod 本身为 `mod_info.yaml` + DLL 标准结构）    | 进程名 `OniMoono`                                                                                                            |

**不需要安装**：Unity 编辑器、单独下载 Harmony（游戏自带 `0Harmony.dll`）、dnSpy/dotnet SDK、Git（上传仓库时可用 REST API）。**可选**：`ICSharpCode.Decompiler 9.1.0.7988`（仅用于反编译核对游戏 / PLib API，编译运行均不需要）。

### 2.2 需要引用的游戏程序集

以下 8 个 DLL 位于游戏 `OxygenNotIncluded_Data\Managed\`，工程中以 `Private=false`（不复制到输出目录）引用：



1. `Assembly-CSharp.dll`

2. `Assembly-CSharp-firstpass.dll`

3. `UnityEngine.dll`

4. `UnityEngine.CoreModule.dll`

5. `UnityEngine.TextRenderingModule.dll`

6. `Unity.TextMeshPro.dll`（侧屏使用 `LocText`、`TMP_InputField` 必需）

7. `UnityEngine.UI.dll`（`LocText` 继承链涉及 `MaskableGraphic`，必需）

8. `0Harmony.dll`

另引用 PLib：`libs\PLib.dll`（相对工程 `Source` 目录的 `..\libs\PLib.dll`）。

### 2.3 关键路径



| 用途              | 路径                                                                             |
| --------------- | ------------------------------------------------------------------------------ |
| 工程根目录（参考）       | `C:\Users\57764\WorkBuddy\spaces\2026_12_18_19-47-27\GasHeatRegulator\`        |
| 编译输出            | 工程根目录 `GasHeatRegulator.dll`                                                   |
| Mod 部署目录        | `C:\Users\57764\Documents\Klei\OxygenNotIncluded\mods\local\GasHeatRegulator\` |
| Mod 启用配置文件      | `C:\Users\57764\Documents\Klei\OxygenNotIncluded\mods\mods.json`               |
| 游戏日志 Player.log | `C:\Users\57764\AppData\LocalLow\Klei\Oxygen Not Included\Player.log`          |



***

## 三、工程文件结构（需自行创建的文件）



```
GasHeatRegulator/
├── mod_info.yaml                       # Mod 元信息（版本 1.0.3）
├── libs/
│   └── PLib.dll                        # 从仓库/发布包获取的编译引用（二进制）
├── Source/
│   ├── GasHeatRegulator.csproj         # .NET Framework 4.8 类库工程
│   ├── GasHeatRegulatorMod.cs          # Mod 入口
│   ├── GasHeatRegulatorConfig.cs       # 建筑定义与组件组装
│   ├── GasHeatRegulatorComponent.cs    # 调温逻辑、热量记账、面板数据接口
│   ├── Patches/
│   │   └── RegisterBuildingPatch.cs    # 建筑/文案/科技/侧屏的 Harmony 注册补丁
│   └── UI/
│       └── GasHeatRegulatorSideScreen.cs  # PLib 控制面板侧屏
└── strings/
    └── zh-CN.po                        # 中文本地化文本
```

部署目录最终只需 3 个文件：`GasHeatRegulator.dll`、`PLib.dll`、`mod_info.yaml`。`strings\zh-CN.po` 保留在工程源码目录中（游戏实际通过代码内 `Strings.Add` 注册文案；PO 文件用于本地化同步与仓库完整性）。



***

## 四、逐模块实现规格

### 4.1 `mod_info.yaml`

必须包含以下字段（YAML 键名与值固定）：



| 字段                      | 值         | 说明                   |
| ----------------------- | --------- | -------------------- |
| `minimumSupportedBuild` | `766861`  | 游戏构建号                |
| `APIVersion`            | `2`       | 缺少它会被游戏判定为「模组过期」无法勾选 |
| `requiredDlcIds`        | `[]`      | 不强制需要 DLC            |
| `forbiddenDlcIds`       | `[]`      | 不禁止任何 DLC            |
| `version`               | `"1.0.3"` | 与功能版本对应              |

不要创建 `mod.yaml`（旧格式 / 多余文件），只使用 `mod_info.yaml`。

### 4.2 Mod 入口 `GasHeatRegulatorMod.cs`



* 命名空间：`GasHeatRegulator`。

* 类 `GasHeatRegulatorMod` 继承 `KMod.UserMod2`。

* 重写 `OnLoad(Harmony harmony)`：

1. 先调用基类 `base.OnLoad(harmony)`；

2. 调用 `PeterHan.PLib.Core.PUtil.InitLibrary(false)` 初始化 PLib（必须在任何 PLib UI 组件创建之前执行；参数表示不启用自动更新检查等默认行为，传 `false` 与现成品一致）；

3. 调用 `harmony.PatchAll(GetType().Assembly)` 应用本程序集全部 Harmony 补丁；

4. 用 `UnityEngine.Debug.Log` 输出：`[GasHeatRegulator] Mod loaded successfully.`。

* 重写 `OnAllModsLoaded(Harmony harmony, IReadOnlyList<Mod> mods)`：调用基类并输出 `[GasHeatRegulator] All mods loaded. {mods.Count} mods active.`。

* 必须使用 `HarmonyLib` 命名空间（Harmony 2.x API），不能使用旧版 Harmony 1.x 写法。

### 4.3 建筑定义 `GasHeatRegulatorConfig.cs`

命名空间 `GasHeatRegulator`；类 `GasHeatRegulatorConfig` 实现 `TUNING.IBuildingConfig`；公开常量 `ID = "GasHeatRegulator"`。

#### (1) `CreateBuildingDef()`

调用 `BuildingTemplates.CreateBuildingDef(...)`，参数如下：



| 参数                       | 值                                                                         |
| ------------------------ | ------------------------------------------------------------------------- |
| `id`                     | `"GasHeatRegulator"`                                                      |
| `width`                  | `2`                                                                       |
| `height`                 | `2`                                                                       |
| `anim`                   | `"liquidconditioner_kanim"`（须完全一致，不要写成 `liquid_conditioner_kanim`，否则启动崩溃） |
| `hitpoints`              | `BUILDINGS.HITPOINTS.TIER2`                                               |
| `construction_time`      | `BUILDINGS.CONSTRUCTION_TIME_SECONDS.TIER2`                               |
| `construction_mass`      | `BUILDINGS.CONSTRUCTION_MASS_KG.TIER2`                                    |
| `construction_materials` | `MATERIALS.RAW_MINERALS`                                                  |
| `melting_point`          | `BUILDINGS.MELTING_POINT_KELVIN.TIER3`                                    |
| `build_location_rule`    | `BuildLocationRule.OnFloor`                                               |
| `decor`                  | `BUILDINGS.DECOR.PENALTY.TIER1`                                           |
| `noise`                  | `NOISE_POLLUTION.NOISY.TIER1`                                             |

随后设置 `BuildingDef` 属性：



* 电力：`RequiresPowerInput = true`；`EnergyConsumptionWhenActive = 1f`；`PowerInputOffset = new CellOffset(1, 1)`（右上，不得与进气口重叠）。

* 气体输入：`InputConduitType = ConduitType.Gas`；`UtilityInputOffset = new CellOffset(0, 0)`（左下）。

* 气体输出：`OutputConduitType = ConduitType.Gas`；`UtilityOutputOffset = new CellOffset(1, 0)`（右下）。

* 自动化：`LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(new CellOffset(0, 1))`（左上）。

* 热属性：`ExhaustKilowattsWhenActive = 0f`；`SelfHeatKilowattsWhenActive = 0f`；`Overheatable = true`；`OverheatTemperature = 1273.15f`（即 1000°C）。

* 其他：`Floodable = false`；`Entombable = true`；`ViewMode = OverlayModes.GasConduits.ID`；`AudioCategory = "HollowMetal"`；`PermittedRotations = PermittedRotations.Unrotatable`。

#### (2) `ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)`

按顺序完成：



1. 给 `KPrefabID` 添加房间约束标签 `RoomConstraints.ConstraintTags.IndustrialMachinery`。

2. 添加自定义行为组件 `GasHeatRegulatorComponent`（`go.AddOrGet<GasHeatRegulatorComponent>()`）。

3. 创建 Storage：使用 `BuildingTemplates.CreateDefaultStorage(go)`；设置 `showInUI = true`；`capacityKg = 2f`；默认存储修饰符列表为 `Hide`、`Seal`、`Insulate`（调用 `SetDefaultStoredItemModifiers`）。

4. 添加气体输入消费者 `ConduitConsumer`：

* `conduitType = ConduitType.Gas`

* `consumptionRate = 1f`（1 kg/s）

* `capacityKG = 2f * consumptionRate`（即 2 kg）

* `wrongElementResult = ConduitConsumer.WrongElementResult.Dump`

* `forceAlwaysSatisfied = true`（允许任意气体）

1. **禁止**添加 `ConduitDispenser`。官方调温建筑（液温调节器 / 气体调节器）不使用它；错误地加上会因寻找输出组件依赖而报错。出气由 `GasHeatRegulatorComponent` 直接通过气体管道流向接口推回管道。

#### (3) `DoPostConfigureComplete(GameObject go)`

依次添加：`LogicOperationalController`、`PoweredActiveController.Def`（通过 `AddOrGetDef`），并给 `KPrefabID` 添加标签 `GameTags.OverlayBehindConduits`。

### 4.4 调温组件 `GasHeatRegulatorComponent.cs`

命名空间 `GasHeatRegulator`；类声明带 `[SerializationConfig(MemberSerialization.OptIn)]`，继承 `KMonoBehaviour`，实现 `ISaveLoadable` 与 `ISim200ms`。

#### (1) 序列化字段与常量



* `[Serialize] public float TargetTemperatureK = 293.15f;`（默认 20°C）。

* 公开常量：`MIN_TEMPERATURE_K = 1.0f`（-272.15°C 附近）、`MAX_TEMPERATURE_K = 2000.0f`（1726.85°C 附近）。

* 私有常量：`TEMPERATURE_EPSILON = 0.01f`（判定「是否正在调节」的温度差阈值）。

#### (2) 必需组件（`[MyCmpReq]` 私有字段，由游戏自动解析）

`Storage storage`、`Operational operational`、`ConduitConsumer consumer`、`BuildingComplete building`。

> 注意：建筑配置里必须已创建 
>
> `Storage`
>
> ，否则 
>
> `ConduitConsumer`
>
> /
>
> `Storage`
>
>  的 
>
> `[MyCmpReq]`
>
>  会报 
>
> `requires a component of type Storage`
>
> 。

#### (3) 运行时状态与初始化



* 字段：`HandleVector<int>.Handle structureTemperature`、`int outputCell = -1`、`float lastInputTempK = float.NaN`、`float lastOutputTempK = float.NaN`。

* 重写 `OnSpawn()`：调用基类；通过 `GameComps.StructureTemperatures.GetHandle(base.gameObject)` 取结构温度句柄；通过 `building.GetUtilityOutputCell()` 取输出格。

#### (4) `Sim200ms(float dt)` 与 `UpdateState(float dt)`



* `Sim200ms`：若 `operational != null && !operational.IsOperational`，调用 `operational.SetActive(false)` 并直接返回；否则调用 `UpdateState(dt)`。

* `UpdateState`：

1. 初始 `active = consumer.IsSatisfied`（消费者是否有进气需求）。

2. 遍历 `storage.items`（`List<GameObject>`），用 `GetComponent<PrimaryElement>()` 取元素；跳过 `pe == null`、`pe.Mass <= 0f`、`!pe.Element.IsGas` 的对象。

3. 找到气体后：`active = true`；记录 `lastInputTempK = pe.Temperature`。

4. 计算新温度：`newTemp = Mathf.Clamp(TargetTemperatureK, MIN_TEMPERATURE_K, MAX_TEMPERATURE_K)`。**不要加任何按秒限速 / 插值**；一次经过直接设为该值。

5. 通过 `Game.Instance.gasConduitFlow.AddElement(outputCell, pe.ElementID, pe.Mass, newTemp, pe.DiseaseIdx, pe.DiseaseCount)` 把气体推回输出口管道，返回值为实际转移的质量 `moved`。输出口必须由 `building.GetUtilityOutputCell()` 得到，或与配置一致。

6. 设 `pe.KeepZeroMassObject = true`；按 `ratio = moved / pe.Mass`（质量大于 0 时）计算疾病数减少量并 `pe.Mass -= moved`、`pe.ModifyDiseaseCount(-diseaseDelta, "GasHeatRegulator.UpdateState")`。

7. 热量记账：`heatKj = (newTemp - pe.Temperature) * pe.Element.specificHeatCapacity * moved`（单位 kJ；冷却时 `newTemp < 旧温度` 为负，加热时为正）。调用 `GameComps.StructureTemperatures.ProduceEnergy(structureTemperature, 0f - heatKj, "GasHeatRegulator", dt)`，把与气体交换的热量记到建筑结构温度上：冷却气体时建筑吸热升温，加热气体时建筑放热降温。

8. 记录 `lastOutputTempK = newTemp`；处理一个气体对象后 `break`（每 200ms 最多处理一个条目即可，与官方 `AirConditioner` 模式一致）。

9. 遍历结束后调用 `operational.SetActive(active)`。

#### (5) 供控制面板调用的公共方法（摄氏度）



* `GetTargetTemperatureCelsius()`：返回 `TargetTemperatureK - 273.15f`。

* `SetTargetTemperatureCelsius(float celsius)`：将 `celsius + 273.15f` 钳制在 `[MIN_TEMPERATURE_K, MAX_TEMPERATURE_K]` 后写入 `TargetTemperatureK`。

* `GetCurrentInputTemperatureCelsius()`：`lastInputTempK` 为 NaN 时返回 NaN，否则减 273.15。

* `GetCurrentOutputTemperatureCelsius()`：同上，针对 `lastOutputTempK`。

* `IsRegulating()`：若 `!operational.IsOperational` 或 `lastInputTempK` 为 NaN 返回 `false`；否则返回 `Math.Abs(TargetTemperatureK - lastInputTempK) >= TEMPERATURE_EPSILON`。

### 4.5 Harmony 注册补丁 `Patches/RegisterBuildingPatch.cs`

命名空间 `GasHeatRegulator`，`using HarmonyLib; using KMod; using PeterHan.PLib.UI; using STRINGS;` 等。包含三个独立补丁类：

#### (1) 建筑注册、文案与建造菜单补丁



* 目标方法：`GeneratedBuildings.LoadGeneratedBuildings`，Harmony **Prefix**。

* 使用静态布尔守卫 `registered`（进入即置 true），保证整个生命周期只执行一次（实测该方法启动期间会被调用两次，不加守卫会重复注册 / 崩溃）。

* 使用 `GasHeatRegulatorConfig.ID` 及 `id.ToUpperInvariant()`。

* 调用 `Strings.Add` 注册三条文案，**每次调用只能传一对（key, value）**（`Strings.Add(params string[])` 内部会把数组当嵌套路径解析，一次传多对会导致全部键失效并显示 `MISSING.STRINGS...`）：


  * `STRINGS.BUILDINGS.PREFABS.GASHEATREGULATOR.NAME` → `UI.FormatAsLink("气体恒温调节器", id)`

  * `STRINGS.BUILDINGS.PREFABS.GASHEATREGULATOR.DESC` → `一台可以直接改写管道气体温度的热交换装置。把气体管道接入左下角进气口和右下角出气口并通电，选中建筑后在右侧面板拖动滑条设定目标温度，气体经过一次就会被调整为设定值。`

  * `STRINGS.BUILDINGS.PREFABS.GASHEATREGULATOR.EFFECT` → `• 出气温度精确等于面板设定值（一次经过直接到位，不限速）。\n• 气体从左下口进、右下口出；耗电 1W，可接自动化信号控制启停。\n• 调温所需热量由建筑自身承担：加热气体时建筑降温，冷却气体时建筑升温，建筑温度会随之变化，超过 1000°C 会过热损坏。\n• 可设定范围：-272°C ~ 1726°C。`

* 调用 `ModUtil.AddBuildingToPlanScreen("HVAC", id)` 加入暖通空调建造分类。

* 输出日志：`[GasHeatRegulator] Registered strings + plan screen entry (once).`。

#### (2) 科技树补丁



* 目标方法：`Db.Initialize`，Harmony **Postfix**。

* 通过 `Db.Get().Techs.Get("TemperatureModulation")` 取「温度调节」科技节点；为 null 时输出警告并返回。

* 若 `targetTech.unlockedItemIDs` 不包含 `GasHeatRegulatorConfig.ID`，则加入并输出日志 `[GasHeatRegulator] Added to tech tree: TemperatureModulation`（用 `Contains` 判重，防重复执行）。

#### (3) 控制面板侧屏注册补丁



* 目标方法：`DetailsScreen.OnPrefabInit`，Harmony **Postfix**。

* 静态布尔守卫 `added`；若 `DetailsScreen.Instance == null` 直接返回（不置守卫，等下次）；否则置 `added = true`。

* 调用 `PUIUtils.AddSideScreenContent<GasHeatRegulatorSideScreen>()` 注册侧屏。

* 输出日志：`[GasHeatRegulator] Side screen registered.`。

### 4.6 控制面板 `UI/GasHeatRegulatorSideScreen.cs`

命名空间 `GasHeatRegulator`；类 `GasHeatRegulatorSideScreen` 继承 `SideScreenContent`（游戏 UI 侧屏基类），使用 PLib 4.26 的 `PeterHan.PLib.UI` 构建界面，并使用 `TMPro` 操作输入框。

#### (1) 常量与字段



* 温度范围常量（摄氏度）：`MIN_TEMP_C = -272f`、`MAX_TEMP_C = 1726f`、`DEFAULT_TEMP_C = 20f`（与组件 1K\~2000K 对应）。

* 目标组件引用 `GasHeatRegulatorComponent target`。

* 保存以下实现后的控件引用：滑条根节点 `sliderObject`、四个 `LocText`（目标温度、进气、出气、状态）、输入框根节点 `inputFieldObject`、输入框 `TMP_InputField` 组件。

* 回调防递归标志 `suppressSliderCallback`；读数刷新计时器 `refreshTimer`（0.2 秒节流）；构建完成标志 `built`。

#### (2) 标题

重写 `GetTitle()` 返回 `"气体恒温调节器"`。

#### (3) `OnPrefabInit()` 构建 UI

调用基类后，用 `PPanel` 构建竖直排列的主面板（如名称 `GHRPanel`，`Direction = PanelDirection.Vertical`，`Alignment = TextAnchor.UpperLeft`，`Spacing = 6`，`Margin = RectOffset(6,6,6,6)`，`FlexSize = (0,1)`），依次加入：



1. **目标温度标签**：`PLabel("GHRTargetLabel")`，初始文本 `目标温度: 20.0 °C`，文字样式 `PUITuning.Fonts.UIDarkStyle`，左对齐、`DynamicSize = true`；通过 `AddOnRealize` 回调保存其内部 `LocText`。

2. **温度滑条**：`PSliderSingle("GHRTargetSlider")`，`IntegersOnly = true`，`MinValue = -272`，`MaxValue = 1726`，`InitialValue = 20`，`Increment = 1`，`PreferredLength = 160`，`FlexSize = (1,0)`，工具提示「拖动设置目标气体温度，单位为摄氏度（°C）」。

* `OnValueChanged` 赋值为接收 `(GameObject source, float newValue)` 的回调（不是 `Action<float>`）。

* `OnRealize` 事件中保存滑条根节点并触发刷新。

1. **手动输入行**：横向 `PPanel("GHRInputRow")`（`PanelDirection.Horizontal`，`Spacing = 6`，左对齐），包含：

* `PLabel("GHRInputTip")`：文本「手动输入 (°C):」，样式 `PUITuning.Fonts.TextDarkStyle`。

* `PTextField("GHRTempInput")`：`Text = "20"`，`PlaceholderText = "温度"`，`Type = PTextField.FieldType.Text`（**不要用&#x20;**`FieldType.Integer`，其底层校验不允许输入负号），`MaxLength = 6`，`MinWidth = 56`，`FlexSize = (1,0)`，样式 `TextDarkStyle`，工具提示「输入整数摄氏度（例如 20 或 -25），按回车或点击 “设定” 生效」。


  * `OnTextChanged = 接收 (GameObject source, string text) 的回调`（PLib 挂在 `TMP_InputField.onEndEdit`，回车 / 失焦触发）。

  * `AddOnRealize` 回调保存根节点与 `TMP_InputField` 组件。

* `PButton("GHRApplyButton")`：文本「设定」，工具提示「把输入框中的整数温度设为目标温度」，调用 `SetKleiBlueStyle()`，`OnClick` 绑定按钮回调。

1. **进气温度标签**：`PLabel("GHRInputLabel")`，初始「上次进气温度：暂无」，`TextDarkStyle`，保存 `LocText`。

2. **出气温度标签**：`PLabel("GHROutputLabel")`，初始「上次出气温度：暂无」，`TextDarkStyle`，保存 `LocText`。

3. **状态标签**：`PLabel("GHRStatusLabel")`，初始「状态：待机」，`TextDarkStyle`，保存 `LocText`。

最后调用 `ContentContainer = panel.AddTo(gameObject, 0)` 将面板挂到侧屏对象上，并置 `built = true`。

#### (4) 文字刷新与样式要点（关键坑）



* 必须使用深色文字样式：目标标签用 `UIDarkStyle`，其余用 `TextDarkStyle`。在浅色面板上使用 `UILightStyle` 会白底白字导致看不见。

* **构建完成后修改&#x20;**`PLabel.Text`**&#x20;不会刷新屏幕**。必须在 `AddOnRealize` 时用 `root.GetComponentInChildren<LocText>(true)` 找到真正渲染文字的 `LocText`（找不到保留原引用），之后通过修改该 `LocText.text` 刷新；赋值前比较避免重复设置。

* 保存 `LocText` 的变量初始为 null，回调只在控件构建时赋值一次。

#### (5) 交互逻辑



* `IsValidForTarget(GameObject newTarget)`：`newTarget != null` 且其上有 `GasHeatRegulatorComponent` 时返回 true。

* `SetTarget(GameObject newTarget)`：取目标组件引用（无则 null），调用 `RefreshAll(true)`（重置滑条位置与输入框显示）。

* `ClearTarget()`：置 target 为 null 并调用基类。

* **滑条拖动回调&#x20;**`(source, newValue)`：


  * 若 `suppressSliderCallback` 为 true 或 target 为 null，直接返回；

  * 调用 `target.SetTargetTemperatureCelsius(newValue)`；

  * 刷新目标温度标签、输入框文本、读数。

* **同步滑条位置**：调用 `PSliderSingle.SetCurrentValue(sliderObject, target.GetTargetTemperatureCelsius())`；调用前将 `suppressSliderCallback = true`，在 `finally` 中恢复 false，防止程序刷新触发滑条回调递归。

* **输入框回调（回车 / 失焦）**：把文本交给统一解析方法。

* **「设定」按钮回调**：用 `PTextField.GetText(inputFieldObject)` 读取当前文本后交给统一解析方法。

* **统一解析方法&#x20;**`ApplyTypedTemperature(string raw)`：


  * target 为 null 直接返回；

  * 用 `int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out typed)` 严格解析整数（`typed` 需初始化为 0，避免 `CS0165` 未赋值局部变量编译错误）；

  * 解析失败（空、含小数、含字母等）：调用刷新输入框方法，把显示恢复为当前目标温度（整数），不修改目标；

  * 解析成功：将整数温度钳制到 `[-272, 1726]`，调用 `target.SetTargetTemperatureCelsius(clamped)`，随后刷新目标标签、滑条位置、输入框文本、读数。

* **刷新输入框文本**：用 `Mathf.RoundToInt(target.GetTargetTemperatureCelsius()).ToString()` 生成整数字符串，若与 `TMP_InputField.text` 不同则写入。调用时机：输入应用后、滑条拖动后、`RefreshAll(true)`、非法输入恢复时。

* **读数刷新&#x20;**`RefreshReadouts()`：


  * 读取组件进 / 出气温度（摄氏度）；NaN 显示「上次进气温度：暂无」/「上次出气温度：暂无」，否则 `ToString("0.0")` 拼接 ` °C`；

  * 状态：`target.IsRegulating()` 为 true 显示「状态：正在调节」，否则「状态：待机」；

  * 目标温度标签显示「目标温度: {0.0} °C」。

* **每帧刷新&#x20;**`Update()`：若 `!built` 或 `target == null` 返回；累加 `Time.unscaledDeltaTime` 到 `refreshTimer`，达到或超过 0.2 秒时清零并调用 `RefreshReadouts()`；无需刷新滑条 / 输入框。

* `RefreshAll(bool resetSliderPosition)`：未 built 返回；刷新目标标签与读数；当参数为 true 时同时刷新滑条位置与输入框文本。

### 4.7 工程文件 `Source/GasHeatRegulator.csproj`



* 使用旧式（非 SDK 风格）MSBuild 类库工程，`ToolsVersion="15.0"`，`OutputType=Library`，`RootNamespace` 与 `AssemblyName` 均为 `GasHeatRegulator`。

* `TargetFrameworkVersion` 必须为 `v4.8`；Debug 与 Release 两个配置的 `OutputPath` 都设为 `..\`（即工程根目录）；`BaseIntermediateOutputPath` 为 `obj\`。

* 引用 2.2 列出的 8 个游戏 DLL（HintPath 指向本机游戏 `Managed` 目录，`Private=false`）以及 `PLib`（HintPath `..\libs\PLib.dll`，`Private=false`）。

* 通过 `Compile Include` 显式包含 5 个 C# 文件（Mod、Config、Component、Patches\RegisterBuildingPatch、UI\GasHeatRegulatorSideScreen）。若新增文件必须同步加入工程，否则不会被编译。

* Release/Debug 均定义 `TRACE`（Debug 额外 `DEBUG`），警告等级 4。

### 4.8 `strings/zh-CN.po`

UTF-8 文本文件，文件头声明 `Content-Type: text/plain; charset=UTF-8`，包含三条键值，键名与代码注册完全一致：



| msgid                                               | msgstr                                                                                                                                |
| --------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------- |
| `STRINGS.BUILDINGS.PREFABS.GASHEATREGULATOR.NAME`   | `气体恒温调节器`                                                                                                                             |
| `STRINGS.BUILDINGS.PREFABS.GASHEATREGULATOR.DESC`   | `一台可以直接改写管道气体温度的热交换装置。把气体管道接入左下角进气口和右下角出气口并通电，选中建筑后在右侧面板拖动滑条设定目标温度，气体经过一次就会被调整为设定值。`                                                  |
| `STRINGS.BUILDINGS.PREFABS.GASHEATREGULATOR.EFFECT` | `出气温度精确等于面板设定值（一次经过直接到位，不限速）。气体从左下口进、右下口出，耗电 1W，可接自动化信号控制启停。调温所需热量由建筑自身承担：加热气体时建筑降温，冷却气体时建筑升温，超过 1000°C 会过热损坏。可设定范围：-272°C ~ 1726°C。` |

（`strings\zh-CN.po` 的 EFFECT 为单行版本，代码内注册的 EFFECT 带项目符号与换行，两者语义一致。）



***

## 五、从零复现步骤（Agent 执行顺序）



1. **检查环境**：确认游戏目录与 `OxygenNotIncluded_Data\Managed` 存在；确认 MSBuild（VS 18 Community）存在；确认 PowerShell 7 可用；查看游戏进程是否在运行。

2. **准备 PLib.dll**：从 GitHub 仓库下载 `GasHeatRegulator/libs/PLib.dll`，放到工程 `libs\PLib.dll`；校验大小为 342528 字节、SHA256 以 `7C7AEE8529BA` 开头（完整值见 2.1）。若无法联网，直接从本机工程或部署目录复制已有 `PLib.dll`。

3. **创建工程目录与文件**：按第三节结构创建 8 个文本文件（`mod_info.yaml`、`.csproj`、5 个 `.cs`、`zh-CN.po`），按第四节规格编写实现；不要引入源码层面未列出的额外依赖。

4. **编译**：在 PowerShell 7 中调用 MSBuild 对 `Source\GasHeatRegulator.csproj` 执行 `/t:Rebuild /p:Configuration=Release /nologo /v:minimal`。预期结果：0 个编译错误；允许 4 个左右的 CS0649「字段从未被赋值」警告（`[MyCmpReq]` 字段由游戏运行时注入，属正常），并在工程根目录生成 `GasHeatRegulator.dll`。

5. **关闭游戏**：确认进程 `OniMoono`（或普通版 `OxygenNotIncluded`）已完全退出，否则 DLL 被占用无法覆盖。

6. **部署**：将新生成的 `GasHeatRegulator.dll`、`libs\PLib.dll`（复制并命名为同目录 `PLib.dll`）、`mod_info.yaml` 放入 `Documents\Klei\OxygenNotIncluded\mods\local\GasHeatRegulator\`。用 `Get-FileHash` 核对工程输出与部署目录 DLL 哈希一致。

7. **确认启用状态**：检查 `mods\mods.json` 中 `GasHeatRegulator` 对应项的 `enabled` 是否为 `true`；若为 `false`（崩溃退出后游戏会自动禁用）则改为 `true`，或启动游戏后在 Mods 菜单手动勾选。若出现「模组过期」无法勾选，检查 `mod_info.yaml` 是否缺少 `APIVersion: 2` 或版本 / 文件名是否错误。

8. **启动验证并查日志**：启动游戏，进入存档或新开沙盒，按第六节验收；退出后在 Player.log 搜索 `[GasHeatRegulator]` 确认四条日志均存在且无异常。



***

## 六、测试验收清单



| 编号  | 测试项         | 操作                                   | 预期结果                                                                                                                                                                                                                                        |
| --- | ----------- | ------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| T1  | Mod 加载      | 启动游戏，退出后查 Player.log                 | 出现 `Mod loaded successfully.`、`All mods loaded. ...`、`Added to tech tree: TemperatureModulation`、`Registered strings + plan screen entry (once).`、`Side screen registered.`；无 `Exception`、无 `requires a component of type`、无 `Missing Anim` |
| T2  | 建造与科技       | 打开 HVAC 建造分类；查看科技树「温度调节」             | 建筑条目存在，名称「气体恒温调节器」；科技节点可解锁；可放置在固体地面，占地 2×2                                                                                                                                                                                                  |
| T3  | 文案完整        | 选中建筑查看信息面板                           | 显示中文名称、DESC、EFFECT，没有 `MISSING.STRINGS`                                                                                                                                                                                                     |
| T4  | 端口与电力       | 检查建筑端口覆盖层                            | 左下气体入、右下气体出、右上电、左上自动化；耗电 1W                                                                                                                                                                                                                 |
| T5  | 精确调温（冷却）    | 通入高于目标温度的气体（如 100°C 氧气），目标设 20°C     | 出气温度为 20°C（误差仅浮点级），一次经过即达目标；建筑温度上升                                                                                                                                                                                                          |
| T6  | 精确调温（加热）    | 通入约 -25°C 气体，目标设 20°C（或相反）           | 出气温度等于目标设定值，一次经过到位；建筑温度相应下降（加热气体时）                                                                                                                                                                                                          |
| T7  | 滑块控制        | 选中建筑，拖动滑条                            | 目标温度文字随拖动实时变化；气体出气温度随新目标变化；无卡顿或递归异常                                                                                                                                                                                                         |
| T8  | 滑条范围        | 拖到两端                                 | 可在 -272°C \~ 1726°C 之间以 1°C 步长调整；组件内部被钳制在 1K\~2000K                                                                                                                                                                                         |
| T9  | 手动整数输入（含负数） | 输入 `-25` 回车或点「设定」；再输入 `20` 回车        | 目标温度、滑条位置、输入框文本同步为对应值；气体出气温度等于该值                                                                                                                                                                                                            |
| T10 | 非法输入        | 输入空、字母、小数（如 `abc`、`1.5`）后回车或失焦 / 点设定 | 目标温度不变，输入框自动恢复显示当前目标温度整数                                                                                                                                                                                                                    |
| T11 | 读数与状态刷新     | 给建筑通风，观察侧屏                           | 约 0.2 秒刷新一次：进气 / 出气温度从「暂无」变为实际度数；运行时「正在调节」，停机 / 无气流时「待机」                                                                                                                                                                                    |
| T12 | 启停控制        | 断电或给自动化红信号                           | 建筑停止调节并进入待机（`operational.SetActive(false)`），恢复后继续工作                                                                                                                                                                                         |
| T13 | 名称与面板字色     | 目视检查侧屏与信息面板                          | 所有文字为深色、清晰可见；标题为「气体恒温调节器」                                                                                                                                                                                                                   |
| T14 | 存档读档（按实现保证） | 设定温度后保存再读档                           | `TargetTemperatureK` 恢复为存档前数值（组件已标 `[Serialize]`，面板显示一致）                                                                                                                                                                                    |
| T15 | 过热（按实现保证）   | 长时间运行使建筑温度超过 1000°C                  | 触发游戏过热损坏逻辑（`OverheatTemperature = 1273.15 K`）                                                                                                                                                                                               |



***

## 七、常见问题与排查表

> **官方参考**：《缺氧》官网《故障排除指南》<https://www.workbuddy.cn/space/d/9Ue8OZ7vls4ekytAOk5tIY>。遇到游戏启动崩溃、Mod 无法加载或文件缺失等通用问题时，先按官方指南检查游戏环境，再对照下表定位本 Mod 的具体问题。



| 现象 / 日志                                                                                        | 根因                                                                   | 正确处理                                                                             |
| ---------------------------------------------------------------------------------------------- | -------------------------------------------------------------------- | -------------------------------------------------------------------------------- |
| Mods 菜单显示「模组过期」且无法勾选                                                                           | `mod_info.yaml` 缺少 `APIVersion: 2` 或构建号过低                            | 补齐 `APIVersion: 2`、`minimumSupportedBuild: 766861`                               |
| 启动崩溃 `First anim file needs to be non-null` / `Missing Anim`                                   | 动画名写错                                                                | 使用 `liquidconditioner_kanim`（无下划线）                                               |
| `requires a component of type Storage as requested by ConduitDispenser`                        | 加了 `ConduitDispenser` 但缺 Storage 或根本不需要 Dispenser                    | 不添加 `ConduitDispenser`；保留 `CreateDefaultStorage` + `ConduitConsumer` + 自定义组件推回管道 |
| 科技 / 建造菜单重复 key 崩溃或重复条目                                                                        | `LoadGeneratedBuildings`/`Db.Initialize` 启动时会被调用多次                   | 所有注册加静态布尔守卫，科技列表用 `Contains` 判重                                                  |
| 建筑信息显示 `MISSING.STRINGS.BUILDINGS.PREFABS.GASHEATREGULATOR.*`                                  | `Strings.Add` 一次传入多对键值被解析成嵌套路径                                       | 每条文案单独调用一次 `Strings.Add(key, value)`                                             |
| 侧屏文字完全看不见                                                                                      | 浅色面板误用浅色文字样式                                                         | 改用 `PUITuning.Fonts.TextDarkStyle` / `UIDarkStyle`                               |
| 拖动滑条但面板数字不变                                                                                    | 修改 `PLabel.Text` 不会刷新已构建控件                                           | 保存 `AddOnRealize` 找到的 `LocText`，修改 `LocText.text`                                |
| 输入负温度被拒绝 / 过滤                                                                                  | `PTextField.FieldType.Integer` 不允许负号                                 | 使用 `FieldType.Text`，自行 `int.TryParse` 解析并钳制                                      |
| 滑条回调编译报类型不匹配                                                                                   | `PSliderSingle.OnValueChanged` 不是 `Action<float>`                    | 使用 `(GameObject source, float value)` 委托                                         |
| 编译报缺少 `LocText`/`TMP_InputField`/`MaskableGraphic` 类型                                          | 未引用 TMP 或 Unity UI 程序集                                               | 添加 `Unity.TextMeshPro`、`UnityEngine.UI`、`UnityEngine.TextRenderingModule` 引用     |
| 编译报 `CS0165 使用了未赋值的局部变量`                                                                       | `out` 变量声明未初始化且存在提前返回路径                                              | 局部整数解析变量初始化为 0                                                                   |
| 编译通过但游戏行为没更新 / 复制 DLL 失败                                                                       | 游戏进程仍占用 DLL，或旧文件未覆盖                                                  | 完全退出游戏后部署，部署后比对哈希                                                                |
| 部署后 Mod 不生效                                                                                    | 崩溃退出后 `mods.json` 中 `enabled` 被改为 false，或 `mod_info.yaml` 未与 DLL 同目录 | 改回 true 或在 Mods 菜单勾选；确认部署目录三件套齐全                                                 |
| 日志警告 `Building GasHeatRegulator has not been added to plan screen subcategory organization...` | 仅分类组织提示                                                              | 不影响使用，可忽略                                                                        |
| 游戏内气体温度不精确等于目标                                                                                 | 仍在用旧版限速 / 插值逻辑或旧 DLL                                                 | 确认组件把 `TargetTemperatureK` 直接钳制后传给 `gasConduitFlow.AddElement`，并确认部署的是最新 DLL     |



***

## 八、参考资源（仅核对，不要求照抄）



* **过程与源码全文**：`C:\Users\57764\Desktop\GasHeatRegulator_项目创建过程记录.md`（附录 A 含 v1.0.3 五个 `.cs`、完整工程文件、`mod_info.yaml`、`zh-CN.po` 全文；另有 14 个章节记录真实开发与踩坑过程）。

* **GitHub 仓库**：`https://github.com/N0-1-C/oni-mods`，Mod 位于 `GasHeatRegulator/`；其中包含 `libs/PLib.dll`、成品 `GasHeatRegulator.dll`（18432 字节，SHA256 `0A6758B56F20F68E6D980A34F9DC7F179F00A6EEE1BB14D1192C2F4BE74FB1FA`）与全部源码，可直接对照或作为二进制依赖来源。

* **不得写入仓库或文档的内容**：任何 GitHub 令牌、账号密钥、本机敏感配置。



***

**复现完成的判定标准**：第六节 T1\~T15 中 T1\~T11 与 T13 必须在游戏内实际验证通过；T12、T14、T15 按规格实现并核对代码路径即可（原项目也仅按官方模式实现，未单独做专项实测）。全部满足后即视为成功复现 v1.0.3「气体恒温调节器」。