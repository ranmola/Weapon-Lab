# Weapon Lab 006-B 接触伤害与死亡闭环

最终记录日期为2026-11-08。

## 环境与资源

- Unity 6000.4.10f1，Weapon Lab项目，Unity MCP可用。开始时WeaponLab_006已保存，编辑模式，编译完成，Console无错误或警告。
- 读取实际Stage、敌人、玩家、武器、商店、验证工具、DEVLOG及006-A原始报告后执行。当前无Git，采用实际SHA256保护。
- 继续使用Assets/Scenes/WeaponLab_006.unity。通过Unity编辑器API复制Run005敌人到独立Run006资源，并为006生成器配置StageOwner及新Prefab引用。
- 42项既有资源包括004/005场景、原Prefab、Buff、测试商品和15个关卡配置，前后SHA256全部一致。2个新Run006 Prefab建立配置后基线，测试后也一致。共44项实际值见Task006B_ResourceProtection.json。
- 普通30秒、Boss60秒及现有测试经济配置沿用。当前普通关1–4可运行，Boss边界仍通过预检拒绝。

## 文件清单

| 文件 | 新增/修改及职责 |
| --- | --- |
| Assets/Scripts/Enemies/EnemyContactDamage.cs | 新增独立接触伤害组件、显式初始化、Trigger判定与身份保护 |
| Assets/Scripts/Enemies/EnemySpawner.cs | 增加StageOwner引用，生成时初始化伤害区域 |
| Assets/Scripts/Stages/StageManager.cs | 继续转换死亡终检、BeginBattle保护、当前战斗身份校验 |
| Assets/Scripts/Combat/EnemyHealth.cs | 正常死亡立即关闭子物体传感器碰撞 |
| Assets/Scripts/Combat/Projectile.cs | 忽略伤害传感器，保持命中/穿透名额 |
| Assets/Scripts/Combat/PlayerAutoWeapon.cs | 索敌查询过滤伤害传感器，继续使用实体中心和生命状态 |
| Assets/Prefabs/Run006/NormalEnemy006.prefab | 独立普通敌人、伤害子物体 |
| Assets/Prefabs/Run006/FastEnemy006.prefab | 独立快速敌人、伤害子物体 |
| Assets/Scenes/WeaponLab_006.unity | 006生成器接入Run006与StageOwner |
| Assets/Editor/Task006ContactSetup.cs | 复制和配置新资源的编辑器API工具，已有输出时拒绝覆盖 |
| Assets/Editor/Task006ContactVerification.cs | 接触、死亡、身份、继续转换及自然生存联合验证 |
| Assets/Editor/Task006SensorWeaponVerification.cs | 传感器启用下的散射/穿透/伤害真实物理验证 |
| Assets/Editor/Task006StageVerification.cs | 可选新报告路径及明确的无接触伤害回归夹具，结束恢复006引用 |
| Docs/DEVLOG.md、Reports/Task006B_* | 开发记录及本轮原始证据 |
| Captures/Task006B/RealContactFailure.png | 真实接触死亡后的1100×619 Game View |

新增.meta由Unity导入生成。EnemyChase、PlayerHealth、PlayerMovement、EnemyKillReward、商店支付代码和静态关卡/商品/Buff数据本轮未修改。

## 继续转换死亡修复

先在旧实现真实复现了以下结果。

| 返回与即时状态 | 修复前 | 修复后 |
| --- | --- | --- |
| TryContinue返回 | true | false |
| 即时状态 | Combat | Failed |
| 即时关卡 | 2 | 1 |
| 玩家死亡 | true | true |
| 下一关Combat通知 | 1 | 0 |
| Failed通知 | 0 | 1 |
| 生成器运行 | true | false |

- 修复前Transition观察者通过PlayerHealth.TakeDamage触发死亡，BeginBattle随后清除了待处理死亡并启动下一关。
- TryContinue现在在EnterTransition和商店结束通知完成后，紧邻BeginBattle前检查IsDead及deathPending，失败时进入一次Failed并返回原因。
- BeginBattle增加死亡保护，保持待处理死亡。新局恢复生命后单独清除上一生命的死亡标记。
- 普通关结束也检查待处理死亡。倒计时结束的死亡优先及新局重置回归继续通过。
- 同时验证Transition通知和商店关闭通知中死亡，两者均阻止下一关启动。
- 原始对比保存在Task006B_ContinueDeath_BeforeFix.json和Task006B_ContinueDeath_AfterFix.json。

## 伤害区域与配置

| 参数 | 普通006 | 快速006 |
| --- | --- | --- |
| 最大生命 | 3 | 2 |
| 移动速度 | 1.6 | 2.5 |
| 金币奖励 | 2 | 4 |
| 接触伤害 | 1 | 1 |
| 停距 | 0.95 | 0.95 |
| XY缩放 | 0.85 | 0.85 |
| 实体Box本地尺寸 | 0.7 × 0.7 | 0.7 × 0.7 |
| 子Circle本地半径 | 0.8 | 0.8 |
| 子Circle世界半径 | 0.68 | 0.68 |
| 经验引用 | 空 | 空 |

