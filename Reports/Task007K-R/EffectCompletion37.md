# 37效果完成表

逐段原生帧和图集继续复用007K来源，以下记录本轮校正与实际画面入口。

| ID | 校正 | 对照画面入口 |
|---|---|---|
| armor-impact | 真实命中/接触点、前景相对层次和体型比例 | `rogue-patrol` · `contact`；`armored-charger` · `contact`；`drone` · `contact`；VideoPlan.json对应对象章节 |
| saw-swipe | 挥锯身体动作和真实成功接触火花组合，参考比例 | `swift-cutter` · `contact`；VideoPlan.json对应对象章节 |
| coral-muzzle | 真实关节世界前向与炮口、逐炮组后坐后挂点 | `burst-sentry` · `release`；`prism-bastion` · `release`；VideoPlan.json对应对象章节 |
| coral-projectile | 按参考演员单位独立缩放、亮头补偿到碰撞中心、真实实例循环与取消 | `burst-sentry` · `shot`；`prism-bastion` · `shot`；VideoPlan.json对应对象章节 |
| acid-glob | 保留卡片比例、参考单位缩放、真实抛物线进度 | `acid-carrier` · `lob`；VideoPlan.json对应对象章节 |
| acid-splash | 演员相对地面排序、脚点/真实落点、局部或实际危险范围比例 | `acid-carrier` · `land`；`acid-carrier` · `deathAccent`；VideoPlan.json对应对象章节 |
| acid-pool | 演员相对地面排序、脚点/真实落点、局部或实际危险范围比例 | `acid-carrier` · `hazard`；VideoPlan.json对应对象章节 |
| shell-release | 双壳死亡分离与登记成功子机组合 | `split-shell` · `splitCommitted`；VideoPlan.json对应对象章节 |
| amber-pulse | 演员相对地面排序、脚点/真实落点、局部或实际危险范围比例 | `pulse-bomber` · `attackCommitted`；VideoPlan.json对应对象章节 |
| heavy-trail | 演员相对地面排序、脚点/真实落点、局部或实际危险范围比例 | `armored-charger` · `dash`；`boss-breacher` · `trail`；`boss-zero-overseer` · `dash`；VideoPlan.json对应对象章节 |
| heavy-brake | 演员相对地面排序、脚点/真实落点、局部或实际危险范围比例 | `armored-charger` · `stop`；`boss-breacher` · `stop`；`boss-zero-overseer` · `stop`；VideoPlan.json对应对象章节 |
| prism-charge | 局部炮核挂点、预警归一采样、配合开甲 | `prism-bastion` · `opening`；VideoPlan.json对应对象章节 |
| weld-sparks | 钻头工具末端挂点、参考单位缩放、装配状态循环 | `hatch-engineer` · `assembly`；VideoPlan.json对应对象章节 |
| summon-confirm | 演员相对地面排序、脚点/真实落点、局部或实际危险范围比例 | `hatch-engineer` · `registeredChild`；VideoPlan.json对应对象章节 |
| magnetic-field | 演员相对地面排序、脚点/真实落点、局部或实际危险范围比例 | `magnetic-interdictor` · `aura`；VideoPlan.json对应对象章节 |
| magnetic-orb | 按参考演员单位独立缩放、亮头补偿到碰撞中心、真实实例循环与取消 | `magnetic-interdictor` · `shot`；VideoPlan.json对应对象章节 |
| courier-speed | 演员相对地面排序、脚点/真实落点、局部或实际危险范围比例 | `fleeing-courier` · `flee`；VideoPlan.json对应对象章节 |
| courier-recall | 真实撤离提交，新增独立身体上收与消隐 | `fleeing-courier` · `escapeCommitted`；VideoPlan.json对应对象章节 |
| breacher-thruster | 后部挂点、身体遮挡亮头、认可卡片比例、真实冲姿 | `boss-breacher` · `dash`；VideoPlan.json对应对象章节 |
| breacher-slam | 演员相对地面排序、脚点/真实落点、局部或实际危险范围比例 | `boss-breacher` · `slam`；VideoPlan.json对应对象章节 |
| breacher-overheat | 破阵者使用专属半血效果，移除双重阶段排气 | `boss-breacher` · `phase`；VideoPlan.json对应对象章节 |
| hive-projectile | 按参考演员单位独立缩放、亮头补偿到碰撞中心、真实实例循环与取消 | `boss-prism-hive` · `shot`；VideoPlan.json对应对象章节 |
| hive-ring-ignition | 参考单位缩小，配合顺序瓣片蓄光与反冲 | `boss-prism-hive` · `ringRelease`；VideoPlan.json对应对象章节 |
| hive-laser-charge | 镜头/中央独立挂点、预警进度采样、十字去重 | `boss-prism-hive` · `scanCharge`；VideoPlan.json对应对象章节 |
| hive-laser-active | 实际墙界端点与扫动，0.35查询和0.7外晕卡片分开 | `boss-prism-hive` · `scan`；VideoPlan.json对应对象章节 |
| hive-pod-land | 演员相对地面排序、脚点/真实落点、局部或实际危险范围比例 | `boss-prism-hive` · `podSpawnCommitted`；`pod` · `land`；VideoPlan.json对应对象章节 |
| pod-hatch | 实际交换成功接续独立舱盖，保留已提交显示载体 | `pod` · `hatchCommitted`；VideoPlan.json对应对象章节 |
| overseer-muzzle | 真实关节世界前向与炮口、逐炮组后坐后挂点 | `magnetic-interdictor` · `release`；`boss-zero-overseer` · `fanRelease`；VideoPlan.json对应对象章节 |
| overseer-projectile | 按参考演员单位独立缩放、亮头补偿到碰撞中心、真实实例循环与取消 | `boss-zero-overseer` · `shot`；VideoPlan.json对应对象章节 |
| overseer-laser-charge | 镜头/中央独立挂点、预警进度采样、十字去重 | `boss-zero-overseer` · `crossCharge`；VideoPlan.json对应对象章节 |
| overseer-laser-active | 实际墙界端点与扫动，0.35查询和0.7外晕卡片分开 | `boss-zero-overseer` · `cross`；VideoPlan.json对应对象章节 |
| bombardment-impact | 演员相对地面排序、脚点/真实落点、局部或实际危险范围比例 | `boss-zero-overseer` · `bombard`；VideoPlan.json对应对象章节 |
| exposed-core-steam | 炮管/通风口区分，破阵者两独立排气口，局部尺度 | `burst-sentry` · `cooling`；`boss-zero-overseer` · `overheat`；VideoPlan.json对应对象章节 |
| phase-shift | 破阵者使用专属半血效果，移除双重阶段排气 | `boss-prism-hive` · `phase`；`boss-zero-overseer` · `phase`；VideoPlan.json对应对象章节 |
| mechanical-death | 演员相对地面排序、脚点/真实落点、局部或实际危险范围比例 | `rogue-patrol` · `death`；`swift-cutter` · `death`；`burst-sentry` · `death`；`acid-carrier` · `death`；`split-shell` · `death`；`pulse-bomber` · `death`；`armored-charger` · `death`；`prism-bastion` · `death`；`hatch-engineer` · `death`；`magnetic-interdictor` · `death`；`fleeing-courier` · `death`；`boss-breacher` · `death`；`boss-prism-hive` · `death`；`boss-zero-overseer` · `death`；`drone` · `death`；`pod` · `death`；VideoPlan.json对应对象章节 |
| drone-birth | 演员相对地面排序、脚点/真实落点、局部或实际危险范围比例 | `split-shell` · `registeredChild`；`drone` · `birth`；VideoPlan.json对应对象章节 |
| visor-hit | 真实命中/接触点、前景相对层次和体型比例 | `rogue-patrol` · `hurt`；`swift-cutter` · `hurt`；`burst-sentry` · `hurt`；`acid-carrier` · `hurt`；`split-shell` · `hurt`；`pulse-bomber` · `hurt`；`armored-charger` · `hurt`；`prism-bastion` · `hurt`；`hatch-engineer` · `hurt`；`magnetic-interdictor` · `hurt`；`fleeing-courier` · `hurt`；`boss-breacher` · `hurt`；`boss-prism-hive` · `hurt`；`boss-zero-overseer` · `hurt`；`drone` · `hurt`；`pod` · `hurt`；VideoPlan.json对应对象章节 |