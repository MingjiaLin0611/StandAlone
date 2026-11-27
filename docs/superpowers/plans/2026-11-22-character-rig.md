# 可替换人形角色实施计划

依据 2026-11-22-character-rig-design.md。使用 Unity 6000.3.28f1，在当前原型内实现编辑器换角。所选模型作为 Resources 中的角色配置加载；玩家根节点继续拥有交互、物理和相机。

- [x] 在 Editor/CharacterSetup.cs 生成或复用 Humanoid Avatar，预览并保存角色配置。验证默认 Shino、已绑 Avatar、缺骨模型和重复选择。
- [x] 在 Editor/CharacterAnimations.cs 创建共用 AnimatorController 与人形动作片段。通过速度、方向、蹲姿、静步、搜索参数驱动；测试七种动作和手臂覆盖层。
- [x] 接入 MMD 编辑器导入，在本工程验证 PMX、PMD 样例，再走相同角色配置入口。记录实际测试范围。
- [x] 在 FirstPersonMotor、FirstPersonLean 和角色显示组件接入实际速度、蹲姿净空和搜箱状态；菜单、第一人称、藏身处总览统一读角色设置。验证搜索暂停、原地站起与低顶挡住起身。
- [x] 执行 Unity 编辑和游玩测试，生成可运行 Windows 版本，记录资产来源、操作和实测结果。

