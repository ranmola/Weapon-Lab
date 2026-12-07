# Task007-K 37段特效与16生命对象映射

本表列出素材约定和真实业务接线位置。逐项运行覆盖以本轮KeyChecks和最终报告为准。所有对象另共享受击visor-hit及独立死亡载体mechanical-death。

| 动画ID | 帧数 / 播放 | 对象与事件 |
| --- | --- | --- |
| `armor-impact` | 18帧 / one shot | `rogue-patrol` · `contact`；`armored-charger` · `contact`；`drone` · `contact` |
| `saw-swipe` | 18帧 / one shot | `swift-cutter` · `contact` |
| `coral-muzzle` | 12帧 / one shot | `burst-sentry` · `release`；`prism-bastion` · `release` |
| `coral-projectile` | 24帧 / loop while authority active | `burst-sentry` · `shot`；`prism-bastion` · `shot` |
| `acid-glob` | 24帧 / loop while authority active | `acid-carrier` · `lob` |
| `acid-splash` | 24帧 / one shot | `acid-carrier` · `land`；`acid-carrier` · `deathAccent` |
| `acid-pool` | 30帧 / loop while authority active | `acid-carrier` · `hazard` |
| `shell-release` | 24帧 / one shot | `split-shell` · `splitCommitted` |
| `amber-pulse` | 24帧 / one shot | `pulse-bomber` · `attackCommitted` |
| `heavy-trail` | 30帧 / loop while authority active | `armored-charger` · `dash`；`boss-breacher` · `trail`；`boss-zero-overseer` · `dash` |
| `heavy-brake` | 30帧 / one shot | `armored-charger` · `stop`；`boss-breacher` · `stop`；`boss-zero-overseer` · `stop` |
| `prism-charge` | 24帧 / normalized warning progress, hold final frame | `prism-bastion` · `opening` |
| `weld-sparks` | 24帧 / loop while authority active | `hatch-engineer` · `assembly` |
| `summon-confirm` | 24帧 / one shot | `hatch-engineer` · `registeredChild` |
| `magnetic-field` | 30帧 / loop while authority active | `magnetic-interdictor` · `aura` |
| `magnetic-orb` | 24帧 / loop while authority active | `magnetic-interdictor` · `shot` |
| `courier-speed` | 30帧 / loop while authority active | `fleeing-courier` · `flee` |
| `courier-recall` | 30帧 / one shot | `fleeing-courier` · `escapeCommitted` |
| `breacher-thruster` | 18帧 / loop while authority active | `boss-breacher` · `dash` |
| `breacher-slam` | 30帧 / one shot | `boss-breacher` · `slam` |
| `breacher-overheat` | 30帧 / one shot | `boss-breacher` · `phase` |
| `hive-projectile` | 24帧 / loop while authority active | `boss-prism-hive` · `shot` |
| `hive-ring-ignition` | 18帧 / one shot | `boss-prism-hive` · `ringRelease` |
| `hive-laser-charge` | 30帧 / normalized warning progress, hold final frame | `boss-prism-hive` · `scanCharge` |
| `hive-laser-active` | 30帧 / loop while authority active | `boss-prism-hive` · `scan` |
| `hive-pod-land` | 24帧 / one shot | `boss-prism-hive` · `podSpawnCommitted`；`pod` · `land` |
| `pod-hatch` | 24帧 / one shot | `pod` · `hatchCommitted` |
| `overseer-muzzle` | 12帧 / one shot | `magnetic-interdictor` · `release`；`boss-zero-overseer` · `fanRelease` |
| `overseer-projectile` | 24帧 / loop while authority active | `boss-zero-overseer` · `shot` |
| `overseer-laser-charge` | 30帧 / normalized warning progress, hold final frame | `boss-zero-overseer` · `crossCharge` |
| `overseer-laser-active` | 30帧 / loop while authority active | `boss-zero-overseer` · `cross` |
| `bombardment-impact` | 24帧 / one shot | `boss-zero-overseer` · `bombard` |
| `exposed-core-steam` | 30帧 / loop while authority active | `burst-sentry` · `cooling`；`boss-zero-overseer` · `overheat` |
| `phase-shift` | 30帧 / one shot | `boss-prism-hive` · `phase`；`boss-zero-overseer` · `phase` |
| `mechanical-death` | 30帧 / one shot | `rogue-patrol` · `death`；`swift-cutter` · `death`；`burst-sentry` · `death`；`acid-carrier` · `death`；`split-shell` · `death`；`pulse-bomber` · `death`；`armored-charger` · `death`；`prism-bastion` · `death`；`hatch-engineer` · `death`；`magnetic-interdictor` · `death`；`fleeing-courier` · `death`；`boss-breacher` · `death`；`boss-prism-hive` · `death`；`boss-zero-overseer` · `death`；`drone` · `death`；`pod` · `death` |
| `drone-birth` | 24帧 / one shot | `split-shell` · `registeredChild`；`drone` · `birth` |
| `visor-hit` | 12帧 / one shot | `rogue-patrol` · `hurt`；`swift-cutter` · `hurt`；`burst-sentry` · `hurt`；`acid-carrier` · `hurt`；`split-shell` · `hurt`；`pulse-bomber` · `hurt`；`armored-charger` · `hurt`；`prism-bastion` · `hurt`；`hatch-engineer` · `hurt`；`magnetic-interdictor` · `hurt`；`fleeing-courier` · `hurt`；`boss-breacher` · `hurt`；`boss-prism-hive` · `hurt`；`boss-zero-overseer` · `hurt`；`drone` · `hurt`；`pod` · `hurt` |

## 精确图集数据

运行使用Assets/Art/Task007K/Atlases内37份PNG及37份JSON，918帧。保持包内左下角rect、pivot、pixelsPerUnit和30fps，不以统一中心替换精确轴点。SpriteDataProvider不可用时，以共享Texture2D和运行时缓存Sprite.Create构建精确帧。

prism-charge、hive-laser-charge、overseer-laser-charge按真实预警进度采样并保持末帧。弹体、酸池、磁场和喷流循环由对应实例授权控制。短效不触发伤害、生成或经济操作。

源码入口为MonsterFXActor、MonsterFXPlayer、MonsterFXLibrary，以及EnemySkill/EnemyDanger/EnemyProjectile的成功提交或只读快照。表现失败必须与已提交业务隔离。

16Prefab均位于Assets/Prefabs/Run007J/<稳定ID>.prefab，由Task007KSetup.Run通过编辑器API添加MonsterFXActor，不复制另一套战斗Prefab。