# Task007F 素材来源与提示词

七张角色位图使用内置 image_gen 工具生成，transparent_background=true。每项单独生成，原始输出复制到项目，未进行去底或重新合成。Alpha 统计见 Reports/Task007F/Alpha.json。

## Player.png

Use case: stylized-concept. Asset type: single game sprite for an orthographic top-down 2D sci-fi laboratory survival game. Subject: compact armored combat drone, cyan-white plates, dark joints, clearly visible twin shoulder armor and forward gun barrel, nose pointing straight UP. Crisp restrained hand-painted hard-surface game art, clear silhouette readable at 64 pixels. EXACT overhead view, no perspective, no ground plane, no cast shadow outside body. Centered single complete robot with generous transparent margin, square canvas. No text, no label, no border, no extra objects. Genuinely transparent alpha background.

## Normal.png

Use case: stylized-concept. Asset type: single game sprite for an orthographic top-down 2D sci-fi laboratory survival game. Subject: stocky red-orange hostile robot, clawed side armor, bright red reactor, nose pointing UP. Crisp restrained hand-painted hard-surface game art, clear silhouette readable at 64 pixels. EXACT overhead view, no perspective, no ground plane, no cast shadow outside body. Centered single complete robot with generous transparent margin, square canvas. No text, no label, no border, no extra objects. Genuinely transparent alpha background.

## Fast.png

Use case: stylized-concept. Asset type: single game sprite for an orthographic top-down 2D sci-fi laboratory survival game. Subject: thin orange hostile interceptor drone, very sharp swept blade silhouette, amber reactor, nose pointing UP. Crisp restrained hand-painted hard-surface game art, clear silhouette readable at 64 pixels. EXACT overhead view, no perspective, no ground plane, no cast shadow outside body. Centered single complete robot with generous transparent margin, square canvas. No text, no label, no border, no extra objects. Genuinely transparent alpha background.

## Elite.png

Use case: stylized-concept. Asset type: single game sprite for an orthographic top-down 2D sci-fi laboratory survival game. Subject: heavy purple armored hostile robot, broad thick layered shoulders, violet reactor, nose pointing UP. Crisp restrained hand-painted hard-surface game art, clear silhouette readable at 64 pixels. EXACT overhead view, no perspective, no ground plane, no cast shadow outside body. Centered single complete robot with generous transparent margin, square canvas. No text, no label, no border, no extra objects. Genuinely transparent alpha background.

## Boss05.png

Use case: stylized-concept. Asset type: single game sprite for an orthographic top-down 2D sci-fi laboratory survival game. Subject: large crimson armored charging siege robot, front wedge ram and heavy shoulder pistons, orange reactor, nose pointing UP. Crisp restrained hand-painted hard-surface game art, clear silhouette readable at 64 pixels. EXACT overhead view, no perspective, no ground plane, no cast shadow outside body. Centered single complete robot with generous transparent margin, square canvas. No text, no label, no border, no extra objects. Genuinely transparent alpha background.

## Boss10.png

Use case: stylized-concept. Asset type: single game sprite for an orthographic top-down 2D sci-fi laboratory survival game. Subject: large magenta circular bullet emitter machine, twelve radial gun ports around a dark mechanical hub, glowing pink core. Crisp restrained hand-painted hard-surface game art, clear silhouette readable at 64 pixels. EXACT overhead view, no perspective, no ground plane, no cast shadow outside body. Centered single complete robot with generous transparent margin, square canvas. No text, no label, no border, no extra objects. Genuinely transparent alpha background.

## Boss15.png

Use case: stylized-concept. Asset type: single game sprite for an orthographic top-down 2D sci-fi laboratory survival game. Subject: large violet and gold experimental war machine, wedge ram front combined with radial cannon ring, bright violet reactor, nose pointing UP. Crisp restrained hand-painted hard-surface game art, clear silhouette readable at 64 pixels. EXACT overhead view, no perspective, no ground plane, no cast shadow outside body. Centered single complete robot with generous transparent margin, square canvas. No text, no label, no border, no extra objects. Genuinely transparent alpha background.

## 工程原生资源

Coin、Medkit、LabFloor、PlayerBolt、EnemyBolt、Spark 和 Buff0–8 由 Task007FSetup 的 Texture2D 像素函数生成。材质和闪白 Shader 为本项目实现。没有下载第三方素材。

Audio/ 中十二个单声道 22050Hz/16bit WAV 为本轮自制程序合成音，正弦扫频、衰减包络及独立 System.Random 噪声源。没有采样外部录音。长度约 0.11 秒，Kill 0.18 秒，Warning 0.36 秒。主音量沿用 AudioListener.volume。播放触发与实际听感验收分开记录。
