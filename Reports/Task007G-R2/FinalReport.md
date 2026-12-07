# 007-G-R2 返工记录

## 状态

006已保存并退出Play，默认Preparing主菜单。已实施本轮资源及接线修改，当前视觉仍有下列可见差异，尚不能认定严格视觉验收完成。

## 实际修改

- Assets/Art/Task007GR2新增24项独立自然比例PNG及Sources.md。厚金币/血量柜台各带蓝图、工具、金币或医疗陈设，血量台座独立红色。保留可行走分层对象、原碰撞与交易入口。
- 独立近景头像、简洁生命框/徽章、窄Boss框、扁平结果卡、干刷胜负标题、双色按钮、带文字与磨损的油墨印章。
- 玩家、普通、快速、精英及三个Boss视觉子节点替换为青白/红橙/紫系手绘机械轮廓，物理根保持原配置。战斗地面使用独立CombatFloor。
- Assets/Fonts/NotoSansSC提供Noto Sans CJK SC Bold及OFL许可。GamePages、StageHUD、SceneShop、ShopUI增加显式字体引用，006配置时跳过OS字体覆盖，旧场景保留回退。
- ShopProductView分开显示真实图标、标题、等级、说明、支付及操作，去掉长指示线与重复旧键帽。SceneShop增加独立台座高亮和紧凑价格。CurrencyHUD/PlayerHealthHUD支持紧凑数值。
- ResultCards增加胜利“完成情况”标题。ReportSymbol为层叠/心电图形组件。设置新增中央板、暖色滑条及按钮样式。
- 编辑器辅助为Task007GR2Setup、Polish、Preview、Verification、DisplayCheck和Compare。场景/Prefab及导入均通过编辑器API配置，未文本替换序列化资源。

## 工具

实际读取unity:unity-cli、unity:ui、unity:ui-ugui、unity:sprite-editor及其模板、imagegen技能。Unity 6000.4.10f1，CLI/Pipeline缺项，沿用Unity MCP execute_code、refresh_unity、read_console、manage_editor。未安装升级。SpriteDataProviderFactories查询未发现，所有新增图采用Single导入，未调用旧spritesheet切片。image_gen参考原图逐件编辑生成，提示和来源在Sources.md。字体采用官方Noto发行，附带许可。

## 本轮验证

KeyChecks.txt保留一轮集中Play原始记录，4942帧、17.4255缩放秒。程序WASD经PlayerMovement接近商品，F购买并实际扣款、刷新旧商品失效、设置暂停/F拒绝、实体碰撞、F离店到第2关、菜单清理通过。资金、关末计时与Boss入口为受控夹具，未作自然成长试玩。

失败页首次夹具被护盾挡住，FAIL原文保留。随后DisplayCheck.txt定点复查，等待无敌结束后致死，失败页通过；胜利展示使用StageNumber=15后抓取终态快照，检查ResultStage=15通过。该胜利是展示夹具。后续仅补拍排版偏移，不重跑交易或历史回归。

Captures/Task007G-R2包含MainMenu、CombatHUD、ShopGold、ShopBlood、ShopOcclusion、Failure、Victory、Settings实际Game View。分辨率随Game View为1920×1080或3840×2160，统一16:9。Compare_*为同尺寸原图左/实际右；Detail_*包含柜台、提示、Boss条、卡片与印章。已打开原图、实际页和并排局部观察。

编译错误查询为0。历史工具有过时API警告，并记录一次MCP WebSocket警告；调用随后成功。设置搭建曾有MissingComponent/NullReference，修正添加组件方式及Graphic独立子对象后继续，未将失败写成成功。005/旧Prefab/Buff/商品/关卡资源哈希保持；Protection.json列出006及六个Run006敌人外观Prefab预期变化。

## 仍可见的偏差与未完成项

- 金币招牌标识仍为圆形字符，商品价格牌尚缺逐支付类型图标，刷新屏文字对齐与出口文字比例仍需按原图进一步校正。
- 浮层已有独立布局、薄金边和短角，但F区域缺原图黄色实体按钮/白键帽质感，商品高亮、浮层和玩家的空间关系还需精调。
- Boss头像仍为完整Boss缩图，生命填充端部仍为矩形。强化槽边框仍较直硬。近景玩家头像已替换，但HUD图标、数值间距与原图尚有差异。
- 结果页虽已改扁平卡和真实油墨章，但层叠/心电符号未在最终截图中清楚显现，标签边缘、卡片尺度和强化栏密度尚未完全匹配。当前展示夹具强化为空，新样本仍需展示实际拥有强化。
- 设置虽有暖色控件，勾选框与滑块完整定制质感仍不足。角色与地面为原图参考重绘，线条与细节仍有可见差别。

上述属于本轮视觉要求的剩余工作，当前版本应视为返工中，不据功能PASS宣布视觉完成。人工键鼠、不同窗口比例与最终视觉认可未执行。未重测整局、压力、历史成长或完整经济；其既有结果仅为历史记录。

## 操作入口

打开006进入Play，开始游戏；正常关末5秒拾取后进入双店，WASD靠近、F购买/刷新/出口，ESC设置。失败/胜利页面沿现有局身份重开或返回菜单。此次展示验证未改变商品资格、数值、关卡时长、掉落或战斗规则。
