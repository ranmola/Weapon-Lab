# Task007-J 敌人生态、Boss与动画

## 接入与体验

主场景为 `Assets/Scenes/WeaponLab_006.unity`。Play 后从已验收主菜单点击开始，WASD 移动，自动攻击、移动拾取和商店 F 交互沿用现有入口。普通关30秒，Boss关60秒，战后5秒安全拾取。新敌人按首次关卡及配置权重投放，第5/10/15关使用三种新Boss。UI布局与商店规则保持已验收版本，Boss名称、阶段和头像改读对应新资源。

14个主体及共享子机、孵化舱的Prefab位于 `Assets/Prefabs/Run007J/`，配置位于 `Assets/Data/Enemies007J/`，15关候选池位于 `Assets/Data/Stages006/`。逐ID路径见 `ResourceMap.json`。

## 美术、动作与代码

- `Assets/Art/Task007J/` 保存原有14份部件源图和拆分后的独立PNG。`Sources.json`保存概念对应、内置imagegen提示和来源。每个Prefab的ActorAnimation引用实际部件，按刚体速度、技能预警/释放、真实受击及权威死亡驱动动作。物理根继续由EnemyChase控制，独立死亡载体沿用原数量预算与局身份清理。
- `EnemyDefinition.cs`、`StageConfig.cs`、`EnemySpawner.cs` 管理稳定ID、时期生命/奖励、普通与精英池、运金机、召唤和容量。空池走旧normal/fast兼容路径，已配置池的空引用、重复ID、零总权重和非有限权重明确拒绝。
- `EnemySkill.cs`、`EnemyDanger.cs`、`EnemyProjectile.cs` 接入射手、酸液、分裂、自爆、冲锋、闭甲扇射、工程师、磁场、运金撤离及三Boss阶段。预警、弹体、区域和生成绑定来源与Run/Phase身份，暂停遵循缩放时间，来源失能和退场撤销危险物。
- `EnemyHealth.cs` 在统一入口累计比例余量并返回实际扣血；闭甲减伤与P3过热易伤各应用一次。`PlayerMovement.cs` 合成区域最强减速与原伺服倍率。
- `ActorAnimation.cs`接入独立部件，沿用ActorVisual、CombatPresentation及ActorDeathVisual，GamePages更新阶段文字和头像。原007-I-R初始化作用域与单次Boss死亡信用继续使用。
- 编辑器装配与验证入口为 `Assets/Editor/Task007JSetup.cs`、`Task007JVerification.cs`。受控工具未作为常驻玩法组件接入场景。

三个Boss起测HP/金币分别为400/40、1000/60、2200/100。普通/快速时期HP为3/7/12与2/5/8，基础金币2/4。其它怪及关卡参数以SO和原提示词表为准，配置检查原文逐项列出。

## 实际验证与原始结果

配置/程序检查与动画观感、自然整局平衡分开验收。首轮集中Play实际123.182秒，推进32148帧、123.123缩放秒。测试从正常主菜单按钮开始，并通过实际程序WASD/F完成一次正式商店离店。后续仅补查已失败或缺少证据的路径。

| 原始文件 | 实际结果与覆盖 |
| --- | --- |
| `ConfigChecks.txt` | 37 PASS。16生命资源、15关配置、Missing Script0及候选池负例。 |
| `PlayInitialChecks.txt` | 首轮46 PASS / 2 FAIL。11种非Boss样本、分裂注册、一次自爆、闭甲实际扣血、工程师、磁场、运金撤离、三Boss与暂停清理。Boss5/15末次伤害来自真实自动武器子弹；Boss10末次命中和Loot断言失败，保留原文。 |
| `TargetedChecks.txt` | 10 PASS / 3 FAIL。正式购买、F离店维护、防重复、闭甲两次1点伤害累计、减速/击退/腐蚀与辅助伤害、Boss10末次真实碰撞通过。补贴断言误用3金币，Boss总掉落断言遗漏补贴。 |
| `FinalChecks.txt` | 10 PASS。重新读取当前SO，一级补贴实际为4金币，生成与真实Trigger拾取均通过。Boss10真实末次子弹击杀，回收计数/治疗一次，地面总值为Boss60加补贴4。新局清空进度通过。 |
| `MissingMoveInitialChecks.txt` | 2 FAIL。P2样本未获释放断言，随后玩家死亡导致下一次受控进入被正式死亡保护拒绝。 |
| `MissingMoveRetestChecks.txt` | 3 PASS / 1 FAIL。Boss5半血两段冲锋及真实接触扣血、返回菜单危险物清理通过；Boss15 P2释放断言仍失败。 |
| `Phase2FinalChecks.txt` | 3 PASS。最终P2定点片段实际phase2、释放通知10次，跨激光与轰击的释放路径完成；原生属性块重建夹具通过；推进3225帧、12.323缩放秒。 |

