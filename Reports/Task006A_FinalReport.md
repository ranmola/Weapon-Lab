# Weapon Lab 006-A 普通关卡流程与本局生命周期

## 环境与场景检查点

- Unity 6000.4.10f1，Weapon Lab 项目，Unity MCP 可用。开始时为已保存的 WeaponLab_005、编辑模式、编译完成，Console 无错误或警告。
- 先读取实际商店、玩家、敌人、武器、验证工具、DEVLOG 和 005-E 原始记录。当前没有 Git，采用实际 SHA256 保护资源。
- 通过 AssetDatabase.CopyAsset 复制已保存的 Assets/Scenes/WeaponLab_005.unity，创建 Assets/Scenes/WeaponLab_006.unity，并用 Unity 编辑器 API 接线。
- 执行前确认006及其配置目录不存在。Task006SceneSetup 遇到已有006或输出目录会拒绝覆盖。
- 004/005场景、既有Prefab、Buff和测试商品共27项前后哈希一致。新增15个关卡SO建立创建后基线，测试后内容一致。共42项证据见 Task006A_ResourceProtection.json。

## 新增及修改文件

| 文件/目录 | 职责 |
| --- | --- |
| Assets/Scripts/Stages/StageConfig.cs | 关卡编号、类型、时限、生成参数及静态校验 |
| Assets/Scripts/Stages/StageManager.cs | 阶段状态、局/阶段身份、计时、商店接续、失败、重开、暂停所有权 |
| Assets/Scripts/Stages/StageHUD.cs | 关卡/时间/状态、准备开始及失败重开入口 |
| Assets/Editor/Task006SceneSetup.cs | 通过编辑器API复制场景、创建15个SO和配置HUD/引用，拒绝覆盖已有输出 |
| Assets/Editor/Task006StageVerification.cs | 关卡专项，真实30秒、物理链路、受控边界、故障恢复和生命周期 |
| Assets/Data/Stages006/Stage01.asset 至 Stage15.asset | 15关静态配置 |
| Assets/Scenes/WeaponLab_006.unity | 独立的本轮开发场景 |
| Assets/Scripts/Shop/ShopManager.cs | 可选StageOwner、受管理会话、事务完成通知，保留005独立暂停模式 |
| Assets/Scripts/Shop/ShopUI.cs | 006继续按钮捕获会话身份，生命周期服从阶段控制 |
| Assets/Scripts/Enemies/EnemySpawner.cs | 按关初始化、停止、限定本生成器的清场与控制释放 |
| Assets/Scripts/Combat/EnemyHealth.cs | 无死亡通知、无经验掉落的退场接口 |
| Assets/Scripts/Combat/PlayerAutoWeapon.cs | 按发射者清理子弹、新局清理冷却 |
| Assets/Scripts/Combat/Projectile.cs | 只读Owner和立即停用碰撞/物理的退场方法 |
| Assets/Editor/Task005ERefreshVerification.cs | 可选报告路径，保持原无参数调用方式，保留历史输出 |
| Docs/DEVLOG.md、Reports/Task006A_*、Captures/Task006A/* | 开发记录、原始证据和画面 |

新增资源与脚本的.meta由Unity生成。PlayerHealth、CurrencyManager、BuffManager、移动及追踪算法、现有商品和Buff配置本轮未修改。ShopPreviewMenu代码沿用，通过ShopManager入口服从当前模式。

## StageConfig 与当前可达范围

- 15个SO按编号稳定关联。1–4、6–9、11–14为普通关30秒；5、10、15为Boss类型60秒。
- 每关暂使用检查到的生成值，最大35、初始间隔2秒、最小0.4秒、加速时长120秒、首次生成0.5秒，普通/快速权重4/1。距离和放置尝试等原生成器设置继续复用。
- 当前流程可正常进行第1至4普通关。在第4关商店请求进入第5关时，预检返回缺少Boss配置及运行支持的原因，保留商店会话、商品、资源和暂停。
- 第10、15关同样保留Boss/60秒规则并拒绝进入。当前未开发Boss战、最终胜利、正式难度曲线。
- 校验编号、Boss边界、有限正时限、生成上限、间隔、权重与延迟。查询目标关时拒绝重复编号和缺失配置。

## 状态与接口

状态流如下。

Preparing → Combat → Transition → Shop → Transition → 下一关Combat

玩家死亡进入Transition后到Failed，重开经Transition清理和重置后回到第1关Combat。

- State、RunId、PhaseId、StageNumber、RemainingSeconds、LastError、HasControl 提供只读状态。
- TryStartNewRun(expectedRunId, out reason) 用于准备开始及重开。成功新局产生新RunId，旧重开请求不能重复创建新局。
- TryContinue(expectedRunId, expectedPhaseId, session, out reason) 先预检下一关，再清场、关闭商店及开始下一关。
- CanStartStage(number, out config, out reason) 查询配置与当前可运行性。
- TryShowShop 仅重新显示当前合法商店，不提前开启商店。
- Changed 使用逐观察者异常隔离，通知中的Combat/Shop状态已完成组件、会话及时间配置。Transition通知表示战斗已停止且旧对象已退场。
- 战斗中使用本关开始后的单调时间差乘当前时间倍率，单帧增量受Time.maximumDeltaTime约束。仅Combat推进，商店/准备/失败不推进，余时限制为零。暂停后的下一关重新锚定时间。
- Update标记零时间，LateUpdate结算前再次确认死亡状态。死亡通知可在转换通知内到达，进入商店前再次检查存活，死亡优先。
- 本局和阶段采用独立Guid身份，商店继续沿用独立SessionId、OfferId和店铺报价版本。

## 唯一控制方与事务协调

- 006的ShopManager显式引用StageOwner。StageManager持有战斗组件启停与Time.timeScale控制，ShopManager只管理会话、商品、购买、刷新。
- 005的StageOwner为空，继续使用原商店暂停快照和编辑器菜单方式。005场景未重新保存。
- 商店公开BeginSession在006只允许重新显示当前商店。公开EndSession/TryEndSession在006请求StageManager继续，受下一关预检约束。
- 006继续按钮配置ShopInteraction，按下时捕获SessionId。即便新局又打开商店，旧按压也不能结束新会话。
- ResetManagedSession、BeginManagedSession、EndManagedSession为受管理内部入口，检查所有者身份。006直接调用商店的新局重置被拒绝。
- ShopManager新增TransactionCompleted，在购买/刷新全部通知完成、参与者解锁后发布。
- 交易通知中请求继续或重开会排队，重复请求拒绝。返回true且reason为queued表示已受理，调用方应读取随后状态确认完成。
- 队列处理时重新检查局、阶段、会话和下一关。重开优先于已排队的继续；禁用控制器的释放请求优先处理。
- 组件禁用发生在交易通知中时，保留控制到解锁后再释放。禁用受管理商店会进入可解释的失败暂停，不意外恢复战斗。
- 编辑器预览菜单在当前006商店重复打开保留同一会话，关闭进入合法下一关。在战斗状态，BeginSession拒绝提前打开商店。实际菜单调用证据见Task006A_ConsoleAndLifecycle.json。

## 清场、失败与新局

### 清场顺序与范围

1. 标记Transition并改变PhaseId。
2. 暂停时间，关闭移动、自动攻击和生成。
3. 只遍历当前EnemySpawner登记的实例，先SuppressReward，再RetireWithoutRewards。
4. 敌人立即标记无效，停止追踪、关闭碰撞和刚体模拟，不发Died，不掉经验。
5. 清理Owner为当前玩家的子弹，立即标记消耗、关闭碰撞及模拟，再Destroy。
6. 清空生成器列表、计时与本关累计，随后开店或开始下一关。

- 不使用全场景敌人清空。未登记的测试敌人、其他发射者的子弹保持。
- 延迟Destroy期间已失去伤害、奖励和占位能力，下一关可以安全生成。
- 结算前已到账金币保留，清场没有额外奖励或经验。
- BeginStage显式初始化计时、首刷倒计时、累计及阶段身份，依赖该接口恢复运行。旧场景没有Stage控制时继续使用原Start/Update/TrySpawn契约。

### 失败与重开

- PlayerHealth.Died订阅保持单份。玩家不被销毁，失败时停止计时和战斗、关闭商店并显示重开按钮。
- 新局先结束会话/清场，再重置商店记录、Buff、钱包、生命，恢复玩家初始位置/旋转及刚体速度，清理武器冷却，显式初始化第1关生成器。
- 最大HP牺牲跨关保留，新局由PlayerHealth.ResetForNewRun恢复。金币和Buff由各自接口重置。
- 可失败接口先预检，重置过程中逐项检查结果。异常进入停止战斗和商店的Failed状态，LastError给出原因，修复原因后可重试。
- 编辑器专用transitionProbe在商店、Buff、金币、生命重置后及战斗开始前注入故障。五处均验证安全失败和随后成功重试。
- 禁用或真实卸载006时释放持有的控制，恢复捕获的原组件启用状态及时间倍率。实际Play卸载后StageManager数量0、只剩临时退出场景、Time.timeScale=1。

## 场景实际操作

1. 打开Assets/Scenes/WeaponLab_006.unity。
2. 点击Play，准备界面显示“开始第1关”。
3. 点击开始，正常战斗30秒，存活后自动清场并打开双商店。
4. 两店可购买或独立刷新，结束本阶段请点击“继续下一关”。
5. 目前可推进至第4关商店，第5关缺少Boss运行支持会显示原因并保留商店。
6. 玩家生命归零后显示“本局失败/重新开始”，点击重开恢复第1关。

当前没有敌人接触伤害，正常试玩不会因敌人接触自动扣血。失败验收通过PlayerHealth.TakeDamage公共接口触发。未添加作弊按键或常驻测试余额。

## 测试结果与原始报告

| 分类 | 场景/方式 | 通过数 | 报告 |
| --- | --- | --- | --- |
| 关卡专项 | 006 Play，含真实时间、接口、受控边界、UI事件与物理 | 52 | Task006A_StageResults.txt |
| 补充死亡与旧继续交互 | 006 Play，公共生命方法、受控倒计时和EventSystem | 4 | Task006A_InterfaceEdges.txt |
| 刷新回归 | 005 Play | 78 | Task006A_RefreshRegression.txt |
| 商店购买回归 | 005 Play | 70 | Task006A_ShopRegression.txt |
| Buff回归 | 005 Play | 62 | Task006A_BuffRegression.txt |
| 金币回归 | 005 Play | 26 | Task006A_CurrencyRegression.txt |
| 战斗/移动回归 | 005 Play，受控输入与真实物理 | 43 | Task006A_CombatRegression.txt |
| 旧经验成长回归 | 004 Play，含真实经验Trigger及升级UI事件 | 25 | Task006A_Legacy004.txt |
| 生命接口/HUD | 005 Play，公共方法调用 | 14 | Task006A_UnityHealth.txt |
| 独立生命逻辑 | .NET替身 | 20 | Task006A_StandaloneHealth.txt |

### 真实时间与物理

- 最终真实30秒运行测得30.036秒，剩余时间归零后进入第1关商店。
- 第1关初始编号、30秒、移动/武器/生成器启用及默认资源已验证。
- 为隔离指定目标的物理断言，首2.2秒暂时停止后续自动生成，保留自动武器和正常计时，之后恢复默认生成。首目标为实际生成器实例，真实子弹命中后入账。
- 商店购买组通过现有商品资源配置受控候选，并补足测试金币至100，以便独立验证两店支付。测试币未保存到场景。
- 完整链路包含第1关真实子弹击杀和金币到账、真实30秒结束、清场和开店、独立刷新与金币/最大HP购买、UI继续第2关、强化子弹真实命中击杀及Gold HUD同步。
- 受控目标临时固定位置以重复验证命中，未将其作为人工战斗试玩。
- 第2关起的多数组合边界以反射设置运行时剩余时间并调用实际Update/LateUpdate执行，报告明确标记CONTROLLED。正式SO始终保持普通30秒/Boss60秒。

### 其余重点

- 跨关保存金币、当前/最大HP、牺牲和Buff，新商店阶段免费机会重置，同阶段隐藏/显示保留刷新身份及次数。
- 重复继续、迟到阶段请求、旧会话/商品/报价和旧重开身份拒绝。
- 清场立即失效碰撞/刚体/伤害，零额外死亡通知、金币及经验；随后确认延迟销毁完成，非本局测试对象保留。
- 战斗及商店内死亡均仅一次失败。倒计时零与死亡同帧，以及Transition观察者中死亡，均未打开残留商店。
- 战斗、商店、购买通知及刷新通知中的新局重置通过。刷新通知中继续以及控制器禁用安全延迟。
- 实际购买了一次性商品后重开，记录清空。位置/速度、资源、武器及生成计时恢复初始。
- 下一关非法配置和第5关Boss边界拒绝，保留原商店和资源。
- 禁用/重新启用保持订阅单份。非默认0.4倍率及原禁用组件快照恢复通过。
- EventSystem验证实际开始、继续、重开按钮和旧继续按下后替换局/会话再抬起。未进行真实人工鼠标操作。

## 修复、Console与资源

- 首轮保存在Task006A_StageResults_Attempt1.txt，指定目标2.2秒击杀断言失败。后续生成仍在进行，测试改为先隔离后续生成，再恢复默认生成，最终通过。
- Attempt2/Attempt3保留了计时迭代结果。Unity帧时间基点在MCP帧中启动时出现约0.3秒偏差，最终改用启动后的单调时间差乘倍率并限制单帧增量，最终测得30.036秒。
- 005刷新回归故意注入5次通知异常，商店回归另3次，分别保存到Task006A_RefreshExpectedNotifications.txt和Task006A_ShopExpectedNotifications.txt。Console合并展示查询记录6条，均为这两类预期异常。
- 最终006常规运行、界面和补充边界Console为0错误/0警告，项目编译成功。预期异常与最终正常Console分别保存。
- 最终006 Missing Script=0、损坏序列化引用=0，目录合法，配置15个，StageOwner正确。
- 退出Play后保存006，Gold0、HP10/10、牺牲0、Buff0、商店关闭、空会话、敌人和子弹0、Stage准备态。编辑模式时间倍率1，进入Play后由StageManager进入准备暂停。
- 42项资源实际前后SHA256全部一致，004/005检查点及原资源保持。历史报告均保留。
- 截图Preparing.png、Failure.png、ManagedShop.png位于Captures/Task006A，实际1100×619画面已核对。
- Console、实际卸载、预览菜单、最终状态证据见Task006A_ConsoleAndLifecycle.json。

## MCP操作与待验收项

- 实际使用custom-tools与editor/state资源、manage_scene、refresh_unity、read_console、execute_code、manage_editor、manage_camera。
- execute_code通过Unity编辑器API复制/配置/保存场景和SO、调用正式接口及验证工具、执行菜单与实际场景卸载。Scene/Prefab未进行文本替换。
- 人工键鼠试玩、多窗口比例、跨平台字体/交互及长期运行尚待验收。
- 真实接触伤害、Boss配置/行为/限时结果及最终胜利留给后续任务。
- 正式关卡难度、商品归属、经济价格和特殊血量Buff仍待设计确认，现有测试商品与参数沿用。
- 本轮完成后停止，等待技术负责人审核。
