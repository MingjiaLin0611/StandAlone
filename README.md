# StandAlone

Unity 单机二次元搜打撤原型。当前包含主菜单、藏身处、旧港码头、靶场、可替换人形角色、手部握持、Q/E 探头、4×1 随身储物、可穿戴胸挂与背包及逐件搜索容器。

## 打开项目

**直接试玩：双击 `Builds/StandAlone-Windows/StandAlone.exe`。** 保留同目录下的 `StandAlone_Data`、`MonoBleedingEdge` 和 DLL，不能只移动 exe。当前玩家角色是方块版丰川祥子。像素画参考了工程内很ying的哈呵制作的祥子模型。进入旧港或靶场后默认持 M4A1。按 5 可直接试用 MCX SPEAR，3 切手枪。旧港和靶场的出生点前方都有灰色长枪箱，旁边是带提手的深色金属弹药箱。

在 Unity Hub 中添加本目录下的 `StandAlone` 文件夹，使用 Unity **6000.3.28f1**。
打开 `Assets/Scenes/MainMenu.unity`，点击 Play。

主菜单中央展示当前角色：
- **藏身处**：进入地下大厅。按 V 切换到第一人称，可步行查看供电、储物、休息和工作四个区域。大厅暂用满级白光 LED。Unity 编辑器的 **StandAlone → 藏身处设施预览** 可逐件或整厅切换 0–3 级。[设施模型对照](docs/prototype-3-hideout-checklist.md#功能区与设施位)
- **选择行动区域**：点击“开始行动”进入旧港码头，或点击“进入靶场”练习射击。
- **背包**：查看本次运行中带回的物资。
- **退出游戏**：关闭独立运行版本；编辑器中使用 Stop。

## 操作

| 场景 | 操作 |
|---|---|
| 藏身处总览 | 按住鼠标右键旋转，滚轮缩放 |
| 藏身处视角 | V 或右上按钮切换总览 / 第一人称 |
| 玩家视角 | Enter 或小键盘回车切换第一 / 第三人称；关镜后回到开镜前的人称 |
| 移动 | WASD 移动，鼠标观察；按住 Shift 奔跑，射击或瞄准后松开再按 Shift 可恢复奔跑，空格低跳，空中呈站立姿态，按住方向键和 Shift 落地后继续奔跑，Ctrl 静步，C 切换站立 / 下蹲；蹲姿按 Ctrl 潜行 |
| 移动反馈 | 玩家和守卫移动时脚步静音。镜头随步伐轻微起伏，走跑切换和停步时平滑过渡。静步、蹲行和开镜时起伏进一步减弱 |
| 探头 | 按住 Q 左探、E 右探，松开回正；同时按下居中 |
| 切换武器 | 1 主长枪，2 副长枪，3 手枪，4 短刀，0 空手。5 交换副槽和备用长枪并拿起。初始副槽为 AKMN，备用为 MCX SPEAR。换装或跨场景后，每件武器保留自己的弹匣 |
| 武器箱 | 对准灰色长枪箱按 F 搜索。箱内有 M4A1、AKMN、MCX SPEAR、手枪、短刀，各一件，另有四种口径的基础弹药各 30 发 |
| 武器换装 | 主武器、副武器、手枪、近战各有 5 列 × 2 行。双击搜出的武器可放入默认槽，也可拖到指定槽。换下的武器回到来源格；从箱子换入已占用的槽位时须先搜完。备用武器可放进有 5×2 或 2×5 空位的胸挂或背包，按 R 可旋转 |
| 补充弹药 | 在旧港或靶场出生点附近的弹药箱中搜索弹盒，移到随身格、胸挂或背包后按 R 装填。M4A1 用 5.56×45，AKMN 用 7.62×39，MCX SPEAR 用 6.8×51，手枪用 9 毫米。背包中的数字表示该盒剩余发数 |
| 射击 | 奔跑中单击左键只转为常规移动。持续按住左键 0.5 秒后开始连射，提前松开可在常规移动中重新点击射击。M4A1 为 850 发/分，AKMN 和 MCX SPEAR 为 750 发/分。手枪为半自动，每次按下左键只打一发，上限 180 发/分。右键点按开镜 / 关镜，按住右键约 0.22 秒时第一人称持续开镜、第三人称进入肩射，松开恢复，R 换弹 |
| 瞄准 | 腰射和肩射显示中心白点，枪口受阻时变橙。开镜时隐藏白点，通过枪上准具瞄准，着弹仍取击发瞬间的画面中心。持续射击时视角逐发上扬并略向两侧偏移，可用鼠标修正 |
| 靶场 | 击中三个固定靶中任一靶面，屏幕中央会短暂闪出 X，并播放一声命中提示音 |
| 背包 | Tab 打开 / 关闭。随身储物为 4 列 × 1 行，穿戴胸挂或背包后可使用该装备的收纳格 |
| 容器 | 对准 2.8 米内的物资箱，按 F 打开。出生点穿戴装备箱旁有「码头补给箱」，北端六号物资箱旁有「港务封存箱」。出港路牌下的阵亡巡逻兵也可按 F 搜刮，切换目标后各自保留搜索进度 |
| 物品摆放 | 点击拿起再点击放置，或拖放；R 旋转；预览显示「放置」或「无效」 |
| 取消摆放 | 右键或 Esc 取消，物品留在原处；未拿起物品时 Esc 关闭背包 |
| 菜单 | Esc 打开 / 关闭，可返回主菜单 |
| 旧港码头 | 沿主路箭头走到「出港 / EXIT」门架下，按 F 返回 |
| 南仓守卫 | 测试玩家有 10000 生命。南仓守卫有 100 生命，无护甲。可从港区制服辨认；他使用 M4A1 交替打三发短点射和单发。从西侧装卸门正面露面会引起交战。退到实墙后换门离开，可以观察他到上次目击的位置查看。枪弹基础伤害为 20，命中无甲人物的胸部、四肢、头部分别造成 24、16、40 点伤害。命中守卫身体时准星显示靶场同款 X，爆头时四个斜向各显示一对平行短线。每次命中播放一次靶场提示音。击倒后，原地会留下可穿过的军绿色木箱。对准木箱按 F，按口袋、弹挂、背包、护甲、头盔和武器位搜刮；M4A1 保留剩余子弹。 |
| 切回游戏窗口 | 点击游戏画面恢复第一人称鼠标控制 |

## 武器手感

| 武器 | 射击模式 | 镜头后座力倍率 | 普通换弹 | 空仓换弹 |
| --- | --- | ---: | ---: | ---: |
| M4A1 | 全自动，850 发/分 | 1.00 | 2.80 秒 | 3.86 / 3.92 秒 |
| AKMN | 全自动，750 发/分 | 1.15 | 3.29 秒 | 3.90 秒 |
| MCX SPEAR | 全自动，750 发/分 | 1.35 | 3.60 秒 | 3.72 / 3.84 秒 |
| 手枪 | 半自动，最高 180 发/分 | 0.70 | 1.45 秒 | 1.75 秒 |

长枪的换弹锁跟随对应的 GCR 片段，M4A1 与 SPEAR 有两段交替使用的空仓换弹。手枪只使用换弹计时，手枪和短刀保持静态握持。

## 更换玩家角色

当前试玩版包含角色系统。更换角色后，使用下列编辑器流程更新试玩版。

1. 把角色及贴图放入 Unity 项目的 Assets 文件夹，保留素材包的相对目录。原始 PMX、PMD 会自动导入。对于 FBX，可在 Inspector 的 Rig 页选择 Humanoid → Create From This Model → Apply。VRChat 角色可直接选择带有效人形 Avatar 的预制体。
2. 在 Project 面板选中模型，打开 **StandAlone → 设为玩家角色**。窗口可预览全身动作、第一人称和瞄准姿势。遇到特殊骨名时，展开骨骼映射补选提示的关节，再点击「检查骨骼并预览」。
3. 点击 **使用此角色**，从 MainMenu 开始 Play。主菜单、藏身处和地图都会读取当前角色。需要更新独立试玩版时，执行 **StandAlone → Build Windows Player** 并保留整个输出文件夹。
4. 恢复方块祥子可执行 **StandAlone → 方块角色 → 生成并使用方块 Saki**。想使用原版祥子时，选择 `Assets/Art/Character/Saki/Saki.fbx` 并执行上面相同的角色设置流程。

### 导入 Minecraft 角色

| 手头的文件 | 在 Unity 中的操作 |
| --- | --- |
| 现代玩家皮肤 PNG | 将图片放进 `Assets`，在 Project 面板右击 PNG，选择 **StandAlone → 从皮肤生成并使用角色**。Steve 选经典手臂（4 px），Alex 选纤细手臂（3 px）。可以使用 64×64 及其整数倍方形贴图，包括帽子、袖套和裤腿外层。 |
| Blockbench 的 `.bbmodel` 工程 | 把文件和相对路径引用的 PNG 一起放进 `Assets`，也可在 Blockbench 保存时嵌入 PNG。Unity 自动生成带层级、材质和蒙皮的模型。普通道具可以直接拖入场景。有完整人形关节的模型可用上面的角色设置流程。只有六个身体块的标准玩家模型，可将它的皮肤导出成 PNG，走上一行自动补齐肘、腕、膝、踝。 |

模型导入器读取 Blockbench 4.5–5.x 保存的 Generic、Skin、Bedrock Entity 和 Java Block 方块工程，导入绑定姿态、方块 UV 或逐面 UV、旋转中心和分组。非方块网格、Blockbench 动画片段，以及 Minecraft 运行时使用的原始 JSON 需要先在 Blockbench 中处理。玩家动作由 StandAlone 的 Humanoid 控制器驱动。

内置祥子使用史蒂夫式方头、直筒躯干与等截面四肢，蓝发和服装画在基础皮肤上。可编辑像素源稿为 `ArtSource/BlockSaki/draw_skin.py`，成品为 `StandAlone/Assets/Art/Character/BlockSaki/SakiSkin.png`。修改内置皮肤后，执行 **生成并使用方块 Saki** 可以更新角色。第一人称使用从全身模型提取的同尺寸手臂网格，双手按整块手掌定位，允许与设备局部相交。[同机位全身对照](docs/screenshots/block-saki-scale.jpg) · [第一人称动作截图](docs/screenshots/block-saki-actions.jpg) · [旧版开镜连射与实际落点](docs/screenshots/block-saki-aim-burst.mp4) · [双视角射击与末发复位](docs/screenshots/block-saki-recoil.mp4) · [双视角换弹录像](docs/screenshots/block-saki-reload.mp4) · [双视角持物走跑录像](docs/screenshots/block-saki-movement.mp4)。

移动使用原地 Humanoid 动画。方向和步频跟随玩家实际移动速度，C 蹲起，Ctrl 静步或蹲姿潜行，F 搜索时支撑手暂时松开。搜索距离继续使用 2.8 米。

首版处理带权重的人形模型、基础漫反射贴图和线性蒙皮。MMD 的 SDEF、QDEF 采用线性近似；表情、衣发专用物理、Toon/Sphere 材质及 VRChat 专属逻辑需要单独适配。未绑定骨骼的网格需要先在建模软件中完成蒙皮。

## 工程

- [AGENTS.md](AGENTS.md) 记录模块边界、推荐设计模式、Unity 开发资料和分支约定。
- `StandAlone/Assets/Scripts`：导航、界面与角色控制。
- `StandAlone/Assets/Editor/PrototypeBuilder.cs`：可复现的场景搭建工具。菜单 `StandAlone > Build Prototype Scenes` 会重建四个原型场景，覆盖手动场景调整。
- `StandAlone/Assets/Editor/BuildPlayer.cs`：编辑器菜单 `StandAlone > Build Windows Player`，输出 `Builds/StandAlone-Windows/StandAlone.exe`。
- `StandAlone/Assets/Tests`：导航与场景往返测试。
- `docs/asset-sources.md`：免费资源来源与许可。
- `StandAlone/Assets/Art/UltimateGuns/FBX`：Ultimate Guns Pack 完整模型集。
- `StandAlone/Assets/GcrTrial`：旧港装备的 M4A1 部件、动画和换弹声音，取自本地 GCR 1.3.3-BETA 试玩工程。
- `StandAlone/Assets/Audio/Weapons`：CC0 AR-15 单发与突击步枪换弹声。
- `docs/progress.md`：当前实现和验证记录。
- `docs/item-catalog.md`：30 种物品的品质、占格和搜索规则。

## 搜刮规则

编号物资箱有旧木箱、运输木箱和硬质箱三种外形。出生点用长箱存放穿戴装备，码头补给存放在旧木箱中，北端港务封存箱带有金属横扣。[容器实景](docs/screenshots/old-port-loot-crates.jpg)

旧港主路东侧的南、北转运仓各有三个常开装卸门。南仓工作台上的提梁工具箱可搜出扳手、轴承、齿轮和六角螺母。北仓的建材托盘用两道钢带捆住板材，可搜出六角螺母、线缆和轴承。油料托盘与港务测绘器材箱也可搜刮。测绘器材箱取自 Kenney Blaster Kit 2.1（CC0）。装卸区的木料、管材、空托盘与作业车均为场景陈设。[弹药、武器、工具和建材容器实景](docs/screenshots/old-port-special-cargo.jpg) · [旧港细化前后实景](docs/screenshots/old-port-environment.jpg)

旧港沿路放有 6 个物资箱，每箱 5 件，合计 30 种测试物品。打开后逐件揭示，白 / 绿 / 蓝 / 紫 / 金 / 红分别耗时 0.5 / 1 / 1.5 / 2.5 / 4 / 6 秒。未揭示物品隐藏名字和占格；搜索中可取走已发现的物品，搜完后可向容器放回物品。

关闭容器或切出游戏会暂停搜索；同一地图内再次打开会继续。背包在主菜单、藏身处、地图之间保留，**关闭游戏后重置**；重新进入地图会刷新箱内物品。选择物品可查看名称、品质、尺寸和说明。

导航核心可以脱离 Unity 验证：

```powershell
pwsh -NoProfile -File tools/Test-Navigation.ps1 -Source StandAlone/Assets/Scripts/Flow/NavigationState.cs
```

完整验证状态以 `docs/verification.md` 为准；文件存在或脚本编写完成不代表已通过运行验证。
