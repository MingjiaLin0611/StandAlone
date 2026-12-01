# 藏身处素材索引

主工作副本的 `ArtSource/Prototype3/Hideout/` 归档了 29 个源文件，合计 19,408,165 字节，包括四套 Poly Haven 模型的 glTF、网格缓冲和纹理，家具表面素材，以及 Kenney 的完整家具包。清单按文件记录下载地址、字节数和 MD5，可用于在新机器上恢复原件。两套旧港墙地纹理随工程提交。[逐文件下载清单](prototype-3-hideout-files.csv)

## 家具模型库

在 Unity 的 Project 窗口打开 `Assets/Art/Hideout/Furniture/`，从以下两个子目录拖入 GLB 即可试摆。预览中可按外形对照文件名。[18 款家具预览](screenshots/hideout-furniture-library.jpg)

### Kenney 低模家具

`Kenney/` 收录 Furniture Kit 2.0 中的 16 款模型。工程文件沿用包内文件名，原件位于 `Kenney/kenney_furniture-kit.zip` 的 `Models/GLTF format/` 目录。完整 ZIP 含 140 个 GLB，根目录的 `License.txt` 标明作者 Kenney 和 CC0 1.0 许可。[作者发布页](https://kenney.nl/assets/furniture-kit) · [归档所用镜像](https://github.com/WaviestSun/atelier-packs/releases/download/packs-2/kenney_furniture-kit.zip)

| 类别 | 工程文件名 |
| --- | --- |
| 冰箱 | 小冰箱 `kitchenFridgeSmall.glb`、立式冰箱 `kitchenFridge.glb`、大型冰箱 `kitchenFridgeLarge.glb` |
| 柜子与书架 | 床头抽屉柜 `cabinetBedDrawer.glb`、厨房抽屉柜 `kitchenCabinetDrawer.glb`、带门书柜 `bookcaseClosedDoors.glb`、开放书架 `bookcaseOpen.glb` |
| 床铺 | 单人床 `bedSingle.glb`、双人床 `bedDouble.glb`、上下铺 `bedBunk.glb` |
| 坐具 | 扶手椅 `loungeChair.glb`、双人沙发 `loungeSofa.glb`、转角沙发 `loungeSofaCorner.glb` |
| 桌子与照明 | 书桌 `desk.glb`、茶几 `tableCoffee.glb`、落地灯 `lampRoundFloor.glb` |

工程 GLB 的根层级已将原模型放大 2 倍，并将原点对准家具底面的中心。场景实例保持 `Scale = (1, 1, 1)` 即可按米摆放。例如立式冰箱宽 0.86 × 深 0.58 × 高 1.84 m，单人床宽 1.14 × 长 2.25 × 高 0.75 m，双人沙发宽 1.96 × 深 0.82 × 高 0.92 m。

### Poly Haven 写实家具

`PolyHaven/` 下两款家具均为 Kirill Sannikov 制作，采用原始米制尺寸。各款将归档 glTF、同目录的 `.bin` 和 `textures/` 中的 1K 底色、法线、遮蔽／粗糙度／金属度贴图打包为单个 GLB。[CC0 许可](https://polyhaven.com/license)

| 工程文件 | 归档源模型 | 尺寸（宽 × 深 × 高） |
| --- | --- | --- |
| 旧漆木柜 `PaintedWoodenCabinet.glb` | `painted_wooden_cabinet/painted_wooden_cabinet_1k.gltf` | 1.20 × 0.62 × 1.18 m。[作者资源页](https://polyhaven.com/a/painted_wooden_cabinet) |
| 皮沙发 `LeatherSofa.glb` | `sofa_02/sofa_02_1k.gltf` | 1.81 × 0.82 × 0.71 m。[作者资源页](https://polyhaven.com/a/sofa_02) |

## 开局设施

表中资源 ID 同时是本地资料目录名。模型尺寸取自作者页面的源数据并换算为米，三角形数取自归档 glTF 的索引。

| 用途 | 资源 ID · 作者 | 试装依据 |
| --- | --- | --- |
| 入口灯座 | `pull_chain_light_socket` · Josh Dean | 瓷座直径约 0.110 m，含拉链高约 0.165 m。灯座与拉链共 10,902 个三角形，优先用于入口近景。[资源页](https://polyhaven.com/a/pull_chain_light_socket) |
| 入口灯泡 | `lightbulb_01` · Josh Dean | 直径约 0.060 m，高约 0.100 m，4,372 个三角形。灯泡含半透明玻璃和自发光贴图，现场暖光仍由藏身处的点光源控制。[资源页](https://polyhaven.com/a/lightbulb_01) |
| 休息区床垫面料 | `fabric_pattern_05` · Rob Tuytel | 沿用贴地床垫网格。布纹一个循环约 0.50 m，1K 颜色款 `col_01`、OpenGL 法线和粗糙度各一张。铺在床垫顶面后按实际长宽平铺。[资源页](https://polyhaven.com/a/fabric_pattern_05) |
| 储物区普通柜子 | `painted_wooden_cabinet` · Kirill Sannikov | 双门双抽，宽 1.195 × 深 0.617 × 高 1.182 m，2,227 个三角形。门和抽屉各有节点；静态初版可用覆盖柜身的 BoxCollider。[资源页](https://polyhaven.com/a/painted_wooden_cabinet) |

试装模型时将相应目录整体复制到 Unity 的美术目录，保持 `.gltf`、`.bin` 与 `textures/` 的相对位置。工程已锁定 glTFast 6.21.0。导入后从设施锚点挂模型，按上表核对实际尺寸。床垫用 URP Lit，以 `col_01` 作为 Base Map，将 `nor_gl` 标为 Normal map。需要保留织物的局部光泽差异时，将粗糙度反相写入光滑度通道。[Unity glTFast 编辑器导入文档](https://docs.unity3d.com/Packages/com.unity.cloud.gltfast@6.21/manual/ImportEditor.html)

## 地下室墙地

直接引用 `StandAlone/Assets/Art/Port/Surfaces/` 下对应目录。两组均有 2048 × 2048 的 `Surface.png` 和 `Normal.jpg`。前者的 RGB 是底色，alpha 是光滑度。藏身处可使用独立的 URP Lit 材质，光滑度来源选 Albedo Alpha。[工程贴图说明](../StandAlone/Assets/Art/Port/Surfaces/Sources.txt)

| 目录 | 作者 | 尺寸与用途 |
| --- | --- | --- |
| `concrete_wall_003/` | Dimitrios Savva（摄影）、Rico Cilliers（处理） | 源纹理宽约 3 m，工程中已为 8 m 重复单元处理过颜色与法线，墙面可依照旧港材质的比例试装。[墙面来源](https://polyhaven.com/a/concrete_wall_003) |
| `concrete_floor_01/` | Rob Tuytel | 源纹理宽约 2 m，旧港地面也按 2 m 重复，可沿用这个尺寸。[地面来源](https://polyhaven.com/a/concrete_floor_01) |

## 家具表面原文件

工程材质路径为 `Assets/Art/Hideout/Finishes/`。每套从 1K 缩至 512 × 512，颜色 PNG 的 RGB 存底色，alpha 存反相的粗糙度。独立 JPG 法线使用 OpenGL 方向。米制 UV 下的表面尺寸与 URP Lit 参数见[素材来源](asset-sources.md#藏身处家具表面)。

| 工程材质 | 原文件和包内路径 | 许可 |
| --- | --- | --- |
| Oak | `oak_veneer_01/oak_veneer_01_{diff,nor_gl,rough}_1k.jpg` | [Poly Haven CC0](https://polyhaven.com/license) |
| Weave | `fabric_pattern_05/fabric_pattern_05_{col_01,nor_gl,rough}_1k.jpg`，与开局床垫共用原文件。 | [Poly Haven CC0](https://polyhaven.com/license) |
| Brushed metal | `Metal009/Metal009_1K-JPG.zip` 根目录下的 `Metal009_1K-JPG_{Color,NormalGL,Roughness}.jpg`。源金属度图为纯白，工程材质用统一金属度。 | [ambientCG CC0](https://docs.ambientcg.com/license/) |

## 在新工作副本恢复原文件

在主工作副本根目录运行以下 PowerShell。脚本只下载缺少的文件，每项均与清单比对；已有文件内容不同时会报出路径。

```powershell
$artRoot = Join-Path (Get-Location) 'ArtSource/Prototype3/Hideout'
foreach ($entry in (Import-Csv 'docs/prototype-3-hideout-files.csv')) {
    $path = Join-Path $artRoot $entry.path
    if (!(Test-Path -LiteralPath $path)) {
        New-Item -ItemType Directory -Force -Path (Split-Path $path) | Out-Null
        Invoke-WebRequest -Uri $entry.url -OutFile $path -ErrorAction Stop
    }
    if ((Get-Item -LiteralPath $path).Length -ne [long]$entry.bytes -or
        (Get-FileHash -Algorithm MD5 -LiteralPath $path).Hash -ne $entry.md5) {
        throw "素材与清单不符 $path"
    }
}
```
