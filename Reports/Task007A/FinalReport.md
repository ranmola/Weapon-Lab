# 任务007-A 实现与验收

## 环境与修改范围

Unity 6000.4.10f1，Windows Editor，Unity MCP 已实际连接。开发主场景为 WeaponLab_006，005 保留独立商店路径。项目没有 Git。修改前006已保存且未运行，Console无错误。

新增 RunLoot、GroundPickup、ArenaCameraFollow。修改 EnemyKillReward、EnemySpawner、Projectile、StageManager、StageHUD。新增 Task007Setup、Task007Verification 编辑器工具，更新 Task001MovementVerification、Task006StageVerification、Task006ContactVerification 的实际边界、拾取后入账及Loot断言。

新增资源为 Assets/Prefabs/Loot007/GoldPickup.prefab 和 HealthPickup.prefab。场景及Prefab通过Unity编辑器API创建与接线。修改006竞技场、Canvas及12个普通关StageConfig。原敌人/Boss Prefab、Buff和测试商品内容保持原值。

## 掉落与消费

006生成器将每个奖励组件绑定到本局RunLoot及本关批次。005未绑定掉落组件，保留原隔离场景的直接奖励契约。已经绑定的奖励实例不会因掉落管理器丢失而退回直接金币路径。

EnemyKillReward继续订阅真实Died，保留resolved、suppressed及成对订阅。每个生命实例只捕获一次死亡物理位置、金额及血包随机结果。普通/快速金额2/4，三只Boss30。精英8只作为配置夹具验证，当前无真实精英资源。

Boss延期信用执行内容改为生成掉落。载荷持有坐标、金额和批次授权，不依赖销毁后的Boss。StageManager仍检查来源、局/阶段、严格正剩余时间和玩家死亡优先，再在安全结算点执行。零时击杀、旧信用、清场和重开均不生成奖励。

金币使用一个黄色物品表示整笔金额。血包为绿色加号。测试血包概率5%，恢复1HP，可在RunLoot Inspector调整。血包与金币独立，位置左右错开0.3单位，并按实际竞技场及拾取半径限制位置。

GroundPickup通过真实Enter/Stay Trigger仅识别显式绑定玩家。RunLoot复用钱包容量校验、生命上限及内部静默状态提交，先使物品碰撞失效、提交资源和统计，再逐监听者隔离通知。失败不消费。满血保留血包，持续停留出现缺口后仍可收集。死亡玩家不能拾取。最大HP、牺牲记录及受伤无敌截止时间保持。Projectile显式跳过掉落与伤害传感器，生成占用仍忽略Trigger。

## 阶段与镜头

普通关到时或Boss合法击杀后进入独立Loot。转换先撤销旧伤害身份，停射击和生成，无奖励清敌及本玩家子弹，保留本关掉落批次。Loot允许移动并显示5秒计时，敌人伤害继续被阶段授权拒绝。结束先撤销批次再销毁剩余物品，不折算金币，随后进店。第15关改为Loot后Victory。失败、重开、禁用和退出均清理批次及未执行载荷。

Arena实际内侧范围由墙体计算，现为x±20、y±12。地面40×24，左右墙移至±20.25并加长至25，上下墙移至±12.25并加长至40。角色、敌人和碰撞尺寸未缩放。

ArenaCameraFollow使用0.18秒平滑，正交尺寸保持8.5。Combat和Loot跟随并按实际边界限制中心，Shop/终态保留位置。新RunId立即回到玩家初始位置并清零平滑速度。实际4:3布局发现旧Canvas混合宽高缩放裁切HUD，006改用Expand。005 Canvas不变。临时Game View尺寸测试后恢复原索引并移除测试尺寸。

## 测试难度曲线

普通关均30秒，关内加速周期30秒。存活上限插值后四舍五入，快速权重由比例配置，普通权重为1减快速比例。Boss关60秒、单Boss生成规则保持。

