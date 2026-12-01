# Verification

## 2026-12-01 · 原型 3 旧港东区与港务办公楼

Unity 6000.3.28f1 全量 EditMode **165/165**、PlayMode **92/92**，Windows x64 独立程序实景测试 **7/7**，均零跳过。导航、移动、库存和武器四组纯规则检查通过。正式试玩包已启动主菜单，在隔离的存档目录保存库存并正常退出。

- 使用玩家碰撞体从办公室南门经前台、工位和档案室进入会议室，沿八把椅子背后绕桌一圈后返回室外。复测时保留八席，两端座椅向桌面收拢。[办公楼四区实景](screenshots/old-port-office.jpg)
- 核对从出生点到北侧撤离点、五区箱前的导航路径，逐一按 F 打开十个新箱，等箱盖完全打开，再关闭界面观察复位。25 处随机物资点均在守卫巡逻点 12 米内。[旧港东区导览](screenshots/old-port-districts.jpg)
- 逐一验证六档品质的 63 个抽签位置，通用箱和专用箱均先抽品质。同一局取走物品再开箱会保留原库存和搜索进度。搜刮和整理库存静音。藏身处冰箱与储物架、旧港和靶场箱子的开合动作通过回归。

## 2026-11-29 · 南仓守卫呈现、短点射与人形搜刮

基线 `e721825`。Unity 6000.3.28f1 静音回归通过 EditMode **143/143**、PlayMode **73/73**，零跳过。四组纯规则检查通过。Windows x64 交付包重新构建并通过静音启动检查。

- [南仓守卫实景](screenshots/harbor-guard.jpg)。核对玩家与守卫的低面网格、骨架、持枪移动控制器和独立贴图，实射覆盖跟随骨骼的部位命中框。守卫在三发短点射和单发之间交替，每组之间停顿 0.65 秒，失去射线时中断当前点射。
- [军绿色遗物箱](screenshots/harbor-crate.jpg)。实景测试击倒守卫后瞄准箱子打开搜刮，关闭后用角色控制器走穿木箱。箱内 M4A1 保留死亡时的实际余弹。木材使用本地资源清单第 03 项的颜色贴图。
- [人形搜刮界面](screenshots/harbor-search.jpg)。口袋、穿戴收纳、护甲、头盔与武器按部位呈现。测试覆盖搜索进度、原实例取放、带内容换装、空头盔位及类型限制。

## 2026-11-29 · 守卫配装与部位伤害

从原型 2 的 `b55b67d` 开发。Unity 6000.3.28f1 静音全量 EditMode 139/139、PlayMode 72/72 通过，零跳过。旧港实景中，玩家以 M4A1 对同一名 100 生命的无甲守卫依次射击头部、胸部、手臂和腿，剩余生命依次为 60、36、20、4。守卫交战测试核对了玩家初始 10000 生命、枪口遮挡、守卫实际消耗弹数和阵亡后可搜索的 M4A1 弹匣。靶板伤害与玩家穿戴护甲的既有回归也已通过。

## 2026-11-29 · 旧港南仓视觉守卫

从原型 2 的 `7ef46fd` 开发。Unity 6000.3.28f1 静音全量回归通过，EditMode 139/139，PlayMode 71/71，零跳过。

状态机测试覆盖连续目视确认、重新发现玩家、冻结最后目击点，以及到点等待或路径不可达时恢复巡逻。旧港实景测试检查三个巡逻点的完整导航路径、背后经过、正面露面、低掩体挡住枪口、仓墙遮挡后停火、回到最后目击位置，以及阵亡后停止行动并留下受损护甲。

## 2026-11-29 · 原型 2 穿戴、敌军搜刮与跑步联调

从原型 2 的 `bf87122` 开发，合并后验证的玩法源码为 `f87bb0a`。Unity 6000.3.28f1 全量 EditMode **134/134**、PlayMode **70/70** 通过，零跳过。导航、移动、库存和武器四组规则检查均通过。

- 两种角色均验证三档胸挂、背包与护甲的替换、卸下、奔跑、换弹和人称切换。原版长发会盖住背包边缘，持枪时前臂会遮住部分胸袋。[装备正背面与动作对照](screenshots/prototype2-wearables.jpg)
- 旧港出港路牌下放置了一名阵亡巡逻兵。实景测试在物资箱、巡逻兵和个人背包之间切换，核对右栏显示、物品归属和各目标独立的搜索进度。[巡逻兵位置与外观](screenshots/prototype2-fallen-patrol.png)
- 第三人称平地直跑两秒，在 30、60、120 FPS 下均前进 12.0000 米。原版各记录 7 个完整支撑期，校准前鞋底最大滑动分别为 7.12、8.07、8.07 厘米。方块版校准后各记录 9 个完整支撑期，校准前最大滑动分别为 21.79、24.77、24.77 厘米。校准后两种角色在三档帧率的最大滑动均小于 0.1 毫米。[原版侧视对比](screenshots/prototype2-saki-run.mp4) · [方块侧视对比](screenshots/prototype2-block-run.mp4)

Windows x64 独立测试程序 **3/3** 通过，覆盖箱子与巡逻兵切换、三栏收纳与换装、在旧港换甲受击后经主菜单进入靶场、从库存装填并射击带甲靶。可用 `tools/Test-WindowsGameplay.ps1` 重跑。交付包通过 `BuildPlayer.Windows` 单独构建，完整目录为 `Builds/StandAlone-Windows/`，共 193 个文件，独立程序通过静音启动检查。交付包 `Nightfall.Runtime.dll` 的 SHA-256 为 `b989250b8de203e017b31a5599f04bcd7d3a416b5c61f24b3216ead4957c073d`。

测试、截图、构建与启动均使用 `NIGHTFALL_MUTE_AUDIO=1` 和 `-nosound`。编辑器与交付包日志在本机 `staging/proto2-release/`，独立测试程序结果在 `staging/windows-gameplay/4e01cabda69a4ace8186a29a61692938/gameplay.xml`。穿戴外观与操作手感仍待玩家试玩反馈。

## 2026-11-28 · 光学瞄具、机械瞄具与第一人称握持

