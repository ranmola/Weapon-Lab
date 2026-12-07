# Weapon Lab 006-D 执行报告

## 环境、保护与文件

2026-11-08，Unity6000.4.10f1，MCP可用，开始时006处于已保存编辑模式，未运行、编译完成。当前无Git。

本轮修改以下文件。
- StageManager.cs新增Victory、15关预检、结果转换、奖励结算锁和旧信用身份包装。准备态编号也保持1。
- CurrencyManager.cs统一增加余额容量校验，新增内部AddDeferredReward，使用现有逐观察者隔离通知。
- EnemyKillReward.cs的延期信用使用该接口，保留一次性授予标记。
- StageHUD.cs从当前Boss实例读取名称，展示最终胜利和“再来一局”，继续绑定RunId快照。
- 新增Assets/Prefabs/Run006/Boss10.prefab、Boss15.prefab及.meta，配置Stage10.asset、Stage15.asset。
- 新增Assets/Editor/Task006DVerification.cs，包含技术串联及真实配置尝试。
- Task006StageVerification、Task006CBossVerification的10/15不支持检查改为临时缺失Boss配置负例，结束恢复正式引用。

预期资源改动为Stage10/15配置及两个新Prefab。45项既有资源比较仅Stage10/15发生预期变化，其余43项一致，证据在Task006D_BeforeHashes.json、Task006D_Protection.json。新Prefab哈希单列Task006D_NewBossHashes.json。
005、Boss05、Buff、测试商品、其余关卡数据保持。001–004备份仍在，ZIP SHA256继续为64B45F2528966089ECF6D33879C5E8E984A2AEE710A8136D0D86801E90B0BBDD。

## Boss测试配置

| 配置 | 名称来源 | HP | 速度 | 根XY缩放 | 接触伤害 | 金币 | 时限 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 5 | Boss05实例名 | 20 | 1 | 2 | 1 | 30 | 60秒 |
| 10 | Boss10实例名 | 30 | 1 | 2 | 1 | 30 | 60秒 |
| 15 | Boss15实例名 | 40 | 1 | 2 | 1 | 30 | 60秒 |

名称以Unity保存后的实例名为准，HUD移除Clone后缀。三个原型的实体尺寸、停距1.2、世界传感器半径1、无经验引用和追踪方式复用Boss05。所有数值属于测试配置。

## 状态与奖励方案

- 普通关30秒后进商店，5/10关合法Boss击杀加30金币并进店，继续到6/11。
- 15关合法击杀加30后直接Victory，停止计时、移动、射击和生成，清理本局对象并关闭商店，保留最终资源。
- Victory拒绝继续和商店入口，CanStartStage显式拒绝0及16以上编号。
- 失败和胜利均复用行动按钮，RunId在按下时捕获。替换局后旧按钮按压及旧重开请求失效。
- Boss击杀沿用同一个AdvanceClock，严格正剩余时间才记录。LateUpdate安全点先检查玩家死亡，零时间和同帧玩家死亡进入失败。
- 结算期间设置settlingReward/changing，重开请求排队，禁用释放延后，完整通知后DrainPending，再验证控制权、RunId、PhaseId、状态与生命。
- 奖励已提交后，单个观察者异常由ShopNotifications.Publish隔离，继续执行后续监听者和阶段通知。旧public Add的调用行为保留。
- Add与AddDeferredReward共用Increase容量及PurchaseLocked校验，拒绝非正金额、整数溢出和锁定状态。
- 一次性信用标记避免重复入账，Stage持有的信用增加局/阶段身份包装。尚未花费的旧信用即使被持有并迟到调用，也不能影响新局。
- 保留006-B继续转换死亡终检。Boss实例、源对象和局/阶段身份保护、单次生成及无奖励清场沿用006-C。

## 实际测试与报告

| 分类 | 运行方式 | 结果与文件 |
| --- | --- | --- |
| 1–15技术串联及终态/奖励边界 | 006 Play，普通关受控计时、三个Boss实际武器碰撞 | 50通过，Task006D_Technical.txt |
| Boss实体武器与旧胜利UI | 006，实际2D求解器及EventSystem | 6通过，Task006D_BossPhysicsUI.txt |
| 旧信用、终态授权与容量 | 006，接口检查 | 4通过，Task006D_FinalGuards.txt |
| 普通关与缺失配置回归 | 006，明确隔离接触伤害夹具 | 52通过，Task006D_StageRegression.txt |
| 关键购买/刷新 | 005隔离 | 70/78通过，Task006D_Shop.txt、Refresh.txt |
| 金币接口与奖励 | 005隔离 | 26通过，Task006D_Currency.txt |
| 独立生命逻辑 | .NET替身 | 20通过，Task006D_HealthStandalone.txt |

