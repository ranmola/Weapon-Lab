# Task008A 新手图文教程

2026-11-10，完成 006 首次开局一页、首次商店两页教学。正常进入 Play 后点击开始游戏即可体验。两个记录已恢复测试前的缺失状态，用户下一次实际新局仍会看到教程。

## 实现

- TutorialGuide 负责三页内容、独立标注、前后翻页、确认和完成记录。TutorialNavigation 在按下时捕获页面身份，拒绝旧页或旧局回调。
- StageManager.Tutorial 负责模态身份、Run/Phase/Shop Session 归属、暂停恢复和关闭当帧及下一帧输入阻断。新局切换完成、商店与布景就绪后同步打开，首次操作及计时尚未推进。退出、死亡或换局撤销旧模态，防止错误恢复时间倍率。
- PlayerMovement、GamePages、ShopInteraction 和 StageManager 的交互授权接入阻断。SceneShop 与 ShopManager 沿用既有 CanInteractWithShop 终检。
- 只在最终“知道了”后保存 WeaponLab.Tutorial.Combat.v1 或 WeaponLab.Tutorial.Shop.v1。Next、显示、禁用和死亡均不标记完成。
- 已有 ProgressionCanvas 下增加 Tutorial008A，复用单一 EventSystem、中文字体和按钮资源。全屏遮罩及排序独占鼠标。三页正文采用任务指定文本。

## 文件

新增 Assets/Scripts/UI/TutorialGuide.cs、TutorialNavigation.cs、Assets/Scripts/Stages/StageManager.Tutorial.cs、Assets/Editor/Task008ASetup.cs、Task008AVerification.cs、Assets/Art/Task008A/Combat.png、Shop.png、Sources.md 及 Unity 生成的 meta。

修改 Assets/Scripts/Stages/StageManager.cs、GamePages.cs、Assets/Scripts/Player/PlayerMovement.cs、Assets/Scripts/Shop/ShopInteraction.cs、Assets/Scenes/WeaponLab_006.unity 与 Docs/DEVLOG.md。

## 插件和连接

实际读取并应用 Unity Technologies unity-cli、ui、ui-ugui 技能。Unity 6000.4.10f1。当前 PATH 无 Unity CLI，项目无 Pipeline，采用现有 Unity MCP 和 Editor API。未安装或升级依赖。

实际调用 editor/state、execute_code、refresh_unity、read_console、manage_editor。通过 MCP 配置 Canvas、组件引用、导入设置和场景保存，控制 Play 并执行验证。文件工具用于脚本、报告和哈希。中途一次刷新被自动审批服务的额度错误阻止，恢复后同一刷新成功。测试工具编译期 GetOffers/Id 名称错误已修正，最终无编译错误。

## 本轮证据

KeyChecks.txt 保存集中短 Play 的 27 PASS / 0 FAIL 及帧和时钟数据。覆盖首次开局和首次进店、前后翻页、暂停、虚拟键盘 W/F/ESC、背景按钮与业务入口阻断、遮罩 Raycast、关闭恢复、首次记录独立、存储读回、过期导航、禁用、死亡与回菜单清理。进店使用受控加速的原阶段结算与 Loot 退出，没有运行完整普通关。

验证使用 EventSystem 事件派发和 Input System 虚拟键盘，游戏帧确实推进，暂停期间缩放时钟及关卡时间保持。PlayerPrefs.Save 后读回，并逐键恢复测试前的存在状态和值，其他偏好未修改。未实际重启 Unity 或独立安装包验证跨进程读回。

主会话后图片视觉检查发现 NPOT 导入缩放和刷新提示裁切，定点修正后另开视觉复查会话，仅重新采集页面和检查较小分辨率，未重复业务测试。最终实际 Game View 图片位于 Captures/Task008A。

- 01_Combat.png，1920×1080，实际项目冲刺画面及独立 WASD/箭头。
- 02_ShopPurchase.png，1920×1080，当前商店商品与两种生命支付牌面，独立 F 购买提示。
- 03_ShopRefresh.png，1920×1080，两店刷新装置高亮与完整 F 刷新提示。
- 04_Small1366.png，1366×768，卡片、正文、两枚页点及导航均可见。

## 保护和收尾

ProtectionBefore.json 与 ProtectionAfter.json 记录 005/006 两个场景的实际哈希。005 一致，006 是本轮预期修改。未建立全项目素材哈希基线。保留既有商品、Buff、关卡和战斗配置。

最终退出 Play，006 已保存，默认进入主菜单，Gold 0、HP 10/10、商店关闭。两教程键恢复原缺失状态，Game View 恢复 1920×1080。Play 会话 Console 检查无 Error/Warning。最终再次编译后可见项目既有查询 API 弃用警告，编译错误为零。

## 待人工确认

真实键鼠操作手感、阅读速度和视觉认可仍需用户体验。未重跑整局、历史回归或压力测试。战斗图片复用当前项目既有受控帧，商店图片在本轮重新拍摄，均非概念图。

