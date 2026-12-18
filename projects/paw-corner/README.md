# 街坊宠物店 · PAW CORNER

**白天照顾猫狗、打理街坊生意。打烊后，你就是店里的白猫。**

白天在同一间店里接宠物洗护单、从后仓取货补架、收银和订货。玩家可以自己暂停接客，先把手上的洗护做完。夜里，柜台、路缘和回收桶变成白猫要绕过、迈上或翻越的地形。杯子可以扒开，水碗可以低头舔饮。

![黄昏中，白猫蹲在街坊宠物店门口](media/paw-corner-cover.jpg)

*宣传概念图*

## 从哪里看起

| 内容 | 能看到什么 |
| --- | --- |
| [艺术规范](docs/art-direction.md) | 黄昏街区、宠物店门面、室内灯光、猫狗比例和动作接触怎么统一 |
| [工程设计](docs/engineering.md) | 一笔生意如何结算保存，白猫怎样转身换步、触水起波和四爪落地 |
| [实机数据与复算](docs/verification.md) | 同路线上旧版与新版的逐帧对照，以及饮水、高处落地的 Windows 样本 |
| [公开的经营规则代码](src/PetShop.Domain) | C# 领域逻辑，脱离 Unity 也能运行测试 |
| [素材来源与公开范围](docs/asset-provenance.md) | 概念图、代码、测试数据和外部资产的来源 |

## 可以自己运行的检查

在仓库根目录运行。经营测试需要 .NET 10 SDK，脚掌数据复算需要 Python 3.8 或更新版本。

```sh
dotnet run --project projects/paw-corner/tests/PetShop.DomainTests/PetShop.DomainTests.csproj --configuration Release
python projects/paw-corner/tools/measure_paw_slip.py
```

公开版可运行经营测试和数据复算。完整 Unity 场景、第三方模型和 Windows 试玩包在游戏工程中管理。动效数字来自指定 Windows 路线和版本，覆盖范围见[验收记录](docs/verification.md)。

[English overview](../../README.md)
