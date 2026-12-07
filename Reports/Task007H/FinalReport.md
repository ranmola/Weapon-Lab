# Task007-H 玩家、敌人与 Boss 动画

## 完成与体验入口

2026-11-09。用户正式验收当前 UI，已写入 DEVLOG。006 的页面、美术、字号与布局沿用该验收基准。

打开 `Assets/Scenes/WeaponLab_006.unity`，Play 后点击开始。WASD 移动时自动攻击，接触敌人触发护盾或实际受伤动作，ESC 可观察动画暂停。第 5、10、15 关分别展示冲刺、环射、组合动作。失败逻辑即时提交，角色失能演出结束后显示原失败页。

## 动作与资源

采用定稿原图的六个独立显示部件与关节变换，身体、驱动、装甲、炮管并行运动，武器瞄准节点独立。原 PNG、Sprite 导入设置、脚点、物理根和静止尺寸保留。资源路径及哈希见 `SourceSprites.json`，来源说明在 `Assets/Art/Task007H/Sources.md`。

| 角色 | 已接通动作 | 循环节奏参数 / 死亡时长 |
| --- | --- | --- |
| 玩家 | 呼吸、核心光、交替腿部、移动中后坐、实际受伤、护盾、失能下沉与火花 | 6 / 0.44 秒 |
| 普通 | 机械步伐、摆臂、真实接触攻击、闪白震动、短促散架 | 5 / 0.30 秒 |
| 快速 | 高频交替、前倾摆动、接触攻击、受击、快速翻倒消散 | 10 / 0.24 秒 |
| 精英 | 低频重步、装甲震动、接触发力、失衡下沉 | 3 / 0.42 秒 |
| Boss05 | 重步、Warning 压低蓄力、Dashing 冲姿与短残影、Recovery 刹停震动 | 3 / 0.50 秒 |
| Boss10 | 炮口张开、聚能、实际 FireRing 释放与恢复 | 3 / 0.50 秒 |
| Boss15 | 交替使用两套招式，半血强化动作一次，二阶段光效节奏提高 | 3 / 0.50 秒 |

表中节奏为动画相位速率配置，播放还读取实际刚体速度。各敌人初相位通过独立表现序号错开，不消耗战斗随机数。程序动作由原图像素组成，没有补绘或新生成位图。

## 文件与接线

- 新增 `Assets/Scripts/Combat/ActorAnimation.cs`，部件姿态、速度驱动、动作脉冲和复位。
- 新增 `Assets/Scripts/Combat/ActorDeathVisual.cs`，复制死亡姿态、物理位置、朝向、颜色和排序，纯显示失能载体与短残影。
- 新增 `Assets/Art/Task007H/AnimatedSpriteParts.shader`、`ActorParts.mat` 和来源记录。共同画布 UV 分区，关节隐藏区域重叠，避免切口露缝。
- 修改 `ActorVisual.cs`，增加闪白复位。
- 修改 `CombatPresentation.cs`，转发表现脉冲，管理死亡载体、残影、数量上限和按来源清理。最多 32 个载体，玩家死亡优先保留容量。
- 修改 `EnemyContactDamage.cs`，只有真实扣血或护盾消耗成功后触发攻击动作。无敌接触不会重复播放攻击。
- 修改 `EnemySpawner.cs`，实际生成实例显式绑定本局 StageManager。
- 修改 `BossAttack.cs`，增加 `RingFired` 安全通知和当前实际招式查询，覆盖同一 FixedUpdate 内完成的环射状态切换。
- 修改 `GamePages.cs`，绑定玩家动画，仅延后失败页显隐。终态与结果快照仍即时提交。
- 通过编辑器 API 接入 006 Player，以及 Run006 的 NormalEnemy006、FastEnemy006、Elite006、Boss05、Boss10、Boss15 六个 Prefab。
- 新增编辑器接线/独立预览工具 `Assets/Editor/Task007HAnimationSetup.cs`，以及显式运行的受控取样工具 `Task007HVerification.cs`。保存场景中无取样器、调试键或夹具。

物理、寻敌、伤害、奖励和活敌统计保持原入口。敌人真实死亡仍立即退场，载体没有 Rigidbody、Collider、EnemyHealth 或奖励组件。无奖励清场不触发击杀演出。正常动画使用缩放时间，玩家终态演出使用非缩放时间，并绑定 RunId。重开、菜单、场景退出撤销旧载体和表现状态。

## 插件与工具

实际读取并应用 `unity:unity-cli`、`unity:sprite-editor`，并参考 Play Mode 帧推进验证流程。CLI 未在 PATH 检出，项目无 Pipeline，SpriteDataProviderFactories 类型查询为空。沿用已连通 Unity MCP，无安装或升级。

实际调用 MCP 的 `execute_code`、`refresh_unity`、`read_console`、`manage_editor`。编辑器 API 完成材质、Prefab、组件引用与场景保存，C# 使用文件编辑。未执行 Sprite 元数据写入，未调用 imagegen，因为本轮复用定稿像素，无补绘。

## 本轮检查与动态证据

先在隔离编辑器预览场景生成七角色六个连续姿态，观察后修正关节接缝。`EditorPreview.gif` 属于编辑器预览。