在旧港用同一机位检查两种取景。MCX SPEAR 从已装 EOTech 的模型读取瞄具中心，AKMN 使用机匣上的机械瞄具定位点，M4A1 使用提把照门定位点，手枪使用静态模型的准星尖端。截图在手臂蒙皮更新之后采集，从左到右为 MCX、AKMN、手枪。[开镜实拍对比](screenshots/prototype2-sights.jpg)

MCX 修复前，屏幕中央 9×9 像素与移除枪械后的场景对照匹配数为零。修复后通过窗口中心定位和场景可见性检查。AKMN 与 MCX 从开镜退回腰射期间，实测方块角色两只手掌到枪身各自握点的距离均小于 2.5 厘米。M4A1 连射检查覆盖 144 帧；手枪同时检查准星和照门的投影。

Unity 6000.3.28f1 静音回归通过 EditMode 134/134、PlayMode 65/65，含换枪、换弹、射击后坐与第一、第三人称切换。Windows x64 包已构建并通过静音启动检查。运行时 DLL 的 SHA-256 为 `7e05a01cdf15fa5f6e2b9ef1e835e8cf78f6cd468f919d2a4a6bd9960e7005e9`。

## 2026-11-28 · AKMN 与 MCX SPEAR 第一人称后坐

玩法源码 `0fc7988`。在旧港码头分别测试两把枪的腰射和开镜。修复前，四种情况下机匣相对持枪挂点的位移与旋转都为零。修复后，本次单发测得 AKMN 腰射后移 2.20 厘米、开镜后移 1.72 厘米，MCX SPEAR 分别后移 2.59 和 1.74 厘米。四种情况下枪身均有转动，五发连射后均回到初始位置，射线起点的额外偏移均小于 1 毫米。

实机录像先演示单发，再演示五发连射。上排为 AKMN，下排为 MCX SPEAR，左列腰射，右列开镜。[静音对比视频](screenshots/akmn-spear-visual-recoil.mp4)

Unity 6000.3.28f1 静音全套验证通过 EditMode 134/134、PlayMode 64/64，零跳过。奔跑截图用例改在既有奔跑测试使用的空旷路段开始，并在移动前同步碰撞体。Windows x64 交付目录中的 193 个文件逐一比对 SHA-256，静音启动通过。运行时 DLL 的 SHA-256 为 `f2e3060f086010889341862b6142380585dc8e6326a5d490f569a4a1d92549e3`。

## 2026-11-28 · 模组动作、音效与各枪手感

玩法源码 `03ce9e3`。Unity 6000.3.28f1 静音回归通过 EditMode 134/134、PlayMode 60/60，无跳过。实景测试验证了 AKMN 和 MCX SPEAR 的弹匣与支撑手在换弹中发生位移、按片段时长完成装填，以及手枪、短刀维持静态握持。另有射速、手枪长按与重复点击、后座力配置、音效引用及事件时间的测试。音效以资源和时序验证，全程静音。

Windows x64 玩家包使用相同源码构建。交付目录的 193 个文件逐一校验，程序通过静音启动检查。运行时 DLL SHA-256 为 `57fdc23a4596f07057b8ebf6d22fe55751ca7b83349dc36b8c82a7efc764d6b8`。验证日志位于主工作区的 `staging/weapon-handling/`。

## 2026-11-28 · 地图武器箱与十格武器槽

玩法源码 `8746c1b`。Unity 6000.3.28f1 静音全套 EditMode **119/119**、PlayMode **57/57**，零跳过。旧港和靶场均通过瞄准箱子、打开、搜索和取枪的场景回归。武器箱内五件武器各占十格，另有四盒基础弹，每盒 30 发，合计占用 54 格。附近的弹药补给箱仍提供全部 19 种弹药。

背包测试覆盖未揭示物品、未搜完时换回旧枪的限制、双击换装、在同一窗口继续拖枪入包、恢复原槽。玩法回归验证同型号的两件武器分别留存余弹、移走当前持用物后切成空手，以及返回菜单再入场后的弹匣与开火。截图取自旧港打开武器箱后的游戏画面。[四个武器槽与箱内物品](screenshots/weapon-crate-inventory.png)

Windows x64 独立包交付在 `Builds/StandAlone-Windows/`。193 个文件逐一比对 SHA-256，交付目录中的程序通过静音启动检查。运行时 DLL 的 SHA-256 为 `c571e10deebd2be60c52fc4a7d1722e971f55d8d45f35ceaa87af1ce5bab2df7`。测试、截图、构建和启动均使用 `NIGHTFALL_MUTE_AUDIO=1` 与 `-nosound`，主工作区的 `staging/weapon-crates/` 保留 XML 和日志。

## 2026-11-28 · 原型 2 武器与弹药

从 `main` 的 `b6ddce8` 建立 `codex/prototype-2`，并行开发携带与模型切换、弹药库存与补给箱、生命与护甲。统一验证的玩法源码为 `9be4a50`，Unity 版本为 6000.3.28f1。全套 EditMode **113/113**、PlayMode **54/54** 通过，无跳过。导航、移动、库存和武器的独立 PowerShell 检查也已通过。

旧港实景测试通过交互窗口搜索并穿上巡防护甲，取走三级 6.8×51 弹盒，受击后带着余耐久和弹盒进入靶场。测试按 5 切换 SPEAR、打空初始弹匣、按 R 换弹，并从新装弹匣射击带甲靶板，核对生命、护甲耐久和库存实际扣数。两张场景均能搜索 19 种弹药。其他用例覆盖四槽切换、两把副枪独立余弹、短刀有效命中、四槽背包与返回菜单后的配装、两种人称下的模型交接。第一人称回归在蒙皮完成后检查两只手与 SPEAR 的握点距离均在 2.5 厘米以内。[旧港第一人称实拍](screenshots/prototype2-mcx-spear.png)

Windows x64 玩家包在 `Builds/StandAlone-Windows/`。交付时逐一比对了 193 个文件的 SHA-256，交付目录中的独立程序通过静音启动冒烟。玩法交互在 PlayMode 验证。运行时 DLL 的 SHA-256 为 `6a8be204502a27b81e85af284811af439593e670422f0b96d965dcd5c4165453`。测试、构建及玩家冒烟均使用 `NIGHTFALL_MUTE_AUDIO=1` 和 `-nosound`，本机日志和 XML 已放在主工作区的 `staging/phase2/`。

