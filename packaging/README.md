# ShowDamage & HealthBar 2.1.3

《空洞骑士：丝之歌》敌人血条与伤害数字，作者 Xiaohai 小海。已在 Windows 版 1.1.33404 和 BepInEx 5.4.23.4 上完成启动及组件测试。

## 更新

- 修复《悲恸之海》和本篇中部分 BOSS 显示内部英文名的问题。名称跟随游戏语言。中文环境遇到未识别对象时会显示“强敌”或“強敵”，可在日志中搜索 `[BossName]` 定位。
- 死亡标记生效、怪物回收、重置血量和切换活动场景都会清理旧血条。致死飘字仍会按设定时间淡出。
- 识别玩家造成的普通、持续和额外伤害。没有玩家标记的扣血只同步已有血条。支持共用血量的部位和多名 BOSS。
- 修复圆角设置被重置、边距过大导致填充消失、顶部名称越界和连续飘字覆盖顺序。保留填充图裁边及独立背景图。

## 安装与设置

使用模组管理器安装时会声明 [BepInExPack for Silksong](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/BepInExPack_Silksong/) 依赖。手动安装请先安装 BepInEx 5，再将 DLL 和 Texture 文件夹一起放进 `BepInEx/plugins/Silksong_HealthBar/`。升级时退出游戏，在原插件目录替换 DLL，只保留一个副本，保留个人贴图和配置。

按 **Home** 打开设置，点击保存或关闭面板应用修改。配置文件为 `BepInEx/config/com.Xiaohai.HealthbarAndDamageShow.cfg`。默认最大血量超过 105 使用 BOSS 样式，大于 3000 的目标不跟踪。普通和 BOSS 血条在最后一次玩家命中 1.5 秒后隐藏，飘字默认持续 2 秒。玩家附近显示范围分别为普通怪 50、BOSS 20、新飘字 35 个游戏单位。

在 DLL 同级的 `Texture` 中使用 `HpBar.png` 和 `HpBar_Boss.png` 作为填充图。打开自定义材质后生效。可选的自备背景文件名为 `BG_Enemy.png` 和 `BG_Boss.png`。每张 PNG 上限 8 MiB，宽高各不超过 4096。修改图片后点击重新加载。填充图默认裁掉外围透明像素，背景保留完整画布。

[中文视频教程](https://www.bilibili.com/video/BV1kNaizqEFD) · [English tutorial](https://www.youtube.com/watch?v=afsNVFw0tVM)

## English

Displays enemy and boss health bars and damage dealt by the player. Version 2.1.3 resolves missing boss names using the current language, including Sea of Sorrow. It clears bars on death, pooling, resets and active scene changes. It handles player-attributed extra damage, avoids counting nested hits twice, and keeps the newest 32 popups. A lethal hit can still leave a short-lived number.

Install the Silksong BepInEx 5 pack. Place one copy of the DLL and the Texture folder together under `BepInEx/plugins/Silksong_HealthBar/`. When upgrading, replace the existing DLL and keep your customized textures and configuration. Press **Home** to configure. Save or close the panel to apply. Check `BepInEx/LogOutput.log` for `Healthbar&DamageShow v2.1.3`.

The default boss threshold is above 105 HP and the default tracking limit is 3000 HP. Both bars hide 1.5 seconds after the last player hit. Popups last 2 seconds. The range limits are 50 units for enemies, 20 for bosses and 35 for new popups. Custom fill textures use `HpBar.png` and `HpBar_Boss.png`. Optional backgrounds use `BG_Enemy.png` and `BG_Boss.png`. Transparent edge trimming affects fills only.

[Project](https://github.com/XiaoHaiiOvO/Silksong_HealthBar) · MIT License