|关卡|开场间隔|关末间隔|上限|快速占比|
|---|---|---|---|---|
|1|1.2|0.9|35|20%|
|2|1.1|0.816667|38|23.333%|
|3|1.0|0.733333|42|26.667%|
|4|0.9|0.65|45|30%|
|6|0.8|0.55|50|35%|
|7|0.75|0.5|53|36.667%|
|8|0.7|0.45|57|38.333%|
|9|0.65|0.4|60|40%|
|11|0.55|0.35|65|45%|
|12|0.516667|0.333333|68|46.667%|
|13|0.483333|0.316667|72|48.333%|
|14|0.45|0.3|75|50%|

所有数值为本轮试玩曲线。生成搜索从随机起角沿玩家附近视野边缘的80%–98%区域尝试，再探索其他方向与竞技场随机后备点。持续满足3单位安全距离、墙体及占用校验。贴墙与完全占用负例已测试，位置不足安全跳过。

## 实际玩法采样

Samples.txt为最终随机起角生成器与事件计数版本。每组从独立清零局开始，6/11/14通过受控关卡入口进入，测量窗口使用实际30秒配置、默认武器、真实接触与物理拾取。移动由程序以不超过5单位/秒的刚体速度控制，近处追金币，其余沿预设巡回路线。没有补钱、治疗、无敌或额外Buff。该策略不是人工键鼠试玩，也未模拟已有跨关成长。

|关|结果/秒|首个可见/首交战秒|普通/快|平均成功生成间隔秒|活敌峰值|受伤总量|击杀|金币掉落/拾取/清除|血包掉落/拾取/恢复|结束HP|
|---|---|---|---|---|---|---|---|---|---|---|
|1|Shop / 35.025|0.171 / 3.978|24 / 5|1.049|15|8|14|36 / 36 / 0|0 / 0 / 0|2/10|
|6|Failed / 21.378|0.501 / 1.881|17 / 13|0.711|19|12|11|42 / 38 / 4|3 / 2 / 2|0/10|
|11|Failed / 19.992|0.514 / 1.741|27 / 12|0.503|29|10|10|32 / 32 / 0|0 / 0 / 0|0/10|
|14|Failed / 19.451|0.512 / 1.969|28 / 20|0.401|38|12|10|32 / 32 / 0|2 / 2 / 2|0/10|

第1关实际战斗30.008秒进入Loot，35.025秒进入商店，进店Gold36、HP2/10，随后用实际收益购买、免费刷新并继续。后期三个独立无成长样本失败，均保留原始证据，未计为通关。受伤总量由生命变化事件记录，包含血包恢复后的再次受伤。旧Samples_Attempt1以轮询计受伤，可能漏掉同轮变化，保留为首轮记录，不采用其受伤量。

快速比例分别17.2%、43.3%、30.8%、41.7%，是29/30/39/48个生成样本中的随机观测，配置概率仍为20/35/45/50%。逐个成功生成时间戳保留，首可见及首交战为采样钟下的观测时间，受首帧与编辑器调度影响。

## 性能采样

Environment.json来自Unity SystemInfo，Ryzen 9 7945HX、RTX 4060 Laptop、16064MB内存、Windows 11、Unity 6000.4.10f1。系统WMI硬件查询拒绝访问，改用实际Unity信息。

真实战斗四样本帧均值约2.72/2.62/3.67/2.59ms，P95约3.97/3.49/3.50/3.24ms，掉落峰值2/4/1/2。属于编辑器Time.unscaledDeltaTime采样，含MCP及编辑器调度，不作为独立构建CPU/GPU基准。

Pressure.txt在第14关实际计时下隔离射击及接触伤害，达到75活敌。第29秒把玩家移开，以接口击杀75个注册敌人，并将血包概率设100%形成150物品。活敌窗口均值2.586ms、P95 3.149ms，掉落窗口均值2.724ms、P95 3.122ms。金币掉落228、拾取0。未根据此组修改上限，75及其他测试难度保持。


## 分类验证与原始结果

