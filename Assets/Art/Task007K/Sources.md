# Task007-K 素材来源与导入

提供的素材包目录为 `C:\Users\ranmola\Documents\Codex\2026-11-07\referenced-chatgpt-conversation-this-is-an\outputs\Task007K_AllMonsterFX`。本次复用用户已认可的Breacher样片及现成全怪物透明图集。没有新生成位图，也没有重新制作原角色。

运行资源只导入atlases内37张PNG与对应37份JSON。原始512帧、概念图、Blender及生成记录留在原包，来源文档为IntegrationGuide.md、manifest.json、AtlasIndex.json及source/*.json。

各PNG字节保持原样，导入前已存在不同内容时拒绝覆盖。Unity通过TextureImporter设置sRGB、FromInput Alpha、Alpha Is Transparency、Bilinear、Clamp、MipMap关闭、NPOT None、MaxSize2048及无压缩。无压缩为桌面初始保真选择，最终内存由运行报告记录。

不手工编辑.meta，不使用旧TextureImporter.spritesheet写入。当前Sprite数据提供器缺失，使用Default Texture2D及JSON精确元数据，运行时Sprite.Create每段仅缓存一次，材质共享。

Task007KSetup.Run为显式编辑器入口，可安全重试。它校验37段、16对象、全部帧rect与贴图边界、原始帧数、30fps和PPU，实际导入SHA256与尺寸写入Reports/Task007K/AtlasImport.json。