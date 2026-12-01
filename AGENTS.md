# StandAlone 工程约定

## 本地资料空间

旧港原型的资源索引约定放在 [ArtSource/Prototype2/OldPort/README.md](ArtSource/Prototype2/OldPort/README.md)。开发旧港内容前优先阅读该索引。材质、模型和音效先查[资源引用清单](ArtSource/Prototype2/OldPort/old-port-asset-references.md)。完整归档另含[守卫 AI 设计](ArtSource/Prototype2/OldPort/prototype-2-guard-ai.md)和[材质对照图](ArtSource/Prototype2/OldPort/old-port-materials.jpg)，恢复后用于核对行为和选色。按资源编号、来源、许可和包内路径核实实际文件。资料包按本机保留。当前 worktree 缺少资料目录时，用 `git worktree list` 定位主工作副本，先读其中的同名路径。在新机器上将 `old-port-local-resources.zip` 的内容恢复到该目录。工程已经采用的素材另见[素材来源](docs/asset-sources.md)和[物品目录](docs/item-catalog.md)。

## 整体设计

StandAlone 是 Windows 单机搜打撤原型。用 Unity 6000.3.28f1 打开 `StandAlone/`。运行时代码位于 `Assets/Scripts/`，由 `Nightfall.Runtime.asmdef` 编译。保留单进程和现有场景组件，按数据的归属与生命周期划分职责。

| 职责 | 设计与入口 |
| --- | --- |
| 场景流程 | `SceneCatalog` 统一登记目的地、启动顺序和构建清单。`NavigationState` 管理加载互斥，`SceneFlow` 执行切换。 |
| 玩法规则 | 移动速度、装备状态、物品归属和搜索进度由纯 C# 类型管理。玩家库存和藏身处仓库通过 InventorySnapshot 持久化。旧港撤离时提交，地图容器和搜索进度属于当前场景。 |
| 输入与界面 | `FirstPersonMotor`、`PlayerWeapon`、`LootInteraction` 把输入转为玩法操作。背包窗口和拖动预览共用物品放置规则。 |
| 角色呈现 | `CharacterPresentation` 调度画面更新，`CharacterMeshView` 选择网格。动作采样、握持求解、手臂蒙皮按现有执行顺序运行。玩法坐标独立于镜头和持物偏移。 |
| 内容与装配 | 模型、音效、配置与场景存放在 `Assets/`。`Assets/Editor/` 负责导入和装配。重建场景会覆盖手工修改，需长期保留的参数应写入预制体或生成配方。 |

## 推荐设计模式

- **适配器**：每套导入装备实现 `EquipmentView`，封装节点名、动作和取景方式，由 `PlayerWeapon.equipmentView` 绑定。角色通过 `IEquipmentFraming` 读取取景状态。
- **显式状态机**：当新增动作具有互斥阶段时，在拥有该状态的规则类中定义进入、完成和取消条件。用 EditMode 测试合法切换及重复输入。
- **模型与视图分离**：库存模型决定归属和放置资格，窗口读取结果并显示预览。新增输入方式时复用同一套规则。
- **数据驱动配置**：物品定义和稳定 ID 集中在 `ItemCatalog`，角色资源通过 `CharacterProfile` 绑定。修改序列化字段时保留脚本 GUID，并用 `FormerlySerializedAs` 兼容旧字段名。

## 技能与 Unity 官方资料

引擎 API 使用 6000.3 文档。包文档按[项目依赖清单](StandAlone/Packages/manifest.json)的主、次版本选择。

| 任务 | 可用技能 | 官方资料 |
| --- | --- | --- |
| 移动、碰撞与输入 | `fix-3d-physics-collisions`、`unity-input-system` | [CharacterController.Move](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/CharacterController.Move.html) · [Input System 1.20](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/index.html) |
| 动画与角色呈现 | `unity-animation` | [Blend Trees](https://docs.unity3d.com/6000.3/Documentation/Manual/class-BlendTree.html) · [脚本执行顺序](https://docs.unity3d.com/6000.3/Documentation/Manual/ExecutionOrder.html) |
| 菜单与背包 | `create-ui` 用于 uGUI，`imagegen` 用于图标和界面草案 | [Unity UI 2.0](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/index.html) |
| 测试与构建 | `unity-cli`、`unity-build-pipeline` | [Unity Test Framework 1.6](https://docs.unity3d.com/Packages/com.unity.test-framework@1.6/manual/index.html) |

按任务查找其他技能或设计模式示例。[Unity 官方技能库](https://github.com/Unity-Technologies/skills) · [Unity Learn 设计模式课程](https://learn.unity.com/course/design-patterns)

## 分支与验证

- 每个原型使用独立的集成分支。新原型开始时，从最新的 `main` 创建对应的原型分支。当前原型 2 的集成分支是 `codex/prototype-2`。
- 每轮开发先同步对应的远端原型分支，再以它为基准创建新的功能分支。并行开发时，每个 worktree 都从同一原型分支切出自己的功能分支。例如原型 2 可运行 `git fetch origin`，再运行 `git switch --no-track -c codex/proto2-inventory-sort origin/codex/prototype-2`。
- 每个功能分支每轮只做 1–2 个功能或修复。相关测试通过后，先推送功能分支，再将它合并到对应的原型分支。如果原型分支已有其他改动，需对合并结果重新验证。最后显式推送原型分支，例如 `git push origin codex/prototype-2`。
- 只有对应原型的全部开发完成并通过整体验证后，才将原型分支合并到 `main` 并推送 `main`。原型开发期间，单轮交付的合并与推送目标始终是对应的原型分支。
- 纯规则用 EditMode 测试，输入、动画和场景交互用 PlayMode 测试。跨模块修改运行两套完整测试。自动测试、截图和独立程序冒烟时设置 `NIGHTFALL_MUTE_AUDIO=1` 并传入 `-nosound`。
- Windows 出包使用 **StandAlone → Build Windows Player**。交付整个 `Builds/StandAlone-Windows/` 目录。试玩说明见 [README](README.md)，历史结果见[验证记录](docs/verification.md)。
