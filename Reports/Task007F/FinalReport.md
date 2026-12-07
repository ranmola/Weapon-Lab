# 007-F 第一版美术与战斗反馈

## 完成内容与入口

006采用深色实验室地板、青白玩家、红橙普通/快速怪、紫色精英，以及冲刺、环弹、组合三种Boss外观。角色图像保留真实Alpha，显示放在Visual节点，原根的移动、碰撞、生命、伤害和目标识别组件继续使用。显示尺寸依据原碰撞体与图片不透明区域计算。原占位Renderer关闭显示，仍保留Boss阶段颜色载体。金币为金色徽片，血包为绿色医疗标识，玩家长条弹与敌方菱形弹通过形状和颜色区分。

复用现有中文uGUI，统一主菜单、设置、HUD、Boss条、双店、结果页的色彩、文字、按钮状态与边框。两店分别使用琥珀/暗红卡片，增加Buff图标，保留测试商品标识、当前HP/最大HP支付文字，常见售出/满级/资源不足原因显示中文。所有装饰Image关闭raycastTarget，继续使用原ShopInteraction身份绑定与单一EventSystem。

体验方式为打开WeaponLab_006进入Play，主菜单开始，正常战斗与移动拾取。关末5秒拾取后进入双店，ESC或设置按钮控制音量。临时验证没有改变经济、关卡时间、敌人耐久或生成曲线。

## 文件与资源

- 新增运行脚本 Combat/ActorVisual、BoltVisual、CombatPresentation、PresentationPulse，Shop/UIButtonFeedback。
- 修改 EnemyHealth、PlayerAutoWeapon、PlayerHealth、RunLoot、BossAttack、ShopManager、ShopUI、ShopInteraction，增加可选的成功结果表现调用与商品显示。
- 新增 Editor/Task007FSetup、Task007FVerification，均需显式调用，没有自动执行入口。
- Assets/Art/Task007F保存7张生成角色PNG、地板/金币/血包/两种子弹/脉冲/9个Buff图标、闪白Shader与2个材质、12个WAV。
- 新增Run006/PlayerBullet.prefab，006武器改用独立资源。修改Run006六个敌人/Boss及EnemyBullet的视觉，Loot007两个物品的视觉，006场景保存表现组件与UI接线。

完整生成提示与来源位于Assets/Art/Task007F/Sources.md。内置image_gen逐张生成七个角色，透明参数开启，原始输出复制到项目。其他简单图形由Texture2D编辑器API生成。音效为本轮自制22050Hz/16bit单声道扫频/噪声包络合成，没有外部录音采样。视觉/音效未使用游戏随机流。

## 接线与生命周期

CombatPresentation按Scene注册，只有006配置该组件。可选表现调用捕获异常，避免影响业务。射击在整轮子弹生成后触发一次主音，命中/死亡由EnemyHealth有效伤害与真实死亡路径驱动。PlayerHealth分别提交Hurt和Shield，独立于生命支付。RunLoot在资源、物品与统计提交后发拾取表现。ShopManager成功提交后发购买提示，失败请求及禁用卡片指针反馈使用Denied。BossAttack预警及第二阶段切换发独立提示。

ActorVisual使用专用闪白材质，恢复时读取根Renderer的常态/阶段颜色。弹体视觉朝向不旋转刚体。Trail与世界脉冲使用缩放时钟，UI消息使用非缩放时钟。脉冲有0.16–0.32秒寿命及64个上限。声音使用8个AudioSource，共用AudioListener.volume，射击限频0.09秒，其余同类0.055秒，战斗音随暂停暂停。新RunId、返回菜单、失败/胜利及组件退出清理效果与声音。

## 工具与环境

实际读取Unity Technologies插件unity-cli、ui、ui-ugui，以及imagegen技能。Unity6000.4.10f1，MCP连接Weapon Lab，执行前006已保存且非Play。shell未找到unity，manifest没有com.unity.pipeline，未调用CLI、未安装升级。

