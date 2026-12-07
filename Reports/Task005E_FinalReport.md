# Weapon Lab 005-E 执行报告

## 环境与保护

- 执行日期为 2026-11-07。Unity 6000.4.10f1，Weapon Lab 项目，Unity MCP 已连接，使用已有 Assets/Scenes/WeaponLab_005.unity。
- 开始时处于编辑模式，005 已保存，脚本编译完成。先读取实际实现、DEVLOG、005-D 原始报告和测试工具，再修改本轮文件。
- 当前项目没有 Git。对 004 场景、8 个既有 Prefab、5 个 Buff SO 和 10 个测试商品 SO 建立并比较 SHA256，共 24 项全部一致。实际前后值保存在 Reports/Task005E_ResourceProtection.json。
- 005 场景通过 Unity 编辑器 API 修改并保存。004 未保存或覆盖，历史测试报告保留。

## 新增与修改文件

| 文件 | 本轮职责 |
| --- | --- |
| Assets/Scripts/Shop/ShopManager.cs | ShopRefreshQuote、按店次数与版本、只读报价、刷新终检、事务提交/恢复、共享购买互斥 |
| Assets/Scripts/Shop/ShopUI.cs | 两店刷新费用、次数、实际展示数量、不可刷新原因、报价与商品身份快照绑定、忙状态结束后刷新 |
| Assets/Scripts/Shop/ShopInteraction.cs | 新增交互组件，指针按下时捕获请求，点击时执行对应快照，支持 UI Submit |
| Assets/Editor/Task005ERefreshVerification.cs | 新增 78 项刷新验证，含故障注入、UI 事件和真实物理链路 |
| Assets/Editor/Task005DShopVerification.cs | Run 增加可选结果与预期警告路径，保留无参数调用，避免覆盖历史结果 |
| Assets/Scenes/WeaponLab_005.unity | 接入六张卡片的 ShopInteraction、新增 GoldRefresh/BloodRefresh 及两个文字子对象，调整卡片间距 |
| Docs/DEVLOG.md | 记录本轮实现、测试、边界与人工验收项 |
| Reports/Task005E_* | 本轮原始测试、保护、Console 和最终状态记录 |
| Captures/Task005E/DualShopFree.png、DualShopNextFees.png | 1100 × 619 实际 Game View UI 截图 |

新增 C# 文件的 .meta 由 Unity 导入生成。既有钱包、生命、Buff、武器、敌人和商品配置源文件本轮未修改。独立测试重新编译了现有 HealthChecks.dll。

## 次数、报价与会话

- ShopManager 为 Gold/Blood 分别保存成功次数 refreshCounts 和版本 refreshVersions，均从 0 开始。状态为局内运行时字段。
- TryGetRefreshState 查询各店次数与版本。TryGetNextRefreshCost 使用 long 计算金币费用并检查 int 容量。次数、版本达到容量或费用超限时明确拒绝。
- TryPreviewRefresh(session, kind, out quote, out reason) 只读检查会话、启用状态、目录、存活、费用、资源和候选资格，返回 SessionId、Kind、Version、SuccessfulRefreshes、Cost。预览不会抽随机数、扣款或消耗次数，忙状态拒绝预览。
- TryRefresh(session, kind, expectedVersion, out reason) 重新终检。旧会话、旧版本、非法店铺、关闭、死亡及忙状态均拒绝。
- r 为本店已成功刷新的次数。金币店下一次费用在 r=0 时为 0，其后为 5×r。血量店在 r=0 时为 0，其后为 1 当前 HP。
- 首次成功创建新的 SessionId 时，两店次数和版本清零。同一活动会话重复 BeginSession、SetVisible(false/true) 保留报价和商品。EndSession 后下一次 BeginSession 创建新阶段，恢复各店免费机会。
- 刷新不改变 SessionId，仅替换目标店商品并生成新的 OfferId，另一店的展示身份、售出状态、次数和版本保持。
- ResetForNewRun 清空商店会话、展示、一次性记录和两店刷新状态。钱包、生命与 Buff 仍需由各自的新局接口管理。

## 候选与边界

- 复用既有加权候选生成，按 Buff ID 去重，每店最多三件。
- 满级 Buff、已购买的一次性商品排除。已获得等级和一次性记录持续保留。
- 候选少于三件时展示实际数量。完全无候选时拒绝刷新，保持原 OfferId、售出状态、免费机会、资源、次数与版本。
- 随机结果允许再次出现合资格的旧商品。普通未满级商品可以再次出现并继续购买升级。
- 沿用 Assets/Data/TestShop 十个测试商品、原价格、归属、权重和一次性标记。UI 保留“测试商品 / 正式价格与归属待定”。
- 正式商品归属、正式价格、血量店特殊 Buff 和正式一次性商品分配仍待设计确认。

## 提交、恢复与通知