### 技术串联

逐关记录ENTER、PhaseId、HP及金币。普通关使用受控零倒计时推进，三个Boss均由正常武器Update发射和实际碰撞击杀。
夹具使用伤害5级、散射、最大HP牺牲2及固定Boss目标，Boss根移动临时设0。此组验证流程，不作为自然试玩。
5/10/15金币累计30/60/90，5/10进店，15直接Victory。各阶段HP上限8及伤害6保持，旧场景对象清理，胜利/失败UI重开均回到干净第1关。

第15关Boss存活超时实际60.023秒。此组隔离射击与接触，保留活Boss及真实计时，超时失败且没有最后30金币。
截止零击杀、同帧玩家死亡、通知异常、通知内重开和禁用均通过。
100×100临时占用碰撞体阻止Boss生成时安全失败，移除后重开可再次进入Boss。

### 补齐Boss武器与终态边界

在实际Boss15实体上验证。
- 传感器穿行保持三次额外穿透，随后实体受到6伤害。
- 同弹实际退出和再进入Boss不会重复伤害。
- 三发散射真实命中，合计18伤害。
- Victory只通知一次，旧胜利按下请求不能重启替换后的局，新按压仍能重开。

另验证未授予的旧信用无法给新局加钱，Victory拒绝伤害授权及商店，延期奖励溢出不改余额且不通知。第16关拒绝。

### 真实配置整局尝试

Task006D_NaturalAttempt.txt保留真实结果。
- 实际30/60秒配置、默认射击/生成/接触、原地不移动。
- 商店经UI事件点击继续，不购买。
- 没有跳时、补金币、治疗或手动授予Buff。
- 第2关30.04秒，HP8/Gold32。
- 第3关60.05秒，HP8/Gold66。
- 第4关90.06秒，HP6/Gold100。
- 第5关120.07秒，HP6/Gold140。
- 最终130.367秒在第5关失败，HP0/Gold140。

此轮是自然规则下的失败尝试，技术串联的胜利属于独立夹具结果，不能用来宣称自然整局通关。该尝试可供后续平衡阶段比较策略与购买效果。

### 历史验证引用

未修改的接触组件、普通敌人、Projectile、Buff效果计算等，参考006-C接触37、传感器武器7、Buff62和战斗43历史结果，本轮未重复计为通过数。
Boss相关的新武器行为和Victory授权由本轮专项覆盖。004旧成长继续退役，备份和历史报告保留。
人工键鼠、多窗口、跨平台及长期运行尚待验收，UI检查采用EventSystem事件。

## 问题、Console与收尾

- 迁移旧Boss验证工具时出现SerializedObject命名空间编译错误，已补全UnityEditor命名空间，确认编译后才进行正式测试。
- 首轮技术串联的两个0.5秒首次命中断言过早，正常跨关冷却尚未结束。改为最多2秒条件等待，保留Task006D_Technical_Attempt1.txt，重跑50项全部通过。
- 注入Expected006DObserver通知异常为预期Warning，后续通知继续，已提交信用不会重复。
- 商店/刷新回归的预期通知警告分别保存Task006D_ShopWarnings.txt、RefreshWarnings.txt。最终常规Console单独检查。
- FinalBossHUD.png和Victory.png位于Captures/Task006D，实际1100×619画面已核对。这两张截图使用接口布置展示状态。
- 最终退出Play，保存006准备态，编号1，HP10/10、Gold0、Buff0、默认武器、商店关闭，引用检查无Missing Script或损坏引用。证据见Task006D_FinalState.json。
- MCP使用状态资源、execute_code、refresh_unity、read_console、manage_scene、manage_editor及manage_camera。Prefab与配置由Unity API复制/接线，文件工具负责源码、日志和哈希。

## 操作与后续

打开006，Play后开始。每个普通关存活30秒进入双店，按需购买/刷新并继续。5/10关击败Boss后进店，15关击败Boss直接显示“最终胜利”，点击“再来一局”重开；失败点击“重新开始”。
正式Boss招式、特殊血量Buff、经济和难度、美术、人工体验待后续。当前自然尝试未通关，正式胜率尚未验收。
本轮完成后停止，等待技术负责人审核。
