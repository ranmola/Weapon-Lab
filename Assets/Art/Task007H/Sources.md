# 007-H 动画资源来源

直接复用已定稿 PNG 像素，七项路径和 SHA256 见 Reports/Task007H/SourceSprites.json。玩家、普通、快速、精英来自 Task007GR3，三个 Boss 来自 Task007GR2。原绘制/生成来源继续以这些目录中的历史 Sources 记录为准。

本轮没有生成或补绘位图。AnimatedSpriteParts.shader 根据原贴图 UV 显示身体、左右驱动、左右装甲和炮管，各关节使用共同原图画布和原始 Sprite 轴点。关节隐藏区有 3.5% 贴图高度的重叠。ActorParts.mat 是共用 URP 材质。原 PNG、导入设置及 Sprite 元数据未编辑。

动画为程序驱动的独立视觉部件，不使用序列帧或 Animator。真实角色动作与输入、物理和战斗状态绑定。死亡载体仅复制显示状态并短时播放。火花继续使用 CombatPresentation 既有资源。

读取并应用 unity-cli 与 sprite-editor 技能。当前 CLI/Pipeline 和 SpriteDataProviderFactories 不可用，沿用 Unity MCP 编辑器 API。未安装依赖。
