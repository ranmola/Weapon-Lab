# Task008B 关卡时长与Boss通关条件

2026-11-11。正式场景 WeaponLab_006，Unity 6000.4.10f1。

## 完成内容

15份 Assets/Data/Stages006/Stage01–15.asset 已通过 Unity SerializedObject 与 AssetDatabase 保存。普通关 duration 为45秒，第5、10、15关为120秒。StageManager 仍读取 StageConfig.Duration，StageHUD 从真实剩余时间格式化显示。出怪节奏字段未参与本轮赋值。

第5、10关合法击杀先执行原延期死亡信用，再进入5秒Loot。正常耗尽时间且玩家存活时，同样进入Loot，然后商店，由玩家确认继续。引用丢失或无合法死亡记录的异常退场仍失败。恰在零秒发生的Boss死亡不取得奖励信用，中途Boss关按超时通过，最终Boss关按超时失败。

第15关在Combat确认合法击杀后，保存本局及Loot阶段身份。StopAndClear清除Boss运行状态后，FinishLoot仍能验证过关来源，然后进入Victory。无合法最终击杀不能获得胜利。失败页对最终Boss超时显示“最终Boss挑战超时”。玩家死亡优先，重复完成请求被阶段状态拒绝。

超时沿用 EnterTransition(true) 和 EnemySpawner.ClearStage，通过 SuppressReward、RetireWithoutRewards 清理Boss及援军，保留已产生的合法地面掉落。RunLoot、EnemyKillReward 的一次性信用与Batch授权沿用原实现。

## 文件

- Assets/Scripts/Stages/StageManager.cs，结束条件、截止边界、最终击杀来源和失败原因。
- Assets/Scripts/Stages/StageConfig.cs，新配置默认45秒。
- Assets/Editor/Task006SceneSetup.cs，正式配置生成改用45/120秒。
- Assets/Data/Stages006 下15份正式配置，仅修改duration。
- Assets/Editor/Task008BVerification.cs，集中短Play夹具。
- Docs/DEVLOG.md 与本目录报告、原始检查。

## 验证

同一Play会话主批次38 PASS、1 FAIL，原文保留于KeyChecks.txt。失败由夹具在新局输入保护的同一帧请求设置造成，设置入口正确拒绝。随后只定点补查，TargetedChecks.txt 三项PASS，确认保护结束后Combat设置暂停，以及第5、10关超时不增加已启用战斗回收的计数。

实际覆盖15份时长、初始45/120秒、普通关到时Loot再Shop、第5和10关分别存活超时及提前击杀、延迟地面奖励只生成一次且钱包不直接入账、第15关击杀后Loot再Victory与超时失败、异常销毁失败、零秒击杀边界、同帧玩家死亡优先、设置暂停Combat及Loot、教程暂停Combat、主菜单清理。帧号与缩放时间见原始文件。

夹具通过反射进入指定关卡、缩短剩余时间或Loot余时，关闭无关射击、刷怪与Boss招式干扰，击杀使用EnemyHealth.TakeDamage公共接口。没有运行45/120秒自然时长，没有新增真实子弹碰撞或人工键鼠试玩结论。Loot入场值大于4秒后受控提前结束，未自然等待完整5秒。教程Loot暂停无法由正常首次教学时机触发，本轮验证其Combat暂停及设置Loot暂停。

代码编译检查无错误，运行Console无Error。既有API弃用警告未作批量清理。原奖励、拾取物和表现清理实现经过源码核对，本轮未逐个统计全部表现载体或额外重跑历史测试。

## 插件与收尾

实际读取并应用Unity Technologies unity-cli技能。CLI及Pipeline缺项，MCP恢复后使用editor/state、custom-tools、execute_code、refresh_unity、read_console、manage_editor。正式SO通过编辑器API配置，未安装依赖。

退出Play，保存正式配置及006，恢复Preparing主菜单、Gold0、HP10/10。测试临时修改的两项教程完成记录已按测试前状态恢复。最终场景无未保存修改。
