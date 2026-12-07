# 007-G-R3 资源来源与原始提示

内置 image_gen，按四张批准概念图局部编辑参考逐项制作。原图目录 C:/Users/ranmola/.codex/generated_images/01a1b58e-6d73-77a0-98e0-17daa2a6e363/ 。各PNG Single导入，透明项保留真实Alpha。

## FloorTile.png

参考 exec-6574998d-bff4-44ce-990d-7f9fc4ac5e6e.png

Reconstruct only one seamless repeating square patch of the CENTRAL EMPTY FLOOR in this reference. Slate blue dark desaturated plates, chunky black hand-drawn seams, tiny scratches. THREE modest plate divisions across, subtle handpainted flat shading. No walls, devices, characters, shadow from objects, UI or text. Top-down floor plane, perfectly tileable on all edges. Match exactly reference palette and linework. ONE standalone production asset in its own natural proportions. Opaque seamless texture.

## Wall.png

参考 exec-6574998d-bff4-44ce-990d-7f9fc4ac5e6e.png

Isolate/reconstruct ONE horizontal modular laboratory boundary wall segment from reference top edge, chunky slate charcoal wall blocks, conduits and one warm yellow warning light. Three-quarter topdown game environment perspective. Wide 4:1 natural proportions. No floor beyond a small contact shadow, no characters, no UI. ONE standalone production asset in its own natural proportions. Genuine transparent alpha background.

## Tank.png

参考 exec-6574998d-bff4-44ce-990d-7f9fc4ac5e6e.png

Isolate the cylindrical CYAN CULTURE TANK from bottom-right of reference, reconstruct complete standing tank with thick purple charcoal bands, cyan glass, little floating skull specimen, pipes, short contact shadow. Match thick ink hand-painted linework exactly, three-quarter overhead game prop. No background/floor/UI. ONE standalone production asset in its own natural proportions. Genuine transparent alpha background.

## Crate.png

参考 exec-6574998d-bff4-44ce-990d-7f9fc4ac5e6e.png

Extract ONE squat charcoal-purple laboratory crate from lower-left reference, yellow hazard corners, thick irregular black ink lines, cel-shaded handpainted three-quarter overhead perspective, full standalone object and contact shadow. No floor or UI. ONE standalone production asset in its own natural proportions. Genuine transparent alpha background.

## Player.png

参考 exec-6574998d-bff4-44ce-990d-7f9fc4ac5e6e.png

Extract/reconstruct the small CYAN WHITE PLAYER MECH at bottom centre of this exact image. Match three-quarter overhead FRONT-facing upright squat robot, chunky shoulders and visible face/chest, little feet, small barrel pointing upward. Preserve exact contour, thick dark ink lines and simple hand-painted cel shadows. NOT direct overhead, NOT realistic, NOT slender, no UI, no ring. Isolated complete character facing viewer. ONE standalone production asset in its own natural proportions. Genuine transparent alpha background.

## Normal.png

参考 exec-6574998d-bff4-44ce-990d-7f9fc4ac5e6e.png

Standalone ordinary RED ORANGE enemy robot matching reference's small mechanical enemies. Squat spherical helmet, red orange charcoal, tiny legs, aggressive face. Same three-quarter overhead front view, thick irregular ink contour, flat cel shadows, no realistic rendering. Full character, no floor/UI/health bar. ONE standalone production asset in its own natural proportions. Genuine transparent alpha background.

## Fast.png

参考 exec-6574998d-bff4-44ce-990d-7f9fc4ac5e6e.png

Standalone fast ORANGE mechanical enemy matching the reference's small orange units. Lightweight angular orange helmet, narrow sharp shoulders and little feet, alert bright eyes. Three-quarter overhead front view, thick ink outline, restrained flat handpainted shading. No UI, background or health bar. ONE standalone production asset in its own natural proportions. Genuine transparent alpha background.

## Elite.png

参考 exec-6574998d-bff4-44ce-990d-7f9fc4ac5e6e.png

Extract/reconstruct the purple HEAVY ELITE at right of this reference. Stocky broad purple armored robot with gold trim, two feet, visible snarling mechanical face, thick chunky forearms. Preserve three-quarter overhead upright stance and thick ink cel-shaded linework exactly. Isolated whole character, no UI/no healthbar/no floor. ONE standalone production asset in its own natural proportions. Genuine transparent alpha background.

## BossPortrait.png

参考 exec-6574998d-bff4-44ce-990d-7f9fc4ac5e6e.png

Extract and enlarge ONLY the HEAD PORTRAIT in the circular boss HUD at top-centre reference. Close-up red charcoal armored horned ram-mech face, frontal, crimson visor, warm orange rim. Face fills 90% of canvas, crop at neck. No whole body, no frame, no numbers or text. Exact thick ink handpainted style. ONE standalone production asset in its own natural proportions. Genuine transparent alpha background.

## GoldUpper.png

参考 exec-6c46e98e-d79b-4bf9-b989-6ac2838a7091.png

Reconstruct ONLY the left GOLD SHOP's roof, blank amber signboard, side supports and dark back wall, from this reference. SAME outline/perspective as reference, warm spotlights. REMOVE ALL counter ledges, countertops, front panels, vendor, tools/coins/items and floor. Bottom half should be open/transparent with only side supports. This will receive an independent counter in front. No lettering or icons. Wide 2:1 natural asset. ONE standalone production asset in its own natural proportions. Genuine transparent alpha background.

## BloodUpper.png

参考 exec-6c46e98e-d79b-4bf9-b989-6ac2838a7091.png

Reconstruct ONLY right BLOOD SHOP roof, blank dark-crimson signboard, side supports and dark back wall, from reference. Same exact contour/perspective, red spotlights. REMOVE ALL counter ledges, countertops, front panels, vendor, medical props and floor. Bottom half open/transparent except side supports. Separate counter will be installed in front. No lettering/icons. Wide 2:1 asset. ONE standalone production asset in its own natural proportions. Genuine transparent alpha background.

## 补充资源

BossPortrait10.png、BossPortrait15.png 由内置image_gen参考Task007GR2对应Boss图，分别提取中央环形核心、紫金角盔头部，要求近景填满画布90%、相同粗描边与真实Alpha，无身体、框体或文字。原图已打开检查后生成。

ContactShadow.png由Unity编辑器Texture2D生成64×32径向衰减黑色椭圆，作为工程原生接地阴影。RoundedPanelGraphic为原生uGUI圆角槽、按钮和边框，未用同一按钮位图替代不同部件。ReportSymbol复用原生几何符号并补齐CanvasRenderer。

Sprite DataProviderFactories在当前加载程序集查询为空，按sprite-editor技能停止切片操作。已有图集子资源引用沿用，新资源均Single导入。本轮未使用TextureImporter.spritesheet，也未安装或升级依赖。