006专项Core.txt共69项通过，包含18项虚拟Keyboard/手动物理推进的移动回归。覆盖普通2/快速4、精英8配置夹具、0/100%与概率阈值、死亡坐标、重复死亡/启停/多碰撞体、满血保留及Stay恢复、容量不足、暂停、通知异常/重开、旧批次、无奖励清场、伤害传感器与掉落不消耗子弹、贴墙及占用、镜头、商店接续和Boss15真实物理击杀拾取。

核心完整链路使用实际生成器实例，固定目标速度0、隔离接触及额外生成，保留正常自动索敌、子弹碰撞、玩家刚体移动Trigger拾取、HUD、Loot、商店购买及下一关真实命中。Boss15使用伤害Buff五级和固定目标，真实自动子弹造成死亡，30金币仅在移动拾取后入账。真实Loot约5秒后Victory。此前关卡以受控计时、接口击杀及受控Loot结束推进，这条技术链路不能作为自然15关通关记录。

StageRegression.txt共54项通过，更新旧直发断言为掉落后真实移动拾取，包含一次实际35.025秒战斗及Loot，既有交易重入、死亡优先、继续转换死亡终检、重开、非默认倍率、禁用、缺失Boss配置保留商店等契约继续检查。多数后续阶段通过受控计时推进。

ContactRegression.txt共37项通过，真实轴向/对角普通和快速追踪、全局无敌、多碰撞体、传感器、HP序列9至0、一次失败及UI事件重开。联合实际30秒战斗及5秒Loot为35.017秒，HP3、Gold8后进入商店。该组使用按实际arena范围计算的速度5巡回路线。缺少初始化的预期Error单独记录于ContactExpectedErrors.txt。

SensorWeapon.txt共7项通过。真实物理检验三次额外穿透伤害四个不同敌人、逐敌防重、传感器不耗名额、三方向散射和实际6伤害。手动物理模式在finally恢复。

Samples.txt为四关实际时间战斗采样。Pressure.txt为隔离高数量夹具，不能计为无伤真实玩法通过。Health独立20、Buff62及旧战斗43等未修改模块引用006-D/006-C的历史验证，本轮没有将历史数字计入新通过数。004成长验证继续退役。

实际Game View检查使用1200×900、1400×600和1600×450，配合普通16:9画面。4:3发现并修复006 HUD裁切，21:9商店按钮/三卡/价格/说明可见。32:9新增柱状留黑，正交8.5、有效aspect约2.35294、视野宽40。原始Aspect*.json及Captures/Task007A图片保留。首次RenderView未改变分辨率的图片改名BaselineRender.png，首次4:3裁切图片保留作为修复前证据。测试尺寸与原索引已恢复。

## 问题与修正记录

- 新文件首次只刷新scripts时，Unity未导入RunLoot并报类型缺失。改为all资源刷新，确认编译完成后才接线。
- Core_Attempt1保留自动射击夹具禁用EnemyChase造成目标被有效索敌规则排除的失败。夹具改为启用追踪组件、速度0。
- Core_Attempt2与StageRegression_Attempt1保留拾取后玩家位置已移动、下一目标仍使用旧绝对坐标而与玩家重合的失败。目标改为相对玩家位置，保留真实自动射击和碰撞断言。
- Core_Attempt3保留边界夹具把Unity延迟销毁的退场对象也计入活体边界检查的失败。检查限定存活实体，退场碰撞失效断言继续保留。
- Samples_Attempt1的受伤统计采用轮询，后改为生命变化事件，准确覆盖同帧恢复和受伤。
- 实际4:3发现HUD裁切，006 Canvas改Expand。镜头夹具恢复aspect改为ResetAspect，避免数值恢复留下手动比例覆盖。极宽屏采用柱状留黑，保持尺寸并约束可见区域。
- StageManager重新获得控制进入Preparing时清除旧LastError，避免测试结束准备界面残留过去失败说明。
- Currency005_Attempt1前五项失败来自005启动后到工具调用之间的正常战斗收入。金币夹具增加停战、清场及钱包重置前置条件，原金额、失败通知、容量和物理链路断言继续保留。
- 预期监听异常及缺初始化日志单独保存ExpectedConsole.txt与ContactExpectedErrors.txt，常规运行Console另查。