## 2026-11-28 · 奔跑转射击与跳跃站姿

功能提交为 `93056d6`。旧港输入测试覆盖奔跑时单击不耗弹、提前松开后重新点击开火、持续按住左键半秒开始射击，以及长按右键开镜。规则测试分别检查 0.499 秒和 0.5 秒的首发边界及后续射击间隔。奔跑跳跃期间检查了基础动画层的 `Standing` 片段，着地时速度恢复混合，持续按住方向键和 Shift 时移动速度为 6 米/秒。

Unity 6000.3.28f1 全套 EditMode 69/69、PlayMode 47/47，零跳过。Windows x64 已构建，交付目录的 193 个文件逐一校验。独立程序通过静音启动检查，玩法交互在 PlayMode 验证。运行时 DLL SHA-256 为 `14c63d0106f81c5953873bda08ab214b33be68d3ed36bbcc59fcaa4c7a5b64b6`。Unity 验证均使用 `NIGHTFALL_MUTE_AUDIO=1` 和 `-nosound`，本机日志及 XML 位于 `staging/sprint-jump/`。

## 2026-11-28 · 旧港物资、奔跑输入与低跳

从 `aa85846` 分出物资和移动两个 worktree，统一回归源码为 `5b7fa27`。Unity 6000.3.28f1 全套 EditMode **67/67**、PlayMode **47/47**，零失败、零跳过。导航、库存、移动、武器四组 PowerShell 检查通过。所有 Unity 测试、截图、打包和启动均设置 `NIGHTFALL_MUTE_AUDIO=1` 并传入 `-nosound`；PlayMode 与独立程序日志均记录静音初始化。

- 新增 12 类共 24 件拾取物，每件均验证图标可加载。旧港补给箱含 21 件，封存箱含 3 件限定品，原有六箱内容及揭示顺序通过回归。补给箱在穿戴箱左侧，避开出生点正前方。
- 旧港输入测试验证奔跑中单击射击、按住瞄准及持续按住 Shift。按 60 Hz 在同一起跳线测得原地、步行、奔跑跳的最高点均为 0.629 米，滞空 0.517 秒，水平距离分别为 0、1.808、3.100 米。测试使用场景角色和临时标准障碍，确认能跨 H/3 矮栏，受 H/2 平台阻挡，空中再次按键保持原跳跃轨迹。
- 基线的旧工程缓存下 EditMode 为 58/66，重新导入后回到 66/66。干净基线 PlayMode 为 44/45，换装测试在按钮获得 uGUI 射线深度前点击。修正后保留真实射线命中断言，持物姿态测试也在传送后同步物理位置。
- 通过菜单方法 `BuildPlayer.Windows` 构建 Windows x64，运行时代码对应 `ea8fdf9`（至 `5b7fa27` 仅变更测试）。交付目录 `Builds/StandAlone-Windows/`，运行时 DLL SHA-256 为 `01712810a43d0d19e2998bfa70cb5aa42dab4dc8311ab5f3316196fe39746ee3`。独立程序已静音启动并加载首场景，交互流程在 PlayMode 验证。

本机结果位于 `staging/parallel-1128/`，包括 `release-edit.xml`、`final-play.xml`、四组规则输出、`Windows-build.log` 与 `player-*.log`。

## 2026-11-27 · 收纳滚动边界与拖拽图标

随身储物调整为 4 列 1 行，固定在胸挂上方。PlayMode 用巡逻胸挂和远行背包连续向上、向下各滚动 12 次，检查两端的实际位置、反向滚动和最后一行的点击命中。跨栏拖放测试检查拖拽图标的精灵、透明度、指针位置和松手后的清理。[背包界面](screenshots/inventory-horizontal-pocket.png)

Unity 6000.3.28f1 通过 66 项 EditMode、45 项 PlayMode 和四组 PowerShell 规则测试。Windows x64 构建及静音启动检查通过。日志和测试结果位于 `staging/storage-scroll-drag/`。工作区基于 `9883af0`，运行时 DLL SHA-256 为 `4e0557f4fa137838bfdb24c63f2cffeb6cfe4a699b29158ae96d02eb84612375`。

## 2026-11-27 · 来源容器换装、地面方盒与四格随身储物

中栏胸挂上方固定显示 1 列 4 行。旧港码头的场景测试覆盖搜索中换装、原容器容纳失败回滚、背包内换装及从地面方盒交换装备。直接卸下后，方盒保留物品实例、耐久及内容物。第一与第三人称均验证了按品质显示名称、F 打开、重新穿戴及空盒清理。主菜单缺少落地点，卸下按钮禁用。[背包界面](screenshots/inventory-ground-storage.png) · [地面方盒](screenshots/ground-equipment-hover.png)

Unity 6000.3.28f1 通过 66 项 EditMode、45 项 PlayMode，零跳过。四组 PowerShell 规则测试通过。Windows x64 构建和首场景静音启动检查通过；交互在 PlayMode 验证。自动验证传入 `-nosound` 和 `NIGHTFALL_MUTE_AUDIO=1`，PlayMode 和独立程序日志确认静音初始化。结果位于 `staging/ground-equipment/`。工作区基于 `9883af0`，本轮未提交；运行时 DLL SHA-256 为 `26d3510abac866c7c031670c8c72eb53b5ea41125afa513492bc9ca04c598e0a`。

## 2026-11-27 · 双击换装与护甲容量

三档护甲均无内部格子，穿戴槽、护甲等级、耐久和外部占格保留。旧港场景的鼠标输入测试覆盖双击穿戴、双击和拖至已占用槽换装、空间不足时的静默回滚，以及返回主菜单后收纳状态的保留。[游戏画面](screenshots/wearable-inventory-current.png)