实际MCP工具为execute_code、refresh_unity、read_console、manage_editor。场景、Prefab、材质、导入器、音频资源导入和uGUI配置均经编辑器API，C#与报告使用文件工具。没有场景/Prefab序列化文本替换。

## 一轮集中检查

原始结果为Reports/Task007F/KeyChecks.txt。一次Play会话完成集中检查，主段实际推进1790帧、3.964缩放秒。受控进入Boss和商店，隔离额外生成与敌人接触干扰，血包概率临时100%后恢复5%，资金与护盾为验证夹具。此轮不属于正常成长试玩。

|类别|实际结果|
|---|---|
|真实物理|自动射击及实际子弹碰撞击杀普通敌人，至少3次Shot/Hit及一次Kill反馈|
|正常输入与真实Trigger|临时Keyboard通过WASD移动，拾取2金币和1血包，Gold/Health各一次，HP恢复10|
|生命接口|护盾抵挡与实际扣血反馈分别触发，HUD和角色提示接入|
|UI事件|主菜单开始、设置开启/关闭、滑条0.24应用主音量、一次商品购买与售出同步|
|Boss真实碰撞|05仍能被自动武器命中，截图为197/200，预警与图形血条可见|
|清理|在效果与声音活动时重开及返回菜单，ActiveEffects/PlayingVoices均归零|
|音频触发|AudioSource报告Playing，音量统一受AudioListener控制，实际听感未确认|
|静态|七张生成图均存在透明像素，Shader无编译消息，相关Prefab Missing Script为0，单EventSystem|

Cue主段计数为Click4、Shot6、Hit6、Kill1、Hurt2、Shield1、Gold1、Health1、Purchase1、Warning1。Denied与Phase为0，本轮未动态触发这两条表现。最后静态发现血包旧白色装饰仍显示，单独停用，仅检查受影响资源，当前只有Medkit Renderer启用。

三张图片均为实际ScreenCapture Game View，分辨率1100×619，位于Captures/Task007F。MainMenu.png为主菜单，BossCombat.png包含实际Boss受击、血条与方向预警，DualShop.png为双商店。第一次商店截图落在受伤闪屏期间，已在同一Play会话内清除瞬态并补拍，未重跑集中检查。生成图与Game View分别保存。

## 问题、保护与收尾

编辑器Setup曾依次出现泛型组件空引用判断、图片Multiple导入无Sprite、拾取物Renderer实际位于子节点三个问题。修复为Unity显式空判断、Single导入及按真实子节点配置后完成保存。失败尝试没有覆盖原006场景，Prefab逐项保存的部分通过幂等配置继续完成。没有无限重试。

无Git，Protection.json保存148项前后对照，136项一致、10项预期修改、2项新PlayerBullet及meta。005、原Combat/Run005等Prefab、所有Buff/商品/关卡配置保持原哈希。旧报告保留。006当前SHA256为835AD4E78EB54E140D8752CFBB8645E1C5EB05E50B623AD86B63A6A178845163。

编译无Error，首次重编译可见项目旧式Unity查找API弃用Warning，未将其写作运行时错误。集中Play清空编译日志后常规Console为0 Error/Warning，收尾编译无Error。FinalState.json确认退出Play、006无dirty、主菜单、HP10/10、Gold0、Missing Script0、单EventSystem。临时Keyboard、主音量偏好、runInBackground、血包概率与夹具均恢复。

## 待人工确认

实际音量、音色舒适度及高密度战斗混音，真实键鼠与不同窗口/DPI可读性，七种角色的长期辨识度均需人工试玩。本轮仅05进行动态Boss表现检查，10/15和快速/精英外观完成静态资源接线；第二阶段变色恢复、拒绝购买提示、胜负页面样式未逐项动态验收。穿透/散射压力、完整15关与长局性能留阶段验收。没有据此宣称听感或整局验收通过。