- 购买与刷新共用 EnterTransaction/ExitTransaction。锁覆盖提交和通知阶段，同时设置钱包、生命与 Buff 参与者保护。
- 刷新先完成身份、目录、费用、资源和资格终检，再生成完整替换结果。正费用在锁内静默支付，随后提交目标展示、成功次数和版本。
- 免费分支跳过支付方法，保持既有支付接口拒绝非正数的语义，仅发布商店变化。
- 成功的付费刷新先发布对应钱包或生命通知，再发布商店通知。此时所有观察者均可读取已提交的资源、商品、次数、版本和下一次费用，不发送 Buff 变化。
- 失败恢复精确保留旧目标商品对象、OfferId 与售出标记、两店状态、金币及完整生命状态，并恢复 Unity 随机状态。刷新不修改 Buff 或武器，验证快照也检查了等级、有效属性及冷却。
- 当前 HP 刷新至少保留 1 HP，最大 HP、牺牲记录、死亡状态和无敌截止时间保持。
- 编辑器专用 refreshProbe 提供 BeforeGeneration、AfterGeneration、AfterPayment、AfterOffers、AfterCounters 注入点。发布构建不包含该字段。
- 通知逐个隔离异常。提交后的观察者异常记录警告，已提交刷新保持成功，其余必要通知继续。finally 释放锁。
- 通知中的购买、刷新、直接参与者修改、重置受到保护。通知中结束或禁用商店沿用延迟结束逻辑，在提交与通知结束后释放暂停。

## UI 与交互身份

- 复用现有 Canvas、EventSystem 和 uGUI。两店分别显示刷新按钮、下一次费用、免费状态、成功次数及实际展示数量。
- 资源不足、死亡、无候选或忙状态影响刷新按钮。不可刷新时显示原因，空候选显示空状态。
- ShopInteraction 在 pointerDown 捕获对应请求，刷新重新绑定显示动作时保留已按下的旧请求。pointerClick 执行该次交互捕获的 SessionId/OfferId 或报价版本，管理器拒绝过期请求。
- Submit 使用当前显示请求。保留既有测试工具仅派发 pointerClick 的调用方式。
- 商品与刷新动作完成后重新绘制。外部接口调用在通知时暂时禁用刷新，LateUpdate 在事务结束后恢复正确按钮状态。
- 刷新和隐藏/显示不重建暂停快照。结束或禁用会话恢复原先组件启用状态及非默认时间倍率。
- 截图核对了 1100×619 下双列卡片、两个刷新按钮、费用说明和返回按钮，无文字重叠。

## 实际测试

所有报告写入新的 005-E 路径。以下为本轮重新执行结果。

| 类别 | 场景/运行方式 | 通过 | 原始报告 |
| --- | --- | --- | --- |
| 刷新专项，含接口、事务、UI 事件和物理链路 | 005 Play Mode | 78 | Task005E_RefreshResults.txt |
| 005-D 商店回归，三种支付及购买事务 | 005 Play Mode | 70 | Task005E_ShopRegression.txt |
| Buff 回归 | 005 Play Mode | 62 | Task005E_BuffRegression.txt |
| 金币与奖励回归 | 005 Play Mode | 26 | Task005E_CurrencyRegression.txt |
| 战斗与移动回归 | 005 Play Mode，含受控移动输入与真实物理 | 43 | Task005E_CombatRegression.txt |
| 旧经验成长回归 | 004 Play Mode | 25 | Task005E_Legacy004.txt |
| 生命公开接口与 HUD | 005 Play Mode，MCP 方法调用 | 14 | Task005E_UnityHealth.txt |
| 独立生命逻辑 | .NET，Unity 时间与组件替身 | 20 | Task005E_StandaloneHealth.txt |

### 刷新专项覆盖

- 零金币与 1 HP 时两店各自免费刷新。金币后续实际支付 5、10、15，30 金币恰好扣至 0。血量店后续每次 1 HP，恰好保留 1 时成功，再次付费拒绝。
- 两店交替刷新保持独立次数和报价。测试最大合法金币费用 2147483645，以及费用、次数、版本容量拒绝。
- 预览重复 20 次后资源、展示、次数、版本和随机状态不变。
- 隐藏/显示、重复开启、阶段切换、新局重置、死亡、非法店铺、旧会话均有检查。
- 按 Buff ID 去重、候选不足、空池、全部满级、一次性排除、普通商品重新出现与购买、另一店已售状态保留均通过。
- 同一旧报价只成功一次。旧商品请求拒绝，未刷新的另一店商品仍可购买。报价后资源变化由执行终检拦截。
- 免费、金币和当前 HP 三种模式均验证通知读到完整状态、正确通知通道和购买/刷新/直接修改/预览/重置重入保护。
- 对三种模式分别在支付后、展示后、计数后注入失败，共九种组合，逐项检查状态和随机恢复、零成功通知、同一报价随后仍可成功。
- 生成前与生成后失败均保留免费机会，随后正常刷新成功。
- 注入五次通知异常后，刷新结果保持成功、后续通知与购买继续正常。
- 通知中关闭、禁用管理器恢复原 0.4 时间倍率和原禁用组件状态。
- 通过 EventSystem 的 pointerDown/pointerUp/pointerClick 分别操作两店刷新按钮，核对费用、商品、按钮和 HP/Gold HUD。
- 覆盖旧商品按下后刷新再抬起，以及旧刷新按下后报价更新再抬起，均未购买替换商品或按新价格重复刷新。