Unity 6000.3.28f1 通过 61 项 EditMode 和 44 项 PlayMode，零跳过；库存 PowerShell 检查通过。Windows x64 构建及启动检查通过，交互验证在 PlayMode 执行。结果在 `staging/wearable-gestures/`。当前工作区基于 `9883af0`，本轮未另行提交。打包运行时 DLL 的 SHA-256 为 `f0c10def59e7307f755c577781b0b2a572b0d7a623c421ac8a6f12d6712a7a2f`。

## 2026-11-27 · 穿戴装备与三栏收纳

旧港出生点左前方增设「穿戴装备箱」。原有六箱各五件，默认物品和搜索顺序已回归。胸挂、背包和护甲各三档，耐久和内部格子属于单个实例。保留原有 5×10 储物区作为换下装备的目的地。护甲等级暂取 1、3、5。

左栏显示人物、武器和穿戴槽，中栏同时列出各装备的实际格子，右栏搜刮目标依搜索进度逐件揭示。已保存场景的鼠标与按钮回归覆盖从右栏拖到左栏穿戴、从右栏拖到中栏存放、重叠放置和满格换装时原状保留、滚动前后命中区域、返回主菜单后继续整理同一批物品。[已穿三件装备时的游戏画面](screenshots/wearable-inventory.png)

Unity 6000.3.28f1 全部 61 项 EditMode、44 项 PlayMode 通过，零跳过。四组 PowerShell 规则检查通过。原版和方块角色的三个挂点已验证重复准备、视角切换和模型绑定。穿戴物的三维模型按要求延后，实际叠穿、奔跑和换弹遮挡待接入模型后验收。

Windows x64 构建通过，启动检查观察到 Direct3D 11、程序集、PhysX 和首场景加载；拖放与切图操作在编辑器 PlayMode 实测。工程基于 `9883af0` 所在工作区，本轮源码未提交。打包的 `Nightfall.Runtime.dll` SHA-256 为 `ac08b06fae88a9c1dddcb7912e2c8cf0914e9b40661cc3f8cf8030eab26e00e7`。完整结果在 `staging/wearables/final-EditMode.xml`、`final-PlayMode.xml`、`final-build.log` 和 `player.log`。

## 2026-11-26 · 随机后坐、开镜连射与中心命中

在旧港码头对准 13.9 米外的靶板，保持鼠标静止，开镜连射八发。逐发用击发时刻的画面中心独立求出靶面交点，并核对命中记录、曳光终点和弹孔位置。这一轮第八发比首发高 0.947 米，八发左右总跨度为 0.171 米。每发都会重新抽取偏移。对准具孔心的 144 次采样中，最大水平偏移为画面宽度的 0.25%，最大垂直偏移为画面高度的 0.31%。[开镜连射原速与慢放](screenshots/block-saki-aim-burst.mp4)

第三人称使用当前镜头的中心选取落点。近处掩体单独挡住枪口时，中心点变为琥珀色，保留弹量。测试也覆盖连发间接续、暂停、松开后的视角回正，以及普通射击和末发的枪身复位。[第一与第三人称后坐实拍](screenshots/block-saki-recoil.mp4)

Unity 6000.3.28f1 通过 43 项 EditMode 和 40 项 PlayMode，零跳过。四组 PowerShell 规则检查通过。Windows x64 构建通过 D3D11、程序集、PhysX 和首场景启动检查。原始测试与构建日志位于 `staging/aim-trajectory/`。运行时 DLL 的 SHA-256 为 `82b3fa1999479a9c3580ad00d9f3d933f7b95c21a91186555d355c13f1d98f15`。

## 2026-11-26 · 奔跑起伏、射击后坐与末发复位

第一人称奔跑时，持物画面在一个步态周期里的上下总行程为 3.4 厘米，左右总行程为 2.0 厘米。走路时持物稳定，第三人称持物跟随肩膀起伏。[双视角走跑实拍](screenshots/block-saki-movement.mp4)

同一站姿下逐帧比较，第一人称单发上跳从 8.89° 降到 1.40°。两个视角共用斜后退动作，机身实测后退 3.2 厘米并向右移动 0.9 厘米。复原用时 0.20 秒。到达末发的制作片段尾部后，局部零件回到持枪姿势，归零的弹药仍隐藏。连续射击在进行中的位移上接续，暂停冻结进度。该版的逐帧录像源保存在 `staging/shot-motion/shot/`。

`ShotRecoilTests` 覆盖两个人称的普通射击与末发、射击判定起点、重复触发与暂停。Unity 6000.3.28f1 通过 43 项 EditMode 和 36 项 PlayMode，零跳过。四套 PowerShell 规则检查通过。原始结果位于 `staging/shot-motion/baseline.xml`、`edit.xml`、`play.xml`。Windows x64 构建完成，启动检查通过 D3D11、程序集、PhysX 和初始场景加载，动作交互在 PlayMode 验证。运行时 DLL SHA-256 为 `9dd67e7e9ac3a5a5e4f9c3617cba3aae5441e9492d6482a373ab8081ac4662dd`。

## 2026-11-26 · 经典方块祥子与换弹重定向

内置皮肤只使用六个 Classic 基础区，共 1,632 个不透明像素、10 种颜色。游戏中实测方块角色身高 1.706 米，肩至腕 0.458 米，掌宽 0.092 米，装备长 0.895 米。第一人称与全身模型使用相同的网格尺寸。关节截面从切口旁的皮肤像素取色。[全身同机位对照](screenshots/block-saki-scale.jpg)

以每秒 60 帧检查原包的三段换弹。第一人称在六组左右臂采样中，上臂、前臂和手掌之间的弯折均为 0.0°。第三人称保留肩部挂点，前臂与手掌保持共线，动作超过可达距离时保持骨长。覆盖了换弹途中从第一人称切到第三人称并切回，以及回到静止姿势。[两个视角的三段完整换弹](screenshots/block-saki-reload.mp4)

持物走跑测试在每个视角下分别驱动行走和奔跑，读取完成姿态求解后的两侧上臂、前臂和手腕。以镜头或玩家为参照，修复前的最大步态摆幅为 36.60°。本次 24 组采样的最大摆幅为 0.00°。本次版本的连续画面位于 `staging/steve-style/motion/`。