- 接触伤害1为测试参数，PlayerHealth的无敌时间继续为0.75秒。
- 玩家世界Box尺寸0.8×0.8，半宽0.4。轴向接触阈值为0.68+0.4=1.08，大于0.95停距，留有0.13重叠余量。
- 对角接触阈值约0.68+0.4√2=1.246，同样覆盖停距。原停距保持0.95，实际轴向和对角追近均已触发。
- 原敌人实体继续忽略玩家实体碰撞，子Trigger独立检测玩家。层均沿用Default 0。
- 两个新Prefab的Rigidbody2D设为NeverSleep，保证停稳后的持续Trigger Stay仍能驱动再次受伤。
- 伤害子物体不提供实体推挤，生成位置检查继续忽略Trigger。原Prefab未改变。
- 实际配置证据保存在Task006B_ConsoleAndFinalState.json。

## 初始化、身份与生命周期

- EnemySpawner使用明确的玩家Transform、StageOwner、RunId和当前StageToken初始化每个新EnemyContactDamage。
- 初始化检查同场景、指定玩家与控制器、有效Combat身份、正伤害及Trigger配置。已绑定实例拒绝再次绑定。
- Start发现初始化缺失时明确记录一次配置Error并禁用组件与传感器。生成器初始化失败也退场该实例。
- OnTriggerEnter2D和OnTriggerStay2D统一提交TakeDamage，所有敌人和玩家碰撞体共同使用PlayerHealth的全局无敌窗口。
- 通过other.GetComponentInParent<PlayerHealth>()与显式绑定玩家比较，不按名称、Tag或速度推断目标。
- 每次回调检查组件/传感器启用、敌人存活、玩家启用和存活、Stage控制权、非转换中、Combat、正时间倍率以及局/阶段身份。
- Preparing、Transition、Shop、Failed及暂停均拒绝伤害。旧阶段、旧局和退场实例的回调失效。
- Disable关闭传感器，Enable保留实例身份。死亡后的传感器无法靠启停恢复伤害资格。
- 致死TakeDamage可能同步触发Stage清场，伤害方法在该调用后直接结束。
- 正常死亡和无奖励退场立即关闭子碰撞体，旧对象在延迟销毁期间失去伤害能力。

## 子弹、索敌与商店兼容

- Projectile先识别EnemyContactDamage传感器并跳过该区域，保留飞行、逐敌命中集合及穿透次数。
- 实体Box仍按EnemyChase/EnemyHealth处理伤害，命中同一敌人一次，多余名额用于不同敌人。
- PlayerAutoWeapon范围查询过滤传感器，保留实体中心距离及有效生命检查。
- 在真实Run006传感器启用时验证了传感器擦边不伤害、穿过传感器再命中实体、三级额外穿透最多四个敌人、物理重入不重复扣血和三发±15/0度散射。
- 玩家支付和伤害继续分离。商店阶段由StageManager暂停并清场，旧接触回调不能扣血，当前/最大HP购买及刷新通过原支付接口。
- 清场保持无金币/经验/死亡奖励，新局清空资源与身份，旧碰撞和商店请求失效。

## 实际测试

| 类别 | 场景/方法 | 通过 | 原始报告 |
| --- | --- | --- | --- |
| 接触专项 | 006 Play，真实Trigger、接口、受控回调、UI事件和联合生存 | 37 | Task006B_ContactResults.txt |
| 传感器武器专项 | 006 Play，实际Physics2D.Simulate与BuffManager/武器 | 7 | Task006B_SensorWeaponResults.txt |
| 状态授权补充 | 006 Play，受控状态与真实组件回调 | 6 | Task006B_GuardStates.txt |
| 原关卡回归 | 006 Play，明确隔离接触伤害 | 52 | Task006B_StageRegression.txt |
| 刷新回归 | 005 Play | 78 | Task006B_RefreshRegression.txt |
| 商店回归 | 005 Play | 70 | Task006B_ShopRegression.txt |
| Buff回归 | 005 Play | 62 | Task006B_BuffRegression.txt |
| 金币回归 | 005 Play | 26 | Task006B_CurrencyRegression.txt |
| 战斗/玩家回归 | 005 Play，含实际物理和受控输入 | 43 | Task006B_CombatRegression.txt |
| 旧成长回归 | 004 Play，含真实经验Trigger和升级UI | 25 | Task006B_Legacy004.txt |
| 生命接口/HUD | 005 Play，公共方法调用 | 14 | Task006B_UnityHealth.txt |
| 独立生命逻辑 | .NET替身 | 20 | Task006B_StandaloneHealth.txt |

### 真实Trigger与死亡链路

