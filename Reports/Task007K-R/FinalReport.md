# Task007K-R 动作与特效返工报告

2026-11-10。16个生命对象和37段效果已完成本轮实现、连续录制与逐项对照，提交用户视觉验收。主要验收项为动作、挂点、遮挡、比例与节奏，朝向按用户最新意见作为次要项。

## 本轮修正

地面烟尘、池面、落地和能量圈采用演员SortingLayer与相对排序。后部喷流由机体遮挡，局部火花位于前景。角色单位改取source.sprite.bounds.size.y经过Source Transform的世界长度，替换会随姿态变动的包围盒尺寸。各弹型和酸滴按ReferenceBindings独立比例缩放，亮头补偿继续对齐实际碰撞中心。

动作新增具体招式身份和真实阶段进度。16类角色分别接入前顶、快跑挥锯、站稳后坐、储液罐与喷嘴、开壳、下压放电、重装冲姿、开甲、工具组装、双环反转、钱袋摆动和撤离。子机拆成4部件，舱体拆成3部件。死亡载体增加逐角色关节失力、护板剥离、短脚散架、核心熄灯和重型跪落。运金机撤离使用独立上收载体，并显示末秒闪灯。

破阵者读取认可源工程导出的96帧根姿态、履带和双臂曲线，重映射到真实预警、冲刺与恢复。后喷流、履带底烟、两个独立通风口、三次世界扬尘与两组刹车烟形成组合。移除半血时双重排气。

蜂巢瓣片顺序展开和反冲，投舱部件改为真实舱门角色，半血外环具有持续展开状态。零号增加两块独立胸甲，过热时打开，蒸汽从通风部位发出，十字预警合并中央蓄能。工程机焊点最终绑定钻头工具端。

修改集中于ActorAnimation、ActorAnimation.Identity、AcceptedBreacherPose、ActorDeathVisual、MonsterFXActor/Danger/Projectile/Player/Reference及少量只读EnemySkill/EnemyDanger表现数据。CombatPresentation增加兼容的撤离载体选项。Task007KRSetup通过编辑器API保存分件和Prefab，Task007KRVerification负责受控录制。完整旧文件变化见ChangedFiles.txt，新资源来源见Assets/Art/Task007KR/Sources.md。

## 运行与画面证据

主集中会话推进161.867缩放秒、9758帧，程序检查75 PASS、0 FAIL，37段均通过真实事件播放。源怪死亡取消、失败召唤、暂停冻结、阶段切换与三次重开清理均有记录。主批次播放345次，丢弃0，峰值25载体。

首批若干片段约23fps，随后按缺口补录，短挥击、开舱、死亡、冲刺与轰击等关键段达到40–44fps游戏时钟采样率。补录包含缺少的移动、Boss公共伤害死亡、胸甲/舱门和最终挂点。保留首批全部帧与统计，未把视频输出30fps当作原始采样率。

采用实际1920×1080 Game View直接编码，移除上一轮RenderTexture缩放导致的提亮。原始PNG与JPG每通道平均误差约1/255，MP4解码帧与其输入JPG误差也约1/255。短片按记录的缩放游戏时钟重采样为30fps原速播放。录制使用受控captureDeltaTime，结束恢复0，视频为无音轨画面证据。

- Captures/Task007K-R/Ordinary.mp4，普通怪、子机、舱体与运金机。
- Captures/Task007K-R/Elites.mp4，精英动作、局部特效与装甲死亡。
- Captures/Task007K-R/Bosses.mp4，三个Boss招式、阶段、舱门、胸甲和死亡。

VideoPlan.json记录每个章节的源帧及游戏时间。所有原始Frames和分批CSV保留。Comparisons目录包含16对象对照，破阵者使用认可源PNG的冲刺同阶段，工程机采用组装阶段，零号采用过热阶段。对照仅裁切、等比归一和必要镜像，完整正式镜头原图同时保留。

本轮以受控生成、位置、短CD、余时和公共伤害夹具覆盖画面。裂壳末次自动子弹击杀、敌方真实弹体和范围效果继续运行。三Boss死亡补录由公开受伤接口触发。自然关卡通关及人工键鼠手感沿用待验收状态。

## 完成表与可见差异

ObjectCompletion16.md记录全部对象的动作与运行章节。EffectCompletion37.md记录全部37段的校正与入口。功能计数用于检查遗漏，最终视觉认可由用户决定。

与源演示仍可见的差异主要是部分部件接缝、胸甲切片边缘、尘屑微观形态与位置。正式游戏使用实际碰撞、玩家遮挡和受伤叠层，背景构图与演示舞台也不同。上述差异在原速片段与对照图中保留，未将本轮程序PASS写成用户美术验收通过。

## 工具、保护与收尾

实际读取并应用Unity Technologies的unity-cli、sprite-editor技能。CLI/Pipeline及Sprite数据提供器缺项，沿用Unity MCP execute_code、refresh_unity、read_console、manage_editor和编辑器状态资源。分件PNG、TextureImporter、Prefab和场景均通过编辑器API保存，meta由Unity生成。本轮独立执行。

使用已有Blender5.2.3只读打开53个源场景，并生成原速视频。首次导出遇到新版media_type设置问题，设为VIDEO后完成。中间问题保留于ToolIssues.txt。没有安装或升级依赖。

296项保护基线中24项预期变化、272项一致。005/006场景、关卡数据、商品与Buff数据哈希一致。Prefab变更集中在死亡时长和新增分件。最终Console Error0，Missing Script0，006已保存，退出Play，Preparing主菜单，HP10/10、Gold0、活跃新特效0。最终状态见FinalState.json。
