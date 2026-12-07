# 007-G-R 资源来源与生成提示

内置 image_gen，以原概念图作为referenced_image_paths编辑参考。ShopAtlas、UIKit、BuffAtlas、Logo、Labels使用transparent_background=true；Floor为不透明。原始PNG复制进本目录，未做自动去底。真实透明像素统计见Reports/Task007G-R/Alpha.json。图集按实际图像尺寸3×3切片，Unity导入器禁用NPOT缩放，按Alpha包围区域裁切Sprite矩形，保留原像素和透明度。

原概念目录为C:/Users/ranmola/.codex/generated_images/01a1b58e-6d73-77a0-98e0-17daa2a6e363。引用的原始生成记录为C:/Users/ranmola/Documents/Codex/2026-11-07/referenced-chatgpt-conversation-this-is-an/outputs/WeaponLab_UI_Concept_Prompts.md。

## ShopAtlas.png

参考exec-6c46e98e-d79b-4bf9-b989-6ac2838a7091.png。

Produce ONE 3x3 equally spaced square-cell spritesheet on TRUE TRANSPARENT background, 1536 square. Extract/redraw exactly this chunky hand-painted industrial laboratory style. Each cell contains a COMPLETE isolated asset entirely inside cell with 8% transparent margin. Row1: amber kiosk frame and back-wall with BLANK sign and NO robot/counter; crimson kiosk frame and backwall BLANK sign NO robot/counter; amber mechanic vendor robot alone. Row2: medical vendor robot alone; complete thick round gold-rim pedestal including blank dark price plaque and ground shadow, NO item; tall refresh machine with circular arrow and blank price panel. Row3: wide amber-rim next-stage exit device with chevrons and blank label; thick full-width counter front slab with pipes; foreground laboratory tank and cables. No text, numbers, floors, UI or extraneous objects.

## UIKit.png

参考exec-6574998d-bff4-44ce-990d-7f9fc4ac5e6e.png。

Produce ONE 3x3 equal-square-cell transparent spritesheet, 1536 square. EXACT chunky hand-painted dark purple charcoal industrial UI style of reference with cream chipped bevels and subtle shadows. Each isolated complete asset fits its cell with 8% margin, NO text or digits. Row1: wide empty health-bar frame and portrait socket; wide stage badge with yellow hazard tabs; square empty buff-slot frame. Row2: wide yellow industrial primary button; wide dark industrial secondary button; wide dark gold-outline tooltip frame with EMPTY interior. Row3: red circular experiment termination stamp with flask symbol NO words; teal green success stamp with flask symbol NO words; cream gear icon in dark square frame. Keep interiors clear. True alpha background.

## BuffAtlas.png

参考exec-6574998d-bff4-44ce-990d-7f9fc4ac5e6e.png。

Produce ONE 3x3 equal-square-cell TRUE transparent spritesheet, 1536 square, isolated hand-painted chunky game upgrade icons matching reference. Each cell centered with 15% clear margin. Row1: cyan energized rapid fire coil; three golden projectiles scattering; silver drill tip with cyan ring. Row2: golden bullet cartridge damage; amber crosshair scope; red vampiric fangs and small heart lifesteal. Row3: orange explosive critical star; cyan shield; red medical heart capacity with white plus. No frames, no lettering, no numbers.

## Logo.png

参考exec-f4594e4e-7cc3-4bed-9466-e0c58463fade.png。

Extract/recreate ONLY the large WEAPON LAB artistic mechanical logo with its Chinese subtitle plaque 武器实验室 from this exact reference, preserving red/orange irregular painted letters, cream chipped edges, gears, bolts, hazard stripes. All surrounding laboratory, lamps, hanging parts and menu removed. Single complete horizontal logo centered on genuine transparent alpha background. No additional words.

## Floor.png

参考exec-6c46e98e-d79b-4bf9-b989-6ac2838a7091.png。

Create ONLY the empty laboratory room ground and distant perimeter wall plate in exactly reference style, 16:9. Remove both kiosks, vendors, players, pedestals, devices, all UI and all text. Retain muted blue-grey hand-painted floor panels, route paint, subtle cables at edges and warm pools of light left/right. Broad unobstructed walking area. No foreground objects. Opaque background.

## Labels.png

参考exec-f4594e4e-7cc3-4bed-9466-e0c58463fade.png。

Create ONE 3x3 equal square-cell typography asset atlas with genuine transparent background matching the exact hand-painted warm ivory brush-lettering of this reference. Every complete label centered in its own cell with generous transparent margins, no background frames. Row1: Chinese 开始游戏 ; Chinese 设置 ; Chinese 退出游戏 . Row2: yellow painted right-pointing selection arrow ; orange rough brush underline horizontal stroke ; large distressed crimson Chinese 实验终止 . Row3: large distressed teal green Chinese 实验成功 ; small warm ivory Chinese 本局失败 ; small warm ivory Chinese 本局成功 . Nine cells exactly; no other words. Crisp Chinese readable at game UI scale.

玩家、声音、金币基础图形继续使用007-F资源。菜单和结算的实验室背景继续使用007-G的独立背景板。新浮层指向三角为uGUI顶点几何，不使用位图伪造动态内容。曾生成的未引用Pointer.png已通过Unity资源工具清除。