### 真实物理链路

- 使用受控商品夹具刷新后购买伤害 Buff，离开商店，自动 Update 射击。真实 Projectile Trigger 命中实际生成器的普通敌人，强化伤害生效，敌人死亡奖励 2 金币且 HUD 显示 Gold 2。
- 目标临时固定位置以保证重复测试。该链路使用真实子弹碰撞。
- 原 005-D 购买链路、Buff 链路、金币链路及 004 经验 Trigger 拾取也在本轮回归中执行。

### 测试分类与限制

- 独立逻辑 20 项使用替身，未作为 Unity Play Mode 结果计算。
- 生命 14 项通过真实组件公共方法调用，未作为敌人接触伤害测试。
- UI 通过 EventSystem 事件派发，未进行人工鼠标或键盘试玩。
- 人工键鼠、多窗口比例、跨平台字体/交互和长期运行尚待验收。
- 真实敌人接触伤害、真实精英/Boss 未在本轮实现或验收。

## Console、修复及清理

- 刷新专项记录五次预期观察者异常，Task005E_ExpectedNotifications.txt 保存实际回调计数。Console 查询返回三条合并展示记录，保存到 Task005E_ConsoleAndFinalState.json。
- 商店回归另记录三次原购买通知异常，保存 Task005E_ShopExpectedNotifications.txt。预期异常与最终常规运行分开记录。
- 首轮检查中将旧报价身份终检提前到费用/资源检查之前，使旧请求稳定返回 stale 原因。
- 补充了已有展示但无资格刷新时的原因文本，重新编译并重跑 78 项专项和 70 项商店回归。
- 最终状态查询脚本曾使用错误的 WeaponStats 大写成员名，MCP 内存编译拒绝了该查询。读取实际结构后改用 scatter/penetration，查询成功。这次调用未修改项目脚本或场景。
- 最终新 Play 会话检查常规战斗和商店显示/刷新，Console 为 0 错误、0 警告。项目脚本编译成功。
- 退出 Play Mode，清理测试对象与夹具，公开接口恢复商店关闭、SessionId 空、展示空、两店次数/版本 0、Gold 0、HP 10/10、Buff 0、武器 0.6 秒/伤害 1/范围 7/单发/零额外穿透、时间倍率 1、移动/武器/生成器启用。
- 保存后005 isDirty=false，场景 Missing Script=0，损坏序列化对象引用=0，商品目录校验成功。详见 Task005E_ConsoleAndFinalState.json。

## MCP 实际操作

- 使用状态资源检查项目、活动场景、Play Mode、编译与就绪情况，并读取已暴露工具能力及相关资源。
- manage_scene 查询、打开004/005并保存005，manage_editor 进入和退出 Play Mode。
- execute_code 通过 Unity API 配置按钮/组件/引用、调用验证工具和生命接口、检查引用、重置及保存最终场景。
- refresh_unity 请求资源刷新和脚本编译，确认完成后才使用新组件。
- read_console 检查编译、预期通知异常与最终正常运行。
- manage_camera 捕获包含 Overlay UI 的实际 Game View 截图。
- 文件工具用于源码、日志、报告和 SHA256。场景与 Prefab 未进行文本替换。

## 后续 StageManager 接口

- 新商店阶段调用 BeginSession(out reason)，两店免费机会随新 SessionId 初始化。
- SetVisible 控制显示，保留阶段、商品、刷新次数和暂停。EndSession 结束阶段并恢复暂停快照。
- UI/流程先通过 TryPreviewRefresh 获取请求快照，再调用 TryRefresh(quote.SessionId, quote.Kind, quote.Version, out reason)。执行时重新检查资源与资格。
- Changed 可用于阶段内 UI 订阅，TryGetRefreshState/TryGetNextRefreshCost 用于只读展示与调试。
- 新局由后续流程先结束商店与清场，再协调 ShopManager、BuffManager、CurrencyManager、PlayerHealth 的各自 ResetForNewRun。
- 后续 StageManager 接管暂停时需明确单一暂停所有者。当前适配仍由 ShopManager 持有与恢复战斗快照。
- 本轮完成后停止，等待技术负责人审核。
