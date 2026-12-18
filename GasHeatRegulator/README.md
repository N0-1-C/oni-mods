# 气体恒温调节器 (Gas Heat Regulator)

《缺氧》(Oxygen Not Included) 自定义建筑 Mod：把一个可设定目标温度的气体调温装置加入游戏。

- **建筑名**：气体恒温调节器
- **建筑 ID**：`GasHeatRegulator`
- **建造分类**：HVAC（暖通空调）
- **科技**：温度调节（`TemperatureModulation`）
- **占地**：2×2，不可旋转
- **耗电**：1W，可接自动化信号控制启停
- **过热温度**：1000°C

## 功能特点

- 气体从左下角进气口进入、右下角出气口排出，可串联进任意气体管道。
- **一次经过直接到位**：气体经过一次就会被调整为面板设定的目标温度（-272°C ~ 1726°C），不限速。
- **控制面板**：选中建筑后，右侧侧屏提供：
  - 温度滑块（整数摄氏度）
  - 手动输入整数温度 + “设定”按钮（支持负数，回车或点按钮生效）
  - 实时显示目标温度、上次进气温度、上次出气温度与运行状态
- **热量由建筑自身承担**：加热气体时建筑降温，冷却气体时建筑升温（通过 `StructureTemperatures.ProduceEnergy` 记账），不凭空产生或消灭热量。

## 安装方法

1. 先安装 [PLib](https://github.com/PeterHanIndie/PLib)（本仓库已附带 `libs/PLib.dll` 与 `GasHeatRegulator.dll` 同目录的部署版本，无需单独安装 PLib 也能运行）。
2. 将本目录下以下文件复制到：
   `文档\Klei\OxygenNotIncluded\mods\local\GasHeatRegulator\`
   - `GasHeatRegulator.dll`
   - `PLib.dll`
   - `mod_info.yaml`
3. 启动游戏，在「模组」菜单中勾选 **GasHeatRegulator** 即可。

## 从源码编译

需要环境：Visual Studio 2022+（含 .NET Framework 4.8 开发工具）或 MSBuild；已安装《缺氧》。

```powershell
MSBuild Source\GasHeatRegulator.csproj /t:Rebuild /p:Configuration=Release
```

输出 `GasHeatRegulator.dll` 到项目根目录。`Source\GasHeatRegulator.csproj` 中的游戏 DLL 路径默认指向 `D:\SteamLibrary\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed\`，如安装位置不同请自行修改 `<HintPath>`。

## 项目结构

```
GasHeatRegulator/
├── GasHeatRegulator.dll                 # 编译产物（可直接安装）
├── PLib.dll                             # PLib 4.26.0（运行依赖，已随 Mod 附带）
├── mod_info.yaml                        # Mod 元数据（APIVersion 2, build 766861）
├── libs/PLib.dll                        # 编译引用
├── strings/zh-CN.po                     # 中文本地化文本
├── docs/                                # 项目过程记录与复现指导文档
├── README.md
└── Source/
    ├── GasHeatRegulator.csproj          # .NET Framework 4.8 工程
    ├── GasHeatRegulatorMod.cs           # Mod 入口（UserMod2 + PLib 初始化）
    ├── GasHeatRegulatorConfig.cs        # 建筑定义（IBuildingConfig）
    ├── GasHeatRegulatorComponent.cs     # 调温逻辑（ISim200ms）
    ├── Patches/RegisterBuildingPatch.cs # 注册：建筑/文本/科技/侧屏
    └── UI/GasHeatRegulatorSideScreen.cs # PLib 控制面板侧屏
```

## 文档

- [项目创建过程记录（含完整源码附录）](docs/GasHeatRegulator_项目创建过程记录.md)
- [无源码复现指导（供 Agent 从零实现）](docs/GasHeatRegulator_复现指导.md)

## 实现原理

1. **进气**：`ConduitConsumer` 把气体管道中的气体收进建筑内部 `Storage`（容量 2kg，进气速率 1kg/s）。
2. **调温**：`GasHeatRegulatorComponent.Sim200ms` 每 200ms 检查 `Storage` 中的气体，计算 `newTemp = clamp(TargetTemperatureK, 1K, 2000K)`，通过 `Game.Instance.gasConduitFlow.AddElement` 把等质量气体以新温度送回输出格管道。
3. **热量记账**：`heatKj = (newTemp - 原温度) × 比热容 × 质量`，调用 `StructureTemperatures.ProduceEnergy` 反向作用于建筑自身温度。
4. **UI**：基于 PLib 4.26 的 `PPanel` / `PLabel` / `PSliderSingle` / `PTextField` / `PButton` 构建侧屏；通过 Harmony 补丁在 `DetailsScreen.OnPrefabInit` 后调用 `PUIUtils.AddSideScreenContent<T>()` 注册。

## 参考 API 注意事项

- `Strings.Add(params string[])`：一次调用只传一对 `(key, value)`，传多对会被错误解析成嵌套路径，界面显示 `MISSING.STRINGS...`。
- PLib 的 `PLabel.Text` 在构建后不会刷新已显示的文本，需要拿到其子节点上的 `LocText` 并修改 `LocText.text`。
- 游戏自带的调温建筑参考实现为 `AirConditioner`（温控器）与 `LiquidConditioner`（液温调节器）。

## 更新日志

### v1.0.3 (2026-12-18)
- 建筑改名「气体恒温调节器」，补充中文描述与效果说明
- 修复 `Strings.Add` 传参错误导致的 `MISSING.STRINGS` 问题
- 新增手动输入整数温度 + “设定”按钮
- 修复面板文字不随滑条/实时读数更新的问题（改为直接更新 `LocText`）
- 取消 50K/s 限速，单次经过直接达到目标温度
- 完成 PLib 控制面板（滑块设定、实时读数、状态显示）