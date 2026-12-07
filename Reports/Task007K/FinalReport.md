# Task007K 全怪物特效接入

2026-11-10，006已保存并恢复Preparing主菜单，退出Play，HP10/10，Gold0，活跃新特效0。

## 接入结果

16个Run007J生命Prefab接入37段透明动画，共918帧。逐段与逐对象对应关系见Mapping.md，实际成功播放次数见ClipCountsFinal.csv。全部37段均由真实业务事件触发过。

新增MonsterFXLibrary、MonsterFXPlayer、MonsterFXActor、MonsterFXDanger、MonsterFXProjectile，新增编辑器Task007KSetup与Task007KVerification。EnemySkill增加具体释放、冲刺、逃离与成功召唤的表现接点，EnemyDanger公开真实进度、落点与墙界裁切端点，EnemyProjectile接入飞行/接触/取消。EnemySpawner在登记完成和舱体交换成功后通知表现。Projectile记录真实命中点，EnemyContactDamage根据实际伤害或护盾结果触发接触效果，CombatPresentation在新效果成功接管后取消对应通用星形脉冲。

图集位于Assets/Art/Task007K/Atlases，来源见Sources.md。16个原Prefab增加MonsterFXActor，006增加唯一MonsterFX场景对象。原生前向与关节后坐继续由ActorAnimation计算，炮口效果在其更新后读取WorldPartForward。飞行亮头按逐帧白芯重心测量补偿到实际碰撞中心，保留原图集轴点。

酸液依据真实抛物线进度切换飞溅和0.75半径、2.5秒池面。激光依据真实端点逐帧缩放，活动宽0.35，原危险边界继续承担范围提示。三种蓄光按实际预警进度取帧。尘土停留世界地面，喷流跟随冲刺，独立死亡尘屑和原身体碎块各自回收。

## 生命周期与预算

按场景、RunId和PhaseId授权，死亡尘屑可在同局Combat/Loot完成短播放。循环在来源失效、危险区退场和阶段变化时停止。180载体上限，重要弹体/光束可优先淘汰低优先尘土，版本化句柄拒绝控制已复用载体。截图样本峰值25个，池分配25个，共用一种Sprite-Unlit材质。三次重开后活跃0，缓存数量稳定。

37张无压缩图集，源RGBA字节144818048。定点Play中Profiler逐贴图报告总计295322152字节，约281.64MiB。最终导入检查isReadable为false。未进行高怪量压力测量，桌面内存成本仍需人工性能验收。

## 实际检查与修复

首轮集中Play推进140.638缩放秒、36393帧。发现Unity脚本热重载恢复了built标记而字典为空，导致前半段特效请求被跳过。FirstPassChecks.txt保留初始缓存及13项动画覆盖FAIL。当前会话显式重建缓存后，只补查受影响的普通/精英效果，追加48.466秒、11619帧，最终37段覆盖齐全。

持久修复将缓存标记与统计状态设为NonSerialized，空配置时不提前标记完成，销毁后复位。重新进入Play只做19.151秒、4849帧的缓存和范围定点检查，自动建立37段/918帧，无反射重建。另合并同帧扇射炮口闪，避免三发叠放同一闪光。

本轮证据包括真实Trigger接触及护盾，真实自动子弹击杀与裂壳子机登记，酸池实际扣血，蜂巢光束HP10→9，零号双正交光束与后续轰击HP10→7。炮口横纵/左右翻转样本世界前向点积为1。失败召唤没有确认效果，源怪死亡取消弹体和危险区，设置暂停冻结游戏时钟及帧图，重开清空表现。

首轮蜂巢扣血计数为0，后续定点把玩家置于实际光束查询范围，补得真实扣血证据，原记录保留。受控样本使用跳关、固定位置、短CD、延长关内余时、低血治疗及接口伤害。自动子弹、敌方弹体与危险区查询实际推进，截图均来自Game View。自然成长通关与人工键鼠试玩待验收。

## 动态证据

- Captures/Task007K/NormalAndElite.gif，普通/精英接触、炮口、酸液、召唤及死亡样本。
- Captures/Task007K/BossFX.gif，破阵者、蜂巢和零号各招式片段。
- Captures/Task007K/BeamAndRecall.gif，定点光束与真实运金机逃离召回。

GIF逐帧来源列表随同保存，Frames.csv、CacheFixFrames.csv和ProbeFrames.csv保存实际帧号、缩放时钟及实时时钟。GIF为180ms采样帧合辑，原始30fps素材实际按游戏时钟播放。

## 插件、保护与待验收

实际读取unity-cli与sprite-editor技能及其验证/能力模板。CLI与Pipeline缺项，SpriteDataProviderFactories实际查询缺失，使用现有Unity MCP execute_code、refresh_unity、read_console、manage_editor和编辑器状态资源。TextureImporter配置sRGB、输入Alpha、透明边缘、Bilinear、无Mipmap、NPOT None、2048上限，元数据保持原JSON，通过Sprite.Create精确缓存。未手工修改meta。

297项场景/Prefab/数据保护基线，17项预期变化为006及16个Run007J Prefab，其余280项相同。005、Buff、商品及关卡数据哈希一致。场景和16Prefab Missing Script0，最终Console Error0。历史伤害、容量、奖励与商店结果引用Task007J-R，本轮未重跑整局。

尚待人工确认手绘效果强度、拥挤时可读性、炮口视觉接缝、全地图角落及长期内存。37段触发覆盖不代表穷举16对象每一招式及全部生命分支。未使用512源帧重打包，当前采用提供的运行图集。

用户撤回子智能体许可前，两名既有子智能体完成图集库/池和导入映射文件。收到禁止后已停止委派，后续修复、编辑器操作、验证和交付由主代理完成。