首轮和补查结果不能相加宣称全部PASS。`CorrectedAttempt1Checks.txt`、`CorrectedChecks.txt`、`FrozenFollowupChecks.txt`、`PausedAttemptChecks.txt`等保留了中间失败/冻结记录。

### 修复与证据边界

Play中脚本域重载使ActorAnimation的原生MaterialPropertyBlock失效，错误暂停造成后续画面冻结。已在ResetPose/ApplyPose加入惰性重建。`DomainReloadIssue.txt`记录原因，冻结样本不作为功能通过依据；新短会话只补查相关正式商店、维护、补贴、Boss信用及属性块路径。

技能释放计数与角色状态证据来自真实帧推进。Boss低HP、跳关、缩短CD、延长余时至240秒及低血自动回血均属于受控前置，用于在短会话内观察完整技能，不代表自然成长通关。末次子弹击杀、分裂和Trigger拾取属于实际运行物理链路；公共伤害接口用于阶段阈值和低HP准备。

## 动态材料

`Captures/Task007J/Enemies.gif`、`Boss5.gif`、`Boss10.gif`、`Boss15.gif`来自实际Game View采样，单角色/Boss JPG及 `Frames/` 保存原始运行画面。`FrameTimes.csv`和后续各组Frames/FrameTimes CSV记录帧号及游戏时钟。补充 `Boss15_Phase2.gif` 与 `Boss5_DoubleCharge.gif`，六个片段合计84.11秒，见ClipDurations.json。片段截取允许跳过空闲时段，未补画运行帧。后补P2、双冲锋按对应CSV区分，受控展示与人工键鼠体验不混称。逐角色PNG/部位/Prefab/行为来源对照见ArtMotionMap.json。

## 插件、工具与收尾

实际读取并应用Unity Technologies的unity-cli、sprite-editor，以及头像接线所需ui、ui-ugui。CLI/Pipeline缺项，采用既有Unity MCP的execute_code、refresh_unity、read_console、manage_editor。Sprite数据提供器不可用，使用独立PNG与TextureImporter编辑器API，没有修改.meta文本。位图制作与定点尝试使用内置imagegen，来源与提示保留。

自动审批曾拒绝按条件删除子Trigger的宽泛操作。逐项核对三个无接触伤害Prefab后，改为仅停用已确认无脚本的ContactDamage节点，实体碰撞保留。

最终编译完成、Console Error0。保留历史CS0618弃用警告。Protection.json包含339项基线，28项预期变化（006场景、12项共享脚本、15项关卡配置），其余311项一致。旧005、Run006原Prefab、Buff和商品资源未变。已退出Play，经编辑器API保存006，Preparing主菜单、HP10/10、Gold0、Buff0、商店关闭、场景无未保存修改。详见FinalState.json。无Git，本轮使用SHA256保护基线。

## 待人工验收

概念图造型一致性、部件接缝、动作幅度、预警易读性、躲避空间和自然键鼠手感仍需人工查看动态材料及试玩。所交付图像是运行美术的部件组装与程序连续动画，不能以引用存在或程序PASS代替美术验收。自然15关成长、概率/收益统计、高怪量压力、长期性能及跨窗口体验未在本轮重跑，当前生命、奖励和技能数值均为批准的起测配置。

### 可见差异与验证范围

Boss15腕肘接合仍可见小间隙，上身较概念图偏瘦；Boss10瓣片采用较对称的平面装配，立体深度较原图弱；运行色整体略浅。以上已观察差异保留给美术审核，未宣称概念符合度或人工动画观感通过。子机与舱体采用共享小型图和轻量动作。

本轮没有穷举所有墙角、满容量、暂停边界及29种Buff排列。已有专项结果按历史引用；本轮取了闭甲余量、控制/腐蚀/辅助伤害、正式离店维护/补贴和Boss回收代表路径。首轮Boss10击杀失败在隔离子机目标后通过，原自动索敌继续使用最近目标规则。补查P2最初样本发生真实玩家死亡，加入明确的低血治疗夹具后继续观察；随后发现激光/轰击漏发释放通知并修复，最终定点验证phase2与10次通知。未把这些前置当作自然玩法。

## 最终提交文件

- FinalReport.md、KeyChecks.txt（含原始失败及复测分节）。
- ConfigChecks.txt、PlayInitialChecks.txt、FinalChecks.txt、Phase2FinalChecks.txt及各中间检查原文。
- ResourceMap.json、ArtMotionMap.json、Protection.json、FinalState.json。
- Captures/Task007J下六份GIF、逐角色JPG和Frames原始采样；对应时间戳CSV位于Reports/Task007J。

完成本轮接入并提交技术与美术审核，不提前宣告人工验收通过。