Unity 6000.3.28f1 通过 43 项 EditMode、31 项 PlayMode，零跳过。四套 PowerShell 规则检查通过。原始结果在 `staging/steve-style/edit-final.xml`、`play-final.xml`、`baseline.xml`。Windows x64 出包成功，启动检查确认 Direct3D 11、程序集、物理和首场景完成初始化。运行时 DLL SHA-256 为 `4dd6e4b1ac41a15ed9af7ea556fe19e62abb88becf065ace09ec83f4a17fc949`。动作与视角交互在 PlayMode 验证。

## 2026-11-26 · 方块祥子与 MC 模型导入

方块祥子已设为活动玩家。Unity 6000.3.28f1 在相同的地图、机位、站姿和装备下测量了两种角色。下表为世界单位（米），掌宽取持枪时右手蒙皮沿掌横轴的投影跨度。方块祥子的全身与第一人称版本使用相同的手臂顶点尺度。

| 角色 | 可见身高 | 左右上臂关节间距 | 肩至腕骨链 | 掌宽 | 装备长度 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 原版祥子 | 1.704 | 0.208 | 0.454 | 0.072 | 0.895 |
| 方块祥子 | 1.710 | 0.249 | 0.458 | 0.094 | 0.895 |

本次初版的全身与第一人称原图保存在 `staging/block-saki/frames/`。38 项 EditMode、26 项 PlayMode 全数通过，零跳过。测试涵盖经典与 Slim 皮肤反复生成、双视角手臂尺寸、.bbmodel 分组与贴图、外部模型重新导入后的骨架快照、换弹后恢复和视角往返。四个 PowerShell 规则检查通过。XML 在 `staging/block-saki/edit-final.xml`、`staging/block-saki/proportions-play.xml`。

`BuildPlayer.Windows` 成功构建 `Builds/Nightfall-Windows/Nightfall.exe`，其运行时 DLL SHA-256 为 `35d6b5dc5e61850dc767fd8b3630f9b9c6ea9cbcb5d6be8c68208ebdff5e0335`。独立程序启动冒烟通过 Direct3D 11、程序集、PhysX 和场景加载检查，动作交互在 PlayMode 验证。源码未另行提交。

## 2026-11-26 · 主工程架构审查

重构前的 PlayMode 基线为 22/22。重构后，Unity 6000.3.28f1 完整 EditMode 为 30/30，PlayMode 为 23/23，均为零跳过。四个 PowerShell 规则检查均通过。运行记录位于 `staging/review-20261126/` 的 `baseline-play.xml`、`edit-final.xml`、`play-final.xml`。检查包括已有场景读取旧的设备引用、卸下与重新绑定、两轮真实菜单按钮回调、两个人称之间的往返、容器顺序、连续旋转、越界转移、生成角色恢复动画引用。

新的 Windows x64 包由 `BuildPlayer.Windows` 生成，Unity 构建进程退出码为 0。启动入口为 `Builds/Nightfall-Windows/Nightfall.exe`，运行时 DLL 的 SHA-256 为 `270ae3e8c905a77e8236a2a26d641d854e70ab6b4c1f40142e23b4ae8b9c0414`。检查了三个打包场景、运行库和素材说明，素材说明与来源文件逐字节一致。独立程序在 Direct3D 11 下启动，完成程序集和 PhysX 初始化。独立程序做了启动冒烟，全流程交互回归在编辑器 PlayMode 执行。构建与启动日志分别见 `staging/review-20261126/build.log`、`standalone.log`。

新包验证后，把下表中的 22 个旧开发包移入 Windows 回收站。共 4,147 个文件，4,014,116,982 字节。已逐项核对回收站原路径，`Builds/` 下剩余 `Nightfall-Windows`。GCR 的早期独立试玩构建也在这 22 项中，其工程副本位于 `staging/GCR-M4A1-FirstPerson`。

### 历史包和代码的对应关系

Git 在审查时只有设计文档提交 `9883af0`。下面是清理前直接从包内提取的运行时程序集 SHA-256。构建时刻按本地记录排列。同列相同表示运行代码相同，资源和编辑器工具需要独立核查。

- v03 → v04 的运行时增加了 110 个方法，涉及物品、搜索与 UI。v08 与 v09 的运行程序集完全相同，但包中的资源文件有差异。
- 角色整合的八个样本（Saki-M4A1 至 MenuToon，取下表末八项）做了七次相邻方法体对比。`CharacterPresentation.Start` 和 `UpdateCarryMotion` 各变 5 次，`CharacterPresentation.LateUpdate` 与 `GcrView.LateUpdate` 各变 4 次，`CharacterGrip.LateUpdate` 变 3 次。模块级计数与扩展约定见 [AGENTS.md](../AGENTS.md)。
- 审查开始时，主工程玩家编译缓存的运行时程序集与 MenuToon 一致，此包由 `staging/saki-menu-render/build.ps1` 导出。GCR 独立试玩包及 Saki-Aim 的 DLL、PDB 文档校验和分别与 `staging/GCR-M4A1-FirstPerson` 和 `.downloads/rig-validation/Nightfall` 的缓存和源码对应。其余包的完整可重建源码版本未知。

<details>
<summary>展开 22 个历史构建的运行时代码指纹</summary>

