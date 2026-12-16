# ShowDamage & HealthBar 2.1.4

《空洞骑士：丝之歌》敌人血条与伤害数字，作者 Xiaohai 小海。已在 Windows 版 1.1.33404 和 BepInEx 5.4.23.4 上完成启动及组件测试。

## 更新

- 噬钟者合并头尾血量，丝之母按阶段合计。炽焰之父的四盏灯和核心共用一根血条，这场战斗不为来源不明的命中显示飘字。保留本篇和《悲恸之海》的名称适配。
- 小怪直接重置为满血时收起旧血条。格挡或起飞期间可以保留血条到超时。只开飘字时减少血条更新。
- 可分别调整普通血条左右边距、Boss 显示距离和隐藏时间。飘字颜色可一键恢复默认红色。
- 已完成模拟检查，三个特殊 Boss 仍需完整实战验证。

## 安装与设置

使用模组管理器安装时会声明 [BepInExPack for Silksong](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/BepInExPack_Silksong/) 依赖。手动安装请先安装 BepInEx 5，再将 DLL 和 Texture 文件夹一起放进 `BepInEx/plugins/Silksong_HealthBar/`。升级时退出游戏，在原插件目录替换 DLL，只保留一个副本，保留个人贴图和配置。

按 **Home** 打开设置，点击保存或关闭面板应用修改。配置文件为 `BepInEx/config/com.Xiaohai.HealthbarAndDamageShow.cfg`。默认最大血量超过 105 使用 BOSS 样式，大于 3000 的目标不跟踪。普通和 BOSS 血条在最后一次玩家命中 1.5 秒后隐藏，飘字默认持续 2 秒。玩家附近显示范围分别为普通怪 50、常规 BOSS 40、新飘字 35 个游戏单位。三个特殊 BOSS 按所在房间显示。

在 DLL 同级的 `Texture` 中使用 `HpBar.png` 和 `HpBar_Boss.png` 作为填充图。打开自定义材质后生效。可选的自备背景文件名为 `BG_Enemy.png` 和 `BG_Boss.png`。每张 PNG 上限 8 MiB，宽高各不超过 4096。修改图片后点击重新加载。填充图默认裁掉外围透明像素，背景保留完整画布。

[中文视频教程](https://www.bilibili.com/video/BV1kNaizqEFD) · [English tutorial](https://www.youtube.com/watch?v=afsNVFw0tVM)

## English

Bell Eater now has one bar for both ends. Grand Mother Silk’s meter counts the remaining phases. Father of the Flame has one bar for the lanterns and core, without guessing damage numbers. These encounters have been checked with simulated objects and still need full playthroughs.

Enemy bars close on a direct full reset and can stay visible through guards or takeoff. You can adjust enemy fill margins, boss range and boss timeout, or restore just the damage number color. Localized names for the main game and Sea of Sorrow are retained.

Install the Silksong BepInEx 5 pack. Place one copy of the DLL and the Texture folder together under `BepInEx/plugins/Silksong_HealthBar/`. When upgrading, replace the existing DLL and keep your customized textures and configuration. Press **Home** to configure. Save or close the panel to apply. Check `BepInEx/LogOutput.log` for `Healthbar&DamageShow v2.1.4`.

The default boss threshold is above 105 HP and the default tracking limit is 3000 HP. Both bars hide 1.5 seconds after the last player hit. Popups last 2 seconds. The range limits are 50 units for enemies, 40 for regular bosses and 35 for new popups. The three special meters are room-based. Custom fill textures use `HpBar.png` and `HpBar_Boss.png`. Optional backgrounds use `BG_Enemy.png` and `BG_Boss.png`. Transparent edge trimming affects fills only.

[Project](https://github.com/XiaoHaiiOvO/Silksong_HealthBar) · MIT License
