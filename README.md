# Weapon Lab · 武器实验室

> 用 Unity 6 做的 2D 俯视角 Roguelite 射击原型。自动开火，你只管走位；15 关、20 种增益、双商店、3 个 Boss。

![主菜单](Reports/Task007G-R/PrimaryCaptures/MainMenu.png)

## 玩法

- **自动攻击**：武器自动锁定射程内最近的敌人开火，玩家专注走位与决策
- **15 关推进**：普通关 45 秒、Boss 关 120 秒；第 5 / 10 关超时无奖励退场，第 15 关必须击杀 Boss 才算通关
- **经验成长**：击杀掉落经验，升级后三选一强化武器
- **双商店**：金币商店与血量商店各自独立刷新，用生命换强力增益是真的会换
- **20 种增益**，14 类敌人加 3 个 Boss，含精英怪、召唤物与孵化舱机制

![战斗界面](Reports/Task007G-R/PrimaryCaptures/CombatHUD.png)

## 下载试玩

Windows 64 位构建在 [Releases](../../releases) 页面，解压后运行 `Weapon Lab.exe`，无需安装。

## 本地运行

需要 **Unity 6000.4.10f1**（URP 17.4.0）。

1. 克隆仓库
2. Unity Hub 里「添加项目」，选克隆下来的目录
3. 打开 `Assets/Scenes/WeaponLab_006.unity`
4. 点 Play

> `Library/`、`Temp/`、`Logs/` 等生成目录已排除（约 3.2 GB）。首次打开需要等 Unity 重建缓存，视机器性能要几分钟，属正常现象。

## 技术栈

| 项目 | 版本 / 说明 |
|---|---|
| Unity | 6000.4.10f1 |
| 渲染管线 | URP 17.4.0 |
| 输入 | Input System 1.19.0 |
| UI | uGUI 2.0.0 |
| 目标平台 | Windows x86_64 |

工程是代码驱动的：`Assets/Prefabs` 与场景由 Editor 脚本批量生成和接线，`Assets/Scripts` 按职责分了 12 个子目录。

## 目录结构

```
Assets/
  Scripts/        # 游戏逻辑，按职责分目录
    Combat/       # 自动武器、弹体、伤害、动作表现
    Enemies/      # 追踪、接触伤害、技能、Boss 攻击
    Buffs/        # 增益定义与运行时
    Economy/      # 金币、掉落、击杀奖励
    Progression/  # 经验与武器改造
    Shop/         # 双商店、购买原子性、通知
    Stages/       # 关卡流程、HUD、结算
  Editor/         # 每个任务配套的验证与装配脚本
  Art/            # 由 AI 生成部件拆分装配的角色与场景素材
Docs/DEVLOG.md    # 完整开发日志
Reports/          # 各任务的测试报告与截帧
```

## 关于验证方式

这个项目有个不太常见的习惯：几乎每个任务都配一个 `Assets/Editor/Task*.cs` 验证脚本，在 Play Mode 里跑真实帧循环和物理碰撞，把断言结果和截帧写进 `Reports/`。开发日志里那些 PASS/FAIL 数字都来自这些脚本，不是手写出来的。

同时也保留了失败的记录——`Reports/` 里能看到首轮失败的原文和定点补查，没有合并成一句"全部通过"。

## 说明

- 本仓库未附带开源许可证，默认保留所有权利，代码仅供学习参考
- 美术资源由 AI 图像生成后拆分装配，商用前请自行确认合规性
- 这是原型项目，不是成品游戏，数值平衡与关卡设计仍在迭代