| 构建目录 | Nightfall.Runtime.dll SHA-256 |
| --- | --- |
| `Nightfall` | `e575c01f113abc2674fb350489704d3ab0b4574ab7d2e869705c6c76d778209a` |
| `Nightfall-v02` | `ba08101b381a480f14262d2abd7edbebe6e4b990f31f2840df9c6db83a03bfa6` |
| `Nightfall-v03` | `6d534c14b6541e5d8e34b9982a72288f57859133ad4289c91a35b0435686c924` |
| `Nightfall-v04` | `48d1a446acaa82bfc9a8be6211e406c9e2614f3ce36c31009270aeda85353c7a` |
| `Nightfall-CharacterRig` | `ba6f0347e3c7f46c5d43e07865570e485cdd9b9f92db93bad8f1ee476b7fe1f0` |
| `Nightfall-v06` | `cdcbb092b35d69e62d2d84aaffb1374909b2b306b46b8bdf603920181a081161` |
| `Nightfall-Saki-Local` | `83420f20e51761bb0bb60071ebeaeb1fa64e1acd233f258756f445f275d23548` |
| `Nightfall-v07` | `d37fc1d66e325f72f55d0ae1eb08746377ca974c5e0c4403be66dd8b04dbe835` |
| `Nightfall-v08` | `71fdcd98416bb064c7bd21c11281bc3abe99a2ad2b0b761d2b0506cba2dd238c` |
| `Nightfall-Saki-Perspective` | `3c51985799cb10b30fbb72424ac62a956b3ac1c1711e0bb1a39788f6ae8560a2` |
| `Nightfall-v09` | `71fdcd98416bb064c7bd21c11281bc3abe99a2ad2b0b761d2b0506cba2dd238c` |
| `Nightfall-v10` | `758d3fe7a69d049c73dc42b1fea3dd61867c7d0bdeeaa2838256dc4281c44e2f` |
| `Nightfall-Saki-Aim` | `6be9a19cbfa6dbd6883bbed97bf7f806c956573bfcd9ea217ad2314c075e4ef3` |
| `GCR-M4A1-FirstPerson` | `235407f5e103758b9bd19e2bc5c7bfedcc962c57f957fb4658f72fd1954dab89` |
| `Nightfall-Saki-M4A1` | `cf68ecb73817e8c96d018a441e61bf894e6a5a926ddc2a12a4a7aed3ce5c3c09` |
| `Nightfall-Saki-M4A1-GripFix` | `4ebf461ddb01b261224357d537d4588b1781bfbd89ccc63c25c24730b1c2f3ca` |
| `Nightfall-Saki-ArmedMotion` | `1f96a0de360baa1dca56f33f622526e031eab4e93701b702adc1606627eb6bef` |
| `Nightfall-Saki-FPView` | `71af07f50f7072f212cc113eda66ae25fd33b8b1094e9c53aec1cc9e24a3b77c` |
| `Nightfall-Saki-M4A1-FP` | `3de76855dd1e7e5142648a8e491ed8d640a701f4d179c16d03033433b3015953` |
| `Nightfall-Saki-M4A1-WristFix` | `55582c44c1d4007fb0bfbf4208e186779b7596187cb0316c276761aca5a02337` |
| `Nightfall-Saki-M4A1-SteadyCarry` | `201968642f810e1f529aa7286f50c813dd571022c0b47a8daa48c1c4812c8a8f` |
| `Nightfall-Saki-MenuToon` | `28fde3390e75e1b31319bd3a887c92d9b12bd374144df4af093da0ec52a4f796` |

</details>

以下章节记录当时的版本，历史路径用于识别构建。

## v06 — Old Port terminal, 2026-11-22

- Unity 6000.3.28f1 regenerated MainMenu, Hideout and TestMap. The port scene has a 120 × 144 m quay, eight freight containers and six searchable crates. The port regression checks the two container types and the removal of training props.
- Twenty EditMode tests and eight PlayMode gameplay tests passed. An additional temporary PlayMode capture rendered the menu, photo card, arrival view and terminal overview. The reviewed frames are in `docs/screenshots/v06-*.png`.
- The Windows x64 build completed at `Builds/Nightfall-v06/Nightfall.exe`. The startup smoke check initialized Direct3D 11, loaded managed assemblies and initialized physics. Interaction checks ran in Unity PlayMode.

## v04 — backpack and container search
- Windows build succeeded: Editor logged `NIGHTFALL_BUILD_READY v04 — backpack and sequential container search`; output `Builds/Nightfall-v04/Nightfall.exe` with companion data. An initial build hit the known Pipeline dynamic-assembly metadata error; explicitly calling `EditorUtility.RequestScriptReload()` and then invoking the compiled build menu resolved it. `command recompile` alone reports `up_to_date` when sources have not changed and does not force this reload.
- Final EditMode: 17 passed, 0 failed (`docs/v04-edit-tests.json`). Final PlayMode: 6 passed, 0 failed, 9.75 seconds (`docs/v04-play-tests.json`).
- Core inventory checks cover a 30-item / six-quality catalog, rotation and grid bounds, overlap rejection, atomic transfer, hidden-item transfer denial, exact reveal thresholds and carrying leftover time into the next item. The standalone PowerShell core test passed after a missing-implementation failure.
- Runtime test opens an actual scene container by raycast; checks immediate open before reveal, disabled movement/shooting, close/reopen pause continuity, invalid placement and cancellation retaining the item, R rotating without reload, transfer, and backpack retention after loading MainMenu.
- Independent review identified keyboard navigation reaching hidden menu buttons. Opening the inventory now deactivates the lower scene Canvas and clears EventSystem selection. Runtime regression selects the menu backpack button first, verifies it becomes inactive with no selected control, and verifies restoration on close. Reviewer confirmed the fix.
- Final native Game View captures inspected: `v04-empty-search.png` (no premature item names/footprints), `v04-partial-search.png` (2 of 5 revealed, timer/progress), `v04-backpack.png` (rotated 3×2 drill transferred and selected, 6/50 capacity, details). Background made opaque and capacity label height increased after visual inspection. Earlier `v04-container*.png` images are intermediate diagnostics, not the final UI.
- UI testing used the editor and simulated Input System R, not physical mouse drag in the standalone player. Item visuals are text and quality-color placeholders. Backpack persists only for the current process; map containers reset each visit. No disk save, stash transfer, stacking, weight or item use yet.

## v03 — anatomical grip correction
- User correctly identified that v02's grip remained anatomically wrong despite the previous visual review.
- Root cause: right/left wrist anchors occupied opposite sides of the rifle in its +Z muzzle coordinate frame. The mirrored finger order made the same cross product point toward the back of the right hand and the palm of the left hand; using it identically bent right fingers backward.
- Fixed right wrist on +X, left on -X, with side-aware palmar normals. Right middle/ring/little fingers flex around the grip; index reaches forward to the trigger area. Left palm faces upward under the fore-end. Forearm roll follows the palm to reduce wrist twisting.
- New GripAnatomyTests failed both sides on v02, then passed after correction. Final EditMode run: 12 passed, 0 failed, recorded in docs/v03-edit-tests.json.
- Final PlayMode regression: 5 passed, 0 failed (8.21s), recorded in docs/v03-play-tests.json.
- Front and FPS captures are v03-grip-front.png and v03-grip-fps.png. v02 screenshots and review are retained only as history; they do not validate v03.

