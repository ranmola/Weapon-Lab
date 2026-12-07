# Task007-I-R 最终报告

2026-11-09。已完成两处授权修复，Unity 6000.4.10f1 编译完成，Console Error 0。

## 修改与接线

- `Assets/Scripts/Stages/StageManager.cs` 为 BeginBattle 中的 Buff 初始化提供限定作用域授权，允许正式 TryContinue 持锁初始化。死亡信用使用独立结算授权。战斗命中继续使用原 CanFight 严格校验。
- `Assets/Scripts/Buffs/BuffManager.cs`、`BuffRuntime.cs` 接入初始化授权并按战斗身份去重，维护只执行一次，正确记录阶段供战果补贴使用。
- `Assets/Scripts/Economy/RunLoot.cs` 为已验证死亡奖励创建一次性 DeathCredit，绑定本局、掉落批次、战斗身份和本局玩家。回收只在信用执行窗口内领取一次，先标记领取再治疗，阻止提前调用、重入、重复及旧局信用。
- `Assets/Editor/Task007IRVerification.cs` 保存本轮集中验证工具。反射仅用于受控候选池、余时、回收进度及负例，不替代关键商店离店和子弹碰撞。

## 本轮实际验证

006 一次短 Play，25 PASS、0 FAIL，推进5872帧，缩放游戏时间26.791秒、实际27.001秒。原文见 `KeyChecks.txt`。

- 合成 Input System WASD/F，正式商品购买维护2级、补贴2级、回收1级。Gold200的受控资金支付104后余96，HP7/10。
- F出口执行真实 TryContinue 进入第2关，观察到 changing 锁内初始化，HP7→9，战斗身份已记录。重复通知与初始化不再治疗。
- 受控余时结束第2关，正式结算生成一次6金币地面补贴。真实移动/Trigger拾取后余额102，掉落6、拾取6、清除0。
- 继续通过正式F出口进入第3、4、5关。血店购买重型核心及回收2级，HP5/8，进入Boss关维护后7/8。
- Boss低HP及回收进度13/14为受控前置，隔离追踪、招式与接触干扰。自动武器实际发射，真实子弹碰撞击杀Boss进入Loot。结算时changing为true、CanFight为false，仍只记录一次击杀，回收13→0，治疗7→8一次。
- 提前领取信用、通知内重入、重复执行信用均无重复计数/治疗/掉落。
- 同会话新局清空进度，HP10/10、Gold0；旧信用、旧初始化和旧完成身份无效。

以上属于程序输入、受控阶段时间与真实物理碰撞验证。人工键鼠、自然时长成长和整局通关本轮未执行。

## 历史记录更正

007-I 原维护/补贴 PASS 来自反射夹具直接调用 BeginBattle，绕过正式 TryContinue 的 changing 锁，不能证明正式离店路径正确。本轮新增正式F离店证据。历史原始记录保持原文。

## 工具与收尾

实际应用 Unity Technologies 的 unity:unity-cli 技能。当前 CLI/Pipeline 缺项，沿用 Unity MCP 的 execute_code、refresh_unity、read_console、manage_editor；未安装或升级依赖。

已退出Play，通过编辑器API保存006。最终Preparing主菜单、HP10/10、Gold0、Buff0、商店关闭，测试候选池与输入设备恢复。场景SHA256前后对照见 Protection.json。未修改美术、价格、关卡时长或资源配置。
