# 007-G-R3 视觉与场景装配交付

## 当前状态

WeaponLab_006已保存，退出Play，无未保存场景修改。默认进入Preparing主菜单，HP10/10、Gold0、商店关闭、空敌人和掉落。FinalState.json记录Missing Script 0、EventSystem 1、镜头4.8。

## 尺度与施工依据

实际打开四张批准概念、R2运行截图和本轮最终图，按1920×1080制作。ReferenceMeasurements.json保存原1672×941图的人工轮廓取样，Measurements_Combat.json记录游戏帧推进后的Sprite Alpha投影，阈值为Alpha>32，排除透明留白。人工参考测量存在轮廓取样误差。

|对象|原概念约占屏高|本轮实际运行|
|---|---|---|
|玩家|13.8%|13.02%，140.6px|
|Boss|28.7%|29.17%，315px|
|普通怪|9%|9.38%，101.3px|
|快速怪|约8–9%|8.33%，90px|
|精英|约15%|16.15%，174.4px|

战斗镜头从8.5调整为4.8，保持40×24地图与跟随/边界夹限。世界可见高度分别为玩家1.25、Boss2.8、普通0.9、快速0.8、精英1.55。Prefab已有根缩放纳入计算，避免把Boss根2倍重复放大。

地面改为2×2世界单位重复块，覆盖40×24；墙体、培养罐、箱体和带管线的边界部件各为独立对象。培养罐完整高度2.7、箱体1.1，位置沿真实竞技场边界布置。底部前景罐底座位于边界外，画面只看见其进入视野部分。原整房间图停止承担战斗地面。

商店保留5.5镜头，玩家Shop根比例从1.6改为1.1，约12.5%屏高。玩家实体碰撞宽0.8，Shop为0.88；根物理尺寸未随视觉单独放大。敌人原碰撞和伤害传感器保留，足部/接地阴影按新可见轮廓匹配。敌方碰撞体代表中心实体，外侧装甲属于视觉轮廓。

## 实际修正

- 玩家及普通、快速、精英重绘为三分之四姿态。ActorVisual对006使用uprightArtwork，停止整只身体平面旋转，独立WeaponAim接收射击方向；移动不会覆盖该瞄准。旧场景保留原默认行为。
- 两店上半部替换为无旧前沿的屋顶/背板；柜台、工具/医疗用品、店员仍独立。柜台与店员一起调整高度，并将店员排序置于背板之后、前板之前，修复补拍发现的头部被背板盖住问题。前板有匹配的独立碰撞。商品台保持通道可达。
- 金币/爱心招牌、六块价格牌支付图标、屏内刷新文字和出口文字接入原对象。当前/最大生命价格继续明确区分。
- ShopProductView单独负责商品气泡布局，SceneShop在structuredTooltip模式停止写气泡位置。气泡包含边框图标、标题、等级底签、真实说明、分隔线、支付图标、费用、黄色购买区和白色F键帽。短三角替换长线，台座单独高亮。接近气泡的玩家会触发保守下移避让。
- 生命槽与Boss槽使用独立圆角几何，黑色底槽、紫边、红/红橙填充和亮部。Boss近景头像按5/10/15实际外观分别配置，名称与槽内右端生命数值分开。新增LowHealthHUD运行图显示玩家1/10和Boss5/200附近的短填充。
- ConceptHUD统一拥有强化槽排列与等级基线。非空六强化样本显示真实等级，终态快照复用同一真实等级。拥有超过六项时自动收紧为一排，避免压住印章与按钮。
- 结算卡保留扁平深色底板，补齐可见层叠/金币/心电符号、描边黄色强化标签、油墨印章和独立双色按钮。胜利显示15/15、“完成情况”和成功标题/印章。
- 设置使用暖色滑轨、填充、圆角滑块与真实Toggle图形，保留音量/全屏/默认/暂停逻辑。主菜单沿原Logo、纵向菜单、箭头和笔刷下划线的构图保留，未重生背景。
- Boss冲刺预警侧宽根据当前BoxCollider2D世界投影计算，长度继续由原冲刺速度、时长及边界限制决定。授权、伤害、招式时序保持原逻辑。

## 文件与资源

新增Assets/Art/Task007GR3内13张参照生成PNG，以及原生ContactShadow.png，提示/来源见Sources.md。未覆盖R2素材。

新增RoundedPanelGraphic。修改ActorVisual、SceneShop、ShopProductView、GamePages、ConceptHUD、ReportSymbol。006场景与Run006的Boss05/Boss10/Boss15、NormalEnemy006、FastEnemy006、Elite006六个Prefab更新视觉节点与接线。

编辑器辅助Task007GR3Setup、Polish、Preview、Verification、Display、Compare用于实际导入/配置、短检查、测量和等比例比较。所有场景、Prefab、导入配置经Unity编辑器API执行。

## 插件与连接

实际应用unity:unity-cli、unity:ui、unity:ui-ugui、unity:sprite-editor及模板、imagegen技能，读取Play验证循环。Unity版本6000.4.10f1。CLI命令未在PATH发现，manifest无Pipeline，沿用Unity MCP execute_code、refresh_unity、read_console、manage_editor；未安装升级。

当前SpriteDataProviderFactories类型查询为空，按技能停止切片；已有切片引用保留，新图使用Single导入。位图编辑使用内置image_gen，透明项保留Alpha。动态中文继续使用随项目携带的Noto Sans CJK SC Bold及其OFL许可，不运行时统一覆盖字体。

## 本轮实际检查与证据