## v02 — fitted hands, range, movement, lean and audio
- EditMode: 10 passed, 0 failed (movement priority, navigation, ammo/cadence/reload).
- Final PlayMode run: 5 passed, 0 failed, 7.75 seconds: two scene round trips, both-side lean wall limits, muzzle obstruction, actual keyboard reads plus CharacterController movement including diagonal speed, hit registration and pause gating. Audio and skinned-arm references are asserted.
- A first movement integration test failed because the editor released its cursor between test frames. The test now advances the production Update synchronously after queued keyboard state and cursor lock; all speed checks pass. This is not a substitute for physical-keyboard standalone testing.
- Menu close-up inspected: docs/screenshots/grip-fit.png. Right fingers wrap the grip, left hand meets the fore-end. FPS hip pose inspected: arms-fitted.png. ADS inspected: arms-ads.png, followed by a small 0.013m height correction to bring the front sight onto center.
- Independent review found no blocker and closed the prior open-palm pose issue.
- Full Ultimate Guns Pack FBX set imported; current actor remains Shino. First-person mesh retains arm triangles and positions shoulders/elbows separately from the menu pose.
- AR-15 clips (0.954s / 0.973s) and rifle reload (1.556s) confirmed loaded in Unity. Sources are CC0; waveform excerpts/format conversion documented. Perceived loudness and sound character still need user listening feedback.
- Q/E are hold-to-lean; F now returns from the map. Ctrl is slow movement; no footstep-audio stealth simulation yet.
- Limitations: static grip and simple whole-rig reload motion, no articulated magazine handling, physical bullets, penetration, inventory or loot. Gun mesh can still visually meet/clip very close cover; camera lean and shooting rays have obstruction checks.
- The original verification below describes v01 and is retained as history.

## Verified
- Unity 6000.3.28f1 installed; URP project created and opened with a working license.
- Runtime/editor scripts compile. Initial SceneView naming conflict fixed.
- Navigation PowerShell behavior test passed after observed failing stub.
- Unity test run: **5 passed, 0 failed** — four EditMode cases, one PlayMode test running two full menu/hideout/map round trips.
- PlayMode test covers duplicate load rejection, invalid scene rejection, pause/input enable state, viewpoint switching without teleport, and one player/Audio Listener per scene.
- Live Editor frame count advanced from 1 to 8489; subsequent status reported playerLoopTicking=true.
- Actual 1280×720 captures inspected for main menu, hideout overview, first-person room and test map; Chinese labels readable.
- Fixed character facing direction and gun orientation; static hand pose remains prototype quality.
- Fixed overlapping wall-base surfaces, added a ceiling visible in first person, and a directly visible return button in overview.
- Independent source review found no blocking issues; its missing overview return button finding was fixed and observed in the built player.
- Windows build completed: Editor logged NIGHTFALL_BUILD_READY. Output: Builds/Nightfall/Nightfall.exe plus companion files.
- Launched the executable (PID 46140 at test time), observed its menu, clicked 藏身处, observed progress screen and completed room load.

## Limitations
- Built-player UI testing stopped when user input was detected, leaving the game open for the user. Physical keyboard movement, focus recovery, and map exit E interaction have not all been manually exercised in the standalone player. Scene transitions/view/input state were tested in Editor PlayMode.
- The screenshot main-menu.png predates the last wrist-pose adjustment; the final executable was visually inspected separately.
- No combat, looting, inventory, persistence or final-quality character animation.
- Initial build through dynamic Pipeline eval failed because one PipelineEval assembly's GetName raised an illegal-byte-sequence error. Reloading assemblies and building through the compiled Nightfall/Build Windows Player menu succeeded. Use this menu for future builds.
- CLI recompile occasionally reports HTTP 400 during domain reload; readiness and compilation were subsequently checked. This was not a game runtime failure.
- Local repository is initialized on codex/first-prototype; Git author identity is not configured, so no commit was created.

## 2026-11-22 · 人形角色换装与动画

在 Unity 6000.3.28f1 中验证了 Shino GLB、CG-CA Gene 的 PMX 和 PMD，以及 Polygonal Mind 的 Crimsom Humanoid FBX。四个文件均复用了同一个控制器。准备后参考姿势高度均为 1.750 米；播放待机后的蒙皮高度为 1.690–1.707 米。逐模型检查了蹲姿髋部下降、脚踝高度、四向移动、蹲行、潜行和搜索时的手部位移，以及菜单与地图的实际 PlayMode 画面。

调试阶段跑通了四个文件的实际预制体和第一人称握持。临时样例移出 Assets，默认恢复为 Shino。含旧港码头并行修改的独立项目副本通过 20 项 EditMode 和 8 项 PlayMode 测试，Windows 独立构建成功，无窗口启动检查通过。构建位于 Builds/Nightfall-CharacterRig/Nightfall.exe。独立版的完整手动操作未另行重测。

原始验证记录在 .downloads/rig-complete-EditMode.xml、rig-complete-PlayMode.xml、rig-complete-Build.log、v05-rig2.log、v05-play3.log。

## 2026-11-29 · 旧港外林与装卸区

以原型 2 的 `c65352a` 为基准，在同一版本的 Unity 6000.3.28f1 中打开前后两份 TestMap 并按相同机位、视角和分辨率拍摄。[三组实景对照](screenshots/old-port-environment.jpg)

| 统计口径 | 细化前 | 细化后 |
| --- | ---: | ---: |
| 港外林带树木（不含东侧绿带的 9 棵） | 45 | 760 |
| 装卸区新增类别的独立陈设（整捆木材、钢管架、覆盖托盘、空托盘、作业车） | 0 | 86 |
| 进场时可搜索的固定容器 | 26 | 16 |

