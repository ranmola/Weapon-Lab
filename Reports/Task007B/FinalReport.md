# 任务007-B 血量商店特殊 Buff

## 实现与入口

006已接入三种商品。数据位于 `Assets/Data/BloodShop/`，每种分别有 `<id>.asset` 与 `<id>-item.asset`。

| ID / 商品 | 效果与上限 | 每级支付 |
|---|---|---|
| lifesteal / 吸血弹头 | 实际伤害3% / 5%，2级 | 1最大HP |
| critical / 暴击核心 | 每弹10% / 20% / 30%，2倍伤害，3级 | 2当前HP |
| shield / 纳米护盾 | 每关一次，1级 | 2最大HP |

新商品权重沿用现有默认1。保留原候选池，过渡商品逐卡显示[测试]。护盾在购买后的下一次有效Combat补充，购买、启停和属性重算保留现有次数。阶段提示显示就绪/已消耗。

吸血与暴击参数随子弹发射快照保存，穿透沿用同一暴击结果。EnemyHealth.ApplyDamage返回实际扣血，过量伤害只计实际值。吸血小数由BuffManager累计，满血清空，治疗受当前最大HP、存活与局/阶段授权限制。旧局子弹在伤害入口失效。护盾抵挡后先提交0.75秒全局无敌窗口再通知。

购买复用ShopManager的终检、静默提交、锁、回滚与隔离通知。Buff快照增加治疗额度、护盾及补充身份，失败恢复武器冷却等已有状态。最大HP支付裁切当前HP，保留牺牲记录规则。

修改文件

- Buffs/BuffDefinition.cs、BuffManager.cs，Combat/WeaponStats.cs。
- Combat/PlayerAutoWeapon.cs、Projectile.cs、EnemyHealth.cs。
- Player/PlayerHealth.cs、Stages/StageManager.cs、StageHUD.cs、Shop/ShopUI.cs。以上均位于Assets/Scripts。
- 新增Assets/Editor/Task007BSetup.cs与Task007BVerification.cs。
- 更新WeaponLab_006场景接线和商店标题，新增六个SO资源及meta。
- Tests/PlayerHealthStandalone/UnityTestShim.cs补充无Buff组件的兼容stub，该独立工具本轮未执行。

## Unity插件技能与连接

实际读取并应用Unity插件的unity:unity-cli、unity:ui、unity:ui-ugui，以及CLI的Play Mode验证参考。复用既有uGUI层级和文字，检查到一个EventSystem和Canvas GraphicRaycaster。

当前shell的Get-Command找不到unity，默认用户目录的CLI路径也不存在，manifest与packages-lock没有com.unity.pipeline。因而无法执行CLI版本/更新检查或Pipeline命令。本轮Unity CLI调用数为0，按用户指定的缺项回退流程使用已连接Unity MCP，无额外安装或升级。

实际调用MCP的custom-tools/editor-state资源，以及execute_code、refresh_unity、read_console、manage_editor。通过编辑器API创建SO、配置引用并保存006。连接确认Unity6000.4.10f1、项目D:/unity/Weapon Lab、初始006已保存且未运行。最初出现一条MCP WebSocket未初始化警告，后续通道执行成功，最终Console无Error/Warning。

## 唯一一轮轻量验证

一次短Play会话，KeyChecks.txt记录9个断言全部通过。游戏实际推进3699帧、约8.704秒游戏时间。使用真实FixedUpdate和Trigger碰撞，未手动推进物理。

|关键项|实际结果|
|---|---|
|暴击真实命中|受控Random种子命中已配置的10%暴击分支，基础1变2，同一穿透弹分别对两个目标扣2 |
|吸血累计|两目标合计实际扣20，5%累计治疗1，HP5升6 |
|护盾与无敌|第2关补充护盾，真实敌人Trigger首次抵挡，窗口内保持HP6，超过0.75秒后降至5 |
|购买失败回滚|在AfterBuff注入一次异常，恢复HP8/10、牺牲0、等级/属性、护盾、0.200治疗额度及未售状态；之后正常购买成功 |
|新局重置|从非零治疗额度与已消耗护盾重开，三种等级/效果归零、护盾false、额度0、HP10/10，第1关新身份 |

同一会话还验证护盾支付2最大HP、暴击支付2当前HP，以及最大HP裁切至满血时清除小数额度。碰撞目标来自006生成器的普通敌人实例，临时生命40、速度0，隔离自动生成和接触，武器经TryFire入口受控发射。护盾步骤恢复实际接触传感器。商店使用真实商品配置的临时候选子集保证指定商品出现，前序计时和Loot用受控结束进入商店。

这些属于受控夹具和真实碰撞验证。人工鼠标/键盘试玩、自然概率统计、3%级实际累计、快速/Boss单独碰撞、散射独立暴击统计、整局和压力验收留到阶段验收。快速与Boss使用同一实际扣血接口。本轮没有执行历史整套回归，也没有发现本轮关键检查中的失败。

## 收尾与体验

最终退出Play，006已保存，HP10/10、Gold0、护盾false、治疗额度0、Missing Script0，商品配置及Buff目录校验通过。证据为FinalState.json和KeyChecks.txt。Protection.json确认所有原Data/Prefab资源SHA256一致，新增六个SO单独接入006，既有关卡、掉落、5秒拾取与难度数据保持原值。

打开006进入Play，点击开始。普通关结束经过5秒拾取后进入双商店，在血量店随机候选中寻找三种新商品，未出现可用血量店刷新。购买后继续下一关，暴击与吸血随射击生效，护盾由阶段提示显示。吸血在缺血时更容易观察，满血时清空待治疗额度。当前HP至少保留1、最大HP至少保留3。

已知遗留为上述待验收范围及CLI/Pipeline缺项，等待审核。