## 005隔离回归与保护

Currency005.txt为26项通过，Shop005.txt为70项通过，Refresh005.txt为78项通过。全部在005 Play Mode实际重跑，005保留直发奖励，验证其旧调用契约。商店通知异常3条、刷新通知异常5条由对应工具隔离计数，原始Warnings文件保留。生命20、Buff62及旧战斗43仅引用历史结果。

Protection.json记录100项旧资源的实际前后SHA256。13项预期修改为006场景及12个普通关配置，其余87项一致，包含005、所有既有Prefab、Buff、测试商品、Boss05/10/15配置和meta。RetiredBackup.json确认001–004备份ZIP哈希保持006-C/006-D值，旧场景继续退役。新增资源哈希单列NewResources.json。

FinalState.json为退出Play后006编辑态实查。场景已保存且无dirty，Preparing、HP10/10、Gold0、商店关闭、掉落0及空批次，实际竞技场40×24、Canvas Expand。Missing Script及损坏序列化引用均0。测试退出前的重置接口清除Buff与武器测试状态。FinalConsole.txt为归档并清除预期夹具日志后的最终常规检查，Error0、Warning0。没有将独立逻辑结果表述成键盘人工试玩。

## 实际MCP操作

实际调用状态与custom-tools资源、execute_code、refresh_unity、read_console、manage_editor、manage_scene、manage_camera。execute_code通过Unity API读取Hierarchy/组件/配置，创建两个掉落Prefab、接线006、调整地面和四墙、更新StageConfig、配置Canvas、执行运行时及物理验证、保存场景和检查引用。manage_editor控制Play启停，manage_scene切换005/006，manage_camera捕获原生Game View画面。

首次scripts刷新未导入新文件，all刷新后恢复。测试期预期错误与监听异常均记录，未安装或重配插件。源码、开发日志和SHA256使用文件工具处理，Scene/Prefab没有文本替换。

## 文件清单

新增运行脚本

- Assets/Scripts/Economy/RunLoot.cs
- Assets/Scripts/Economy/GroundPickup.cs
- Assets/Scripts/Player/ArenaCameraFollow.cs

修改运行脚本

- Assets/Scripts/Economy/EnemyKillReward.cs
- Assets/Scripts/Enemies/EnemySpawner.cs
- Assets/Scripts/Combat/Projectile.cs
- Assets/Scripts/Stages/StageManager.cs
- Assets/Scripts/Stages/StageHUD.cs

新增编辑器工具

- Assets/Editor/Task007Setup.cs
- Assets/Editor/Task007Verification.cs

修改验证工具

- Assets/Editor/Task001MovementVerification.cs
- Assets/Editor/Task005BCurrencyVerification.cs
- Assets/Editor/Task006StageVerification.cs
- Assets/Editor/Task006ContactVerification.cs

资源为006场景、Stage01–04/06–09/11–14.asset和两个Loot007 Prefab，新增脚本/Prefab附Unity生成meta。日志更新Docs/DEVLOG.md，原始结果集中Reports/Task007A，图片在Captures/Task007A，历史报告均保留。

## 操作与待验收

打开WeaponLab_006后进入Play，点击开始第1关，WASD移动。黄色物品接近后金币入账，绿色加号缺血时自动拾取。战斗结束后有5秒移动拾取，随后进入双商店。继续进入下一关，15关Boss结束先拾取再Victory，失败和胜利按钮均可重开。

人工键鼠操作手感、更多窗口/DPI/平台、长期运行、自然15关整体通关和正式价格/概率/难度仍待验收。精英8仅配置夹具，正式精英及Boss招式、美术、血量特殊商品由后续任务处理。当前6/11/14独立无成长样本死亡，属于平衡证据。

本轮存在过宽的重复回归，尤其仅镜头/UI调整后又重跑整套掉落专项。之后应按变更影响限定验证范围。全部测试现已结束，已恢复006并停止执行，等待审核。
