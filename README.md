# ONI Mods — 《缺氧》游戏 Mod 集合

本仓库用于存放我为《缺氧》(Oxygen Not Included) 制作的自定义 Mod。

## Mod 列表

| Mod | 说明 | 版本 |
| --- | --- | --- |
| [GasHeatRegulator](GasHeatRegulator/) | 气体恒温调节器：把气体管道中的气体一次调节到面板设定的目标温度 | v1.0.3 |

## 目录约定

每个 Mod 放在独立子文件夹中，内部包含：

- `Source/`：C# 源码与 `.csproj` 工程
- `GasHeatRegulator.dll` / `PLib.dll` / `mod_info.yaml`：可直接安装到 `mods/local/<Mod名>/`
- `strings/`：本地化文本
- `README.md`：安装、编译与实现说明

## 通用环境

- 游戏版本 Build 766861（2026.12.17.02）
- .NET Framework 4.8
- 依赖 [PLib](https://github.com/PeterHanIndie/PLib) 4.26（仓库内已附带 DLL）
