# Execution ledger — 2026-11-15-extraction-prototype

## 原型 2 · 装备、搜刮与移动

| 已接入 | 当前玩法 |
| --- | --- |
| 携带与切换 | 主长枪、副长枪、手枪和短刀四个槽。副长枪可在 AKMN 和 MCX SPEAR 间更换。每件武器各占 5×2 格，换槽、装入背包或跨场景时均保留该实例的弹匣。 |
| 搜索与装填 | 旧港和靶场出生点各有一只青绿色武器箱和一只弹药补给箱。武器箱内有五件武器和四盒基础弹。三种长枪弹族各有六级，手枪弹有一级，共 19 种。每盒初始 30 发，换弹完成后从随身格、胸挂、背包依次扣弹。 |
| 装甲与受击 | 以实际射出的弹级和命中前的护甲耐久结算。靶场靶板支持生命与护甲，玩家受击使用当前穿戴的护甲实例。 |
| 人物装备栏 | 显示四槽对应的武器名称与模型缩略图。从行动场景回到菜单后可查看最近配装。 |
| 第一人称瞄准 | MCX SPEAR 通过已装的全息瞄具中心取景；M4A1、AKMN 和手枪沿各自机械瞄具取景。开镜与退镜时手和枪共用持枪挂点。 |

胸挂、背包、护甲各三档已接入两种角色。旧港出港路牌下可搜刮阵亡巡逻兵，切回箱子时保留各自的搜索进度。原版与方块角色已完成第三人称平地直跑的支撑脚校准。玩家对穿戴外观与操作手感的验收仍待反馈。[分项清单](equipment-development-checklist.md) · [验证记录](verification.md)

## 2026-11-28 · 对照装备开发清单

开发基线为 `aa85846`，章节对应[装备、弹药与物资开发清单](equipment-development-checklist.md)。

| 章节 | 本轮开始时已实现 | 本轮交付与后续工作 |
| --- | --- | --- |
| 1、2　装备与穿戴 | 九件穿戴物、三槽挂点、实例耐久与收纳、原容器换装、地面卸下、跨场景保持 | 九件三维模型接入后复查两种角色的叠穿和动作遮挡，等待玩家验收 |
| 3　弹药与伤害 | 武器已有弹匣与换弹状态，穿戴护甲已有等级和耐久字段 | 两个弹族、分级库存扣弹、护甲与生命结算 |
| 4　拾取物 | 六只旧箱各五件，逐件揭示，另有穿戴装备箱 | 本轮新增 12 类共 24 件拾取物、补给箱与封存箱，限定产出独立于分类 |
| 5　携带与切换 | 已接入单把 M4A1 的持用、射击与换弹表现 | 四个携带槽、独立弹匣和收起／拿起交接 |
| 6　移动 | 已有步行、奔跑、静步和蹲行 | 本轮加入射击／瞄准退出奔跑与空格低跳，覆盖旧港输入、跳高和障碍碰撞 |
| 7　三栏背包 | 左栏装备、中栏实例格子、右栏场景容器已接入，已测拖放与换装回滚 | 敌军战利品与搜刮目标切换 |
| 8　联调 | 11 月 27 日记录为 66 项 EditMode、45 项 PlayMode 通过，Windows 启动通过 | 两种角色支撑脚滑动量测，以及含装填和受击的整条流程 |

## v04 inventory iteration
- User approved sequential quality reveal times: white/green/blue/purple/gold/red = 0.5/1/1.5/2.5/4/6 seconds. Six colors retained despite the original phrase “five qualities”.
- Added 5-column × 10-row backpack, 30-item catalog, six map crates, immediate F opening, Tab bag, R rotation, pointer pickup/drag placement, valid/invalid preview, atomic moves and cancellation.
- Closed containers retain reveal progress in the same map. Static session backpack persists across scenes; exits reset it. Containers refresh on map re-entry. No disk persistence in this iteration.
- Final regression: 17 EditMode + 6 PlayMode tests passed. Independent review's underlying-menu keyboard navigation issue fixed and covered. Final empty/partial/transferred-item screenshots inspected.
- Windows v04 build follows through the compiled menu; final build evidence is recorded in verification.md.

## Original prototype ledger

- Design approved by user; execute inline under existing authorization.
- Existing directory was empty but inherited a home-directory Git repository. Initialized independent local repository to keep all game work within this workspace; branch codex/first-prototype.
- Ruling: editor installs in the CLI default editor directory; no worktree needed for a newly created project with no prior code.
- Unity 6000.3.28f1 download complete (4,208,792,576 bytes); installer running.
- Asset candidate changed from Arch-Chan to Sendagaya Shino: actual CC0 VRM file available, official license and embedded usage flags verified. Kenney weapon selected from downloaded CC0 pack.
- Navigation core red: unknown scene incorrectly accepted by initial stub. Green: invalid scene rejection, duplicate gate, completion reset and subsequent scene cycle passed with tools/Test-Navigation.ps1.
- Scene/runtime scripts prepared in staging pending editor installation. Unity compilation and visual verification not yet performed.
- Ruling: integrated PauseMenu and return-zone UI into SceneView to keep prototype small; no independent combat/world-interaction subsystem needed yet.
- Implementation completed in Nightfall/Assets; staging retained as ignored temporary preparation data.
- Final Unity test run: 5 passed / 0 failed. Visual captures and independent code review completed; missing overview return button fixed.
- Ruling: static pose is sufficient for this flow-first prototype; precise finger grip and idle animation remain visual polish.
- Ruling: build through a compiled editor menu after domain reload, avoiding a confirmed PipelineEval assembly metadata exception. Windows build succeeded.
- Standalone exe launched and hideout entry verified. User activity detected; stopped UI input and left player open. Remaining manual checks documented in verification.md.
- Reviewer-deferred behavior: final pose visually checked in executable; standalone launch/hideout checked; physical movement/focus and map-return E remain manual verification limits; combat excluded by approved scope.