真实 Game View 在帧末采样，缩至 960×540 制作 GIF。401 张原始采样帧保存在 `Captures/Task007H/Frames`，CSV 记录每张的 frameCount、缩放时间与实时钟。GIF 保留采样时序，没有补画动作。

| 内容 | 本轮实际证据 |
| --- | --- |
| 玩家移动与散射 | 程序 Keyboard 输入走正式 PlayerMovement，真实自动发射，一轮散射对应一次后坐通知。`Player.gif` |
| 三类普通敌人 | 实际生成器实例追踪，真实子弹击杀普通、快速与 24 HP 精英。三类实际 Trigger 均驱动接触攻击。`Player.gif`、`Contact.gif` |
| 护盾与无敌 | 独立前置状态下，真实接触消耗护盾，窗口内不重复动作，约 0.75 秒后实际扣血与第二次攻击。`AffectedChecks.txt` |
| Boss05 | 真实 Warning、Dashing、Recovery，短姿态残影，保持 EnemyChase 启用并可被实际子弹命中。`Boss05.gif` |
| Boss10 | 实际 12 发环射，明确释放事件一次，下一轮另发一次。`Boss10.gif` |
| Boss15 | 受控进入，真实冲刺、半血公共伤害接口、一次强化、二阶段 16 发实际环射。`Boss15.gif` |
| Boss 死亡 | 受控低生命样本，由真实自动武器子弹完成末次伤害，进入 Loot，原实体移除后载体短时保留，弹幕立即清除。`BossDeath.gif` |
| 玩家死亡 | 战斗状态下调用真实 TakeDamage 公共入口致死。即时 Failed 与快照，约 0.17 秒仍演出，约 0.57 秒已显示失败页。`PlayerDeath.gif` |
| 暂停与清理 | 设置期间实际关节、相位、招式状态和缩放钟保持，关闭后继续。UI 重开、死亡期间重开及返回菜单清理通过。|
| 最终编辑器检查 | 镜像运动后复位到共同原点、关节中立、颜色一致。`EditorResetCheck.txt`。场景与六个 Prefab Missing Script 均为 0。|

首轮实时时长 26.958 秒，推进 7307 帧、18.408 缩放秒。随后仅补查失败项，第二次 Play 推进 2804 帧、11.881 缩放秒，末次 Boss 击杀定点片段仍在该 Play 会话内完成。没有整局或历史回归重跑。

### 失败记录与处置

所有原始记录保留。`InitialChecks.txt` 为 25 PASS / 5 FAIL，`AffectedChecks.txt` 为 13 PASS / 2 FAIL，`BossDeathChecks.txt` 为 4 PASS / 1 FAIL。这些是每轮断言数，不能合并宣称全部 PASS。

- 初轮接触两项受前段消耗护盾与残留子弹影响，15 号两项受前段累计失血致死影响。独立建立前置状态后，接触与 16 发二阶段动作通过定点补查。
- 初轮暂停项同时暴露当帧 deltaTime 可继续推进视觉的问题，已在缩放为零时停止动作更新；定点关节、相位与时钟检查通过。
- 补查的两项击杀断言把基础伤害为 1 的玩家配上 6 HP Boss，却只等待两秒。改用 1 HP 样本后，真实子弹末次击杀、载体和弹幕清理通过。工具前置状态已修正，未整体重跑。
- 末次附带的“首次环射应为 16”断言失败，阈值在招式边界到来时，现有逻辑允许先完成当前招式再应用第二阶段。本项不作为二阶段验证依据。Cooling 阈值后的 16 发与单次强化由 `AffectedChecks.txt` 的通过项证明。
- 一次只读资源 JSON 查询遇到 Vector3 递归序列化错误，改用标量数组后成功写出 `ResourceChecks.json`。

最终颜色复位、镜像关节复位、玩家容量预留和按来源禁用清理补强完成编译与编辑器检查，没有再开一轮 Play 复跑。最终快速死亡 65°翻倒参数也未单独重录。这些细节仍需运行体验确认。

## 资源保护与收尾

无 Git，保存实际 SHA256 基线。`Protection.json` 的 148 项中，只有 006 场景与六个预期 Prefab 变化，其他 141 项一致，包括 005、Buff、商店和关卡数据。角色原图哈希另存于 `SourceSprites.json`，该文件是本轮使用资源清单，不冒充旧版基线。

最终编译错误 0，Missing Script 0。历史脚本及验证工具仍有 CS0618 API 弃用编译警告，未宣称整个项目零 Warning。日志见 `Console.txt`。

已保存 006，退出 Play，恢复主菜单 Preparing、HP10/10、Gold0、九种 Buff 全 0、商店关闭、无动画取样器/死亡载体/临时部件。`FinalState.json` 记录最终状态。

## 待人工确认

动作幅度、关节接合观感、快速翻倒与 Boss 失能的美术验收尚待用户试玩。人工键鼠、完整接触致死的自然战斗、高怪量性能与长时间运行未在本轮执行。每个活角色增加六个部件渲染器，载体有数量限制，高怪量成本需要阶段压力验收。受控跳关、临时强化与低 HP 样本均属于演示验证。