86 件陈设包括 24 捆木材、10 架钢管、24 件覆盖托盘、24 个空托盘、2 辆叉车和 2 辆牵引车。复核了出生点到出港门架的角色通道、两个转运仓的六个装卸门、货物搜索，以及守卫的巡逻、受击与遗物搜刮。

静音全量测试通过，EditMode 143/143，PlayMode 73/73。Windows 64 位版本使用工程构建入口生成，随包带有车辆的 MIT 许可。独立程序通过静音启动检查。

## 2026-11-29 · 脚步音色与跑步接地

在旧港用玩家控制器以 6 米/秒奔跑，测量两秒内实际位移及鞋底支撑点的世界坐标。原版与方块版祥子的正向、方块版的右移，以及原版的斜后退均在 30、60、120 FPS 下前进 12.00 米。各自的完整落脚次数在三档帧率下一致，支撑期最大滑动均小于 1 毫米。第一、第三人称切换后仍按同一实测步幅播放。

静音 PlayMode 按帧读取实际脚步音轨与相机位置。普通鞋步行和高跟鞋奔跑各触发四个不同片段，均在动画半周期落脚帧切换。默认角色在测试路段的镜头上下总行程约为步行 3.6 厘米、奔跑 4.4 厘米，停步后复位误差小于 1 毫米。全量测试通过，EditMode 143/143，PlayMode 76/76。

## 2026-11-29 · 旧港命中确认与短搜刮声

旧港 PlayMode 逐次射击守卫头、胸、臂和腿，验证原靶场的 X 标记出现、播放器绑定 RangeHit 并且未创建额外的撞击声源。对应伤害仍为 40、24、16 和 16。全量静音测试通过，EditMode 143/143，PlayMode 76/76。软包开合片段为 98 和 115 毫秒，硬箱开合为 54 和 83 毫秒，收物为 86 毫秒。

## 2026-11-29 · AI 爆头标记与脚步静音

旧港实射依次命中守卫头、胸、手臂和腿。头部显示四组平行双线，再次击中身体立即恢复单 X，两种命中均使用靶场原有提示音。实景截帧核对了准星四角的线条间距。玩家与守卫的脚步播放已关闭，步行与奔跑的镜头起伏及停步复位通过 PlayMode 检查。全量静音测试通过，EditMode 143/143，PlayMode 76/76。

## 2026-11-29 · 走跑镜头平滑

在旧港同一路段从静止步行，再切换奔跑，逐帧采样相机相对角色的位移。60 FPS 下，上下总行程由步行 35.77 毫米、奔跑 44.06 毫米降至 8.49 和 9.73 毫米，镜头摆动峰值速度由 0.274 和 0.570 米/秒降至 0.061 和 0.121 米/秒。30、60、120 FPS 的行程差均小于 0.1 毫米。松开移动键半秒后回到静止位置，误差小于 1 毫米。方块角色第一人称奔跑时枪身相对镜头的上下行程由 34 毫米降至 18 毫米，左右行程由 20 毫米降至 10 毫米。

## 2026-11-29 · 旧港容器模型替换

九处箱体使用五款 CC0 模型。旧港仍有 16 个固定可搜刮容器。全量静音测试通过，EditMode 143/143，PlayMode 78/78，包括从编号物资箱切换到巡逻兵遗物、专用箱物资归属及装卸门通行。[五款容器实景](screenshots/old-port-loot-crates.jpg)

## 2026-11-29 · 专用搜刮容器

旧港和靶场共用新的弹药箱与武器箱预制体。旧港南仓增加工作台工具箱，北仓改用捆扎板材的建材托盘。核对了四种模型的材质、着地、碰撞和可交互目标，并重烘南仓守卫导航。静音 EditMode 143/143、PlayMode 78/78。枪箱开口转向出生点后，追加的 6 项旧港、跨场景装备和武器箱搜刮测试均通过。[实景对照](screenshots/old-port-special-cargo.jpg)

## 2026-11-30 · 原型 3 开放式藏身处

14 × 13 米大厅内的供电、储物、休息和工作区共用连续地面。角色控制器可从储物区直穿到休息区，斜穿到工作区后返回入口。眼高射线覆盖原隔墙的位置。已核对 11 个设施位、3 件开局设施、俯视时完整地坪，以及第一人称外墙和屋顶的显隐。[大厅实景](screenshots/prototype-3-open-hideout.png)

Unity 6000.3.28f1 静音全量测试通过，EditMode 143/143、PlayMode 81/81。Windows 独立测试程序通过 4/4，覆盖开局设施、跨区视线与通行、视角切换，以及从主菜单往返藏身处与旧港。

## 2026-12-01 · 藏身处设施模型与白光 LED

在藏身处实际加载并切换 11 个设施的全部 33 个等级模型，逐一核对模型、材质依赖及空位的碰撞。所有设施升至 3 级后，角色可从储物区直穿休息区、斜穿工作区并返回入口。开局仍有床垫、普通柜子及照明三项设施。临时照明使用六组 5500 K 顶装 LED，向下投光，俯视时保留光照。[模型对照图及预览入口](prototype-3-hideout-checklist.md#功能区与设施位) · [满级陈设实景](screenshots/facility-tiers-hall.jpg)

Unity 6000.3.28f1 静音全量测试通过，EditMode 143/143、PlayMode 82/82。Windows 独立测试程序通过 5/5，覆盖等级切换、满级通行、开局外观、墙顶显隐与跨场景往返。

## 2026-12-01 · 藏身处寄存、改装、制造与分解

Unity 6000.3.28f1 静音全量测试通过，EditMode 157/157、PlayMode 87/87。Windows 独立测试程序通过 9/9 项藏身处验收。正式 Windows 试玩包构建完成，已静音启动并核对运行日志。

从大厅通道对准柜体或空位按 F，实际验证了寄存、冷柜建造及食品筛选、往返场景取回同一件物品、两种配件的装卸，以及从一部手机分解出 3 个电子零件再制造电路板。重复确认建造只扣一次材料。大厅的 12 个设施位、36 个等级模型及满级通行通过场景测试。[制造台](screenshots/hideout-station-assembly.png) · [分解台](screenshots/hideout-station-salvage.png) · [武器台](screenshots/hideout-station-modification.png)