KeyChecks.txt保存一轮集中功能检查，12663帧、20.7682缩放秒。程序WASD经正常PlayerMovement移动，F完成一次真实报价购买，刷新旧商品身份失效，设置暂停/F拒绝，实体侧后方碰撞，F离店到第2关，恢复战斗镜头，终态和菜单清理均通过。ShopOcclusion.png来自该轮真实行走。

首轮测量工具把无父节点的Renderer当作子节点访问，尚未执行购买就中止，InitialMeasurementFailure.txt保留原FAIL。补上根节点保护后继续未完成的检查。此后只进行显示补拍，修正店员排序、气泡/键帽、强化等级基线和血槽，不重跑购买、关卡或历史回归。实际共一次中止的测量会话、一次完整功能会话、四次短显示补拍。并非仅一次进入Play。

DisplayCheck.txt记录定点显示样本。CombatHUD含正常启用的自动攻击、实际子弹、Boss、普通/快速/精英组件、预警和地面金币。生成器短暂恢复正常运行约4秒，展示敌人的摆位及Boss低追踪速度属于夹具，正常移动输入证据来自集中功能会话。Boss从200降至截图所示部分生命来自该阶段实际自动武器碰撞；LowHealthHUD随后用公开生命接口制造低血量显示。额外金币掉落使用RunLoot当前批次授权载荷。

血量/金币/强化、关末计时、直接进入Boss与敌人摆位属于受控展示。胜利页为一致的15/15展示快照，未进行自然15关通关。人工键鼠、多窗口、长局和压力检查未执行。历史交易与关卡证据沿用原报告，未冒充本轮重新验证。

最终常规运行Console查询Error/Warning均为0，编译Error 0。Protection.json共148项，141相同、7项为预期修改，即006和六个Run006敌人视觉Prefab。005、商品、Buff与关卡SO及其余Prefab哈希相同。游戏规则、经济与关卡时间未调整。

## 截图与视觉对照

实际运行图均1920×1080，位于Captures/Task007G-R3。

- CombatHUD、LowHealthHUD。
- ShopGold、ShopBlood、ShopOcclusion。
- MainMenu、Failure、Victory、Settings。

Compare_Combat/Shop/Main/Result为原图左、实际右。同页缩放保持比例；Detail_Health/Boss/Counter/Bubble分别使用各自原始裁切宽高比，在固定面板中留黑边，已打开并排检查。Preview_*仅为编辑器预览，单独命名。

主要比例、组件与实际操作入口已经落实。仍有可见差异，原图的不规则描线和磨损密度更丰富，当前圆角原生框线更规则；商店屋顶/立柱和柜台道具的个别轮廓仍与原像素不同；地图内场依据大地图重复铺设，设备不会随镜头保持在概念图固定屏幕位置；Boss预警采用真实碰撞投影轮廓，未绘入概念图中的装饰性警告文字；战斗与商品组合使用当前真实数据。

最终视觉认可待用户审阅。未将功能PASS视为原画视觉认可。

## 体验入口

打开006进入Play，从主菜单开始。正常关末5秒拾取后进入可行走双店，WASD靠近、F购买/刷新/下一关，ESC设置。胜负页沿现有局身份重开或返回菜单。收尾为空局Preparing、HP10/10、Gold0、商店关闭，无测试常驻对象。

## 用户截图反馈后的文字排版修正

第一张反馈按用户澄清只调整金币图标/数值间距，生命值排版保持。本次将金币数值与图标留出约16px间隔，增加数值区域宽度并对齐视觉基线。设置标题和三个功能按钮全部收进同一底板，三个按钮横向排列，标签按按钮内边距自适应，修正旧310宽标签超出按钮本体的问题。六块价格牌调整字号/基线并显示完整当前生命或最大生命支付。刷新标签改为屏内伸展居中，出口文字缩小并移入箭头右侧牌面。

通过Unity MCP execute_code配置和保存006，refresh_unity编译、read_console检查、manage_editor进入/退出Play。只进行本次显示检查，322帧，EventSystem继续和返回菜单均通过，最终Console0 Error/Warning。未修改生命条排版或玩法。实际图在Captures/Task007G-R3/LayoutFix/Settings.png和ShopAndGold.png，记录LayoutFix.txt。退出Play后HP10、Gold0、006无dirty。保护记录保留Protection_BeforeLayoutFix.json和AfterBeforeLayoutFix字段。

## 后续反馈修正 — 按参考图4排列金币

HUD金币移至生命槽下方与头像右侧，字体暖白，按可见字形与图标中心对齐。新增006专用ShopLetteringLayout，价格牌图标和文字作为组合居中，刷新屏按实际生成字形居中。生命条及其数值排版保持。本次短Play310帧，继续/菜单事件通过，Console0 Error/Warning，截图更新LayoutFix/ShopAndGold.png，已查看实际画面。未重新运行战斗/历史回归，人工键鼠仍待用户试玩。

### 刷新屏／出口最后居中修正

用户要求刷新两行文字参照指定截图，出口整体居中。新增绘制屏幕与牌面图像锚点，ShopLetteringLayout按实际图像锚点投影并按文字包围盒对齐。319帧显示补查通过，Console0 Error/Warning，实际局部截图为LayoutFix/RefreshCentered.png与ExitCentered.png。退出Play并保存006。

### 商品描述简化反馈

九种Buff静态描述统一改为简短无数值效果句，详情及原文保存在ShortDescriptions.json。修改范围为这些资源的description与006描述文字排版，不涉及等级/价格/效果参数。字号19，图标右侧与名称、等级左对齐，取消自动缩小。实际显示截图Captures/Task007G-R3/LayoutFix/ShortDescription.png。短Play查看通过，Console0 Error/Warning，退出Play。