- 普通轴向首伤约1.208游戏秒，普通对角约1.878；快速轴向约0.783，快速对角约1.203。目标来自实际006生成器，保留正常追踪速度。
- 初次接触10→9，持续接触在0.75秒内不重复扣血，期限结束后再次扣血。
- 实际离开停止伤害，重新进入遵守剩余无敌。两敌人与两玩家碰撞体共享一个窗口。
- 单目标死亡链路临时隔离自动射击及额外生成，保留实际追踪和物理推进。
- 记录到真实接触HP序列9、8、7、6、5、4、3、2、1、0，HUD每次同步，Failed通知一次，清场后Gold0，UI重开恢复默认新局。
- 最终另开干净Play会话重复真实追踪死亡，得到Failed、HP0/10、存活敌人0、Gold0且Console0错误/警告，截图已保存。
- 这些结果来自Trigger和物理推进，死亡边界及状态授权的手动回调另行分类。

### 伤害启用的自然30秒联合验收

- 恢复实际15关配置、Run006伤害、默认生成和自动射击。使用刚体速度5沿竞技场路线受控移动，玩家移动脚本临时停用以避免覆盖夹具速度。
- 无治疗或作弊无敌参与该30秒生存。实测30.011秒，以HP6进入第1关商店，期间4次伤害、Gold32，活敌传感器保持启用。
- 随后用现有测试商品验证刷新、金币和当前HP购买，并检查支付不改无敌截止时间。测试代码具有低资源时补足的兜底，本次HP6/Gold32满足阈值，未触发兜底。
- 继续第2关后，实际新生成敌人携带当前身份并造成下一次真实接触伤害。
- 关卡时限始终为正式保留的30秒，Boss配置60秒。

### 受控检查与夹具范围

- 旧关卡工具增加明确的Run005无接触伤害夹具，复跑52项和真实30秒，实测30.036秒，结束恢复Run006引用。
- 接触专项的普通/快速选择使用临时StageConfig克隆权重，不修改关卡SO。
- 迟到身份测试刻意从登记列表移除一个活敌夹具，使其在阶段/局切换后继续存活，真实Trigger及手动回调均不能伤害新身份，随后清理。
- 传感器武器专项使用固定目标及运行时20HP夹具，以实际2D求解器验证6点伤害和逐敌命中，结束恢复Physics2D模拟模式。
- 状态补充通过受控设置状态、调用真实组件回调分别验证准备、转换、商店、失败和零倍率拒绝，同时验证同一有效绑定在Combat能扣血。
- EventSystem按钮事件验证重开，属于UI事件测试。人工键鼠、不同窗口及跨平台试玩尚待验收。

## 异常记录与Console

- Task006B_ContactResults_Attempt1.txt保留首轮结果。缺失初始化夹具按预期记录Error后，Unity自动进入Error Pause，后续死亡和计时未推进。
- 验证工具现在在记录该预期Error后恢复编辑器运行，并加强重开前必须已经失败的断言。没有更改Error Pause偏好。
- 最终接触专项37项通过，预期初始化Error共1次，计数在Task006B_ContactExpectedErrors.txt。
- 刷新/商店回归另有5次/3次预期通知异常，分别保存Task006B_RefreshExpectedNotifications.txt、Task006B_ShopExpectedNotifications.txt。Console查询为6条合并展示记录。
- 最终干净Play真实接触死亡时Console0错误/0警告。
- 退出Play后出现一条MCP-FOR-UNITY WebSocket未初始化重载警告。记录该条消息后，MCP查询继续成功，Console清空后复查0条。该阶段和正常运行证据分开存入Task006B_ConsoleAndFinalState.json。
- 项目脚本编译成功，未出现本轮新增编译错误。

## 最终状态与人工操作

- 退出Play，006已保存且isDirty=false。场景及两个新Prefab的Missing Script=0、损坏引用=0。
- 准备态、Gold0、HP10/10、牺牲0、Buff全0、默认武器0.6秒/伤害1/范围7/单发/零额外穿透，商店关闭，敌人/子弹0。
- 生成器正确引用Run006与当前StageManager。编辑模式三个战斗组件启用、倍率1，进入Play后由StageManager进入准备暂停。
- 人工验收可打开006、Play、点击“开始第1关”，使用WASD接近敌人观察HP。为稳定复现连续死亡，可在本次Play中临时关闭Player上的PlayerAutoWeapon，停留等待真实敌人追近。
- HP归零后点击“重新开始”，应回到第1关10/10、Gold0和默认武器。重开会重新启用武器。
- 人工鼠标/键盘、多窗口比例、长期运行和跨平台尚待验收。Boss、正式伤害/难度/经济及新Buff留待后续。

## 实际MCP操作

- 使用custom-tools和editor/state资源确认能力、项目、编译、Play Mode与Pause状态。
- manage_scene查询及切换004/005/006，manage_editor进入和退出Play。
- execute_code通过PrefabUtility/AssetDatabase/EditorSceneManager复制配置Prefab、接线并保存006，执行正式方法、验证工具及受控回调，读取组件与引用。
- refresh_unity请求编译，完成后读取Console再操作新组件。
- read_console读取编译、预期异常、常规运行和重载消息，记录后清空并复查。
- manage_camera捕获实际Game View。
- Scene及Prefab全部通过Unity API操作。SHA256和源码/日志/报告使用文件工具处理。
- 本轮完成后停止，等待技术负责人审核。
