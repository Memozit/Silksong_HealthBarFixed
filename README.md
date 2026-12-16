# Silksong HealthBar / 丝之歌血条

[![Repository checks](https://github.com/XiaoHaiiOvO/Silksong_HealthBar/actions/workflows/repository-checks.yml/badge.svg)](https://github.com/XiaoHaiiOvO/Silksong_HealthBar/actions/workflows/repository-checks.yml)

为《Hollow Knight: Silksong》显示普通敌人/BOSS 血条与玩家造成的伤害数字。按 `Home` 打开游戏内配置面板。

English: Displays enemy and boss health bars plus damage numbers caused by the player. Press `Home` to open the in-game configuration panel.

[下载 / Download](https://github.com/XiaoHaiiOvO/Silksong_HealthBar/releases/latest) · [2.1.4 双语更新说明 / Release notes](docs/2.1.4.md) · [反馈 / Report a bug](https://github.com/XiaoHaiiOvO/Silksong_HealthBar/issues/new?template=bug_report.md)

首次安装请先装 BepInEx 5，将文件名以 `Manual.zip` 结尾的压缩包解压到游戏根目录。升级时退出游戏，只替换原来的 DLL，即可保留自定义贴图和配置。

Install BepInEx 5, then extract the archive ending in `Manual.zip` into the game folder. To upgrade, close the game and replace the existing DLL. This preserves custom textures and settings.

## 2.1.4 升级说明

噬钟者合并头尾血量，丝之母按阶段合计，炽焰之父显示四盏灯和核心。三场战斗都使用游戏里的数据，不改伤害和胜负判定。特殊血条按所在房间显示，仍受 Boss 开关、血量上限和计时控制。灯笼和核心缺少可靠的伤害归属，只显示血量变化。

保留 2.1.3 的 44 项配置和本篇、《悲恸之海》的名称适配，新增 5 项。关闭游戏后只替换原有 DLL，保留个人贴图和配置，确保 plugins 中只有一个副本。按 `Home` 保存或关闭设置面板即可应用改动。旧配置里飘字太暗时可点“恢复默认红色”。遇到未识别的名称，可在 `BepInEx/LogOutput.log` 搜索 `[BossName]`。

普通血条默认在最后一击后 1.5 秒收起。Boss 隐藏时间填 0 会沿用普通血条设置。普通敌人、常规 Boss 和新飘字的默认显示距离分别为 50、40、35 个游戏单位。致死一击的飘字仍按独立时间淡出。

## 功能

- 普通敌人采用跟随目标的世界空间血条，BOSS 采用屏幕固定血条；多个 BOSS 自动排列。
- 常规血条由玩家有效伤害触发，按需创建。三间特殊 Boss 房在进入时查找指定对象，最多重试两次。
- 正确支持 `HealthManager.SendDamageTo` 的伤害重定向。
- 血条、BOSS 血条和伤害数字可独立关闭；配置保存后立即清理或重建已有 UI。
- 伤害数字使用上限为 32 的对象池，避免每次命中创建 Canvas 和协程。
- 支持矩形、低分辨率缓存圆角、本地 PNG 自定义材质，以及普通敌人/BOSS 独立背景图。
- 自定义填充图默认自动裁掉外围透明像素，避免血条首次受击看似不减少、未死亡就提前显示为空。
- 自定义 PNG 限制为 8 MiB、最大 `4096×4096`，无网络访问。

## 安装

1. 安装维护中的 [BepInExPack for Silksong](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/BepInExPack_Silksong/)（BepInEx 5）。
2. 将 `Silksong_HealthBar.dll` 放入 `BepInEx/plugins/Silksong_HealthBar/`。
3. 可选：在 DLL 同目录创建 `Texture/`，放入：
   - `HpBar.png`：普通敌人血条填充；
   - `BG_Enemy.png`：普通敌人血条背景；
   - `HpBar_Boss.png`：BOSS 血条填充；
   - `BG_Boss.png`：BOSS 血条背景。
4. 启动游戏。配置文件位于 `BepInEx/config/com.Xiaohai.HealthbarAndDamageShow.cfg`。

正确目录结构：

```text
Hollow Knight Silksong/
└─ BepInEx/
   └─ plugins/
      └─ Silksong_HealthBar/
         ├─ Silksong_HealthBar.dll
         └─ Texture/
            ├─ HpBar.png
            ├─ BG_Enemy.png
            ├─ HpBar_Boss.png
            └─ BG_Boss.png
```

首次成功加载 BepInEx 后才会自动生成 `BepInEx/plugins`、`BepInEx/config` 和 `BepInEx/LogOutput.log`。如果这些项目都没有出现，不要只手动创建 `plugins` 文件夹，应先修复 BepInEx 安装。Linux 原生版使用维护包内的 `run_bepinex.sh`；通过 Steam Proton 运行 Windows 版时，可在启动参数中设置 `WINEDLLOVERRIDES="winhttp=n,b" %command%`。英文视频教程可参考社区制作的 [installation tutorial](https://www.youtube.com/watch?v=afsNVFw0tVM)。

## 从源码构建

仓库不包含游戏程序集、反编译源码或 BepInEx 二进制文件。构建需要本地游戏的 Managed 目录（含 PlayMaker.dll）和 BepInEx 5。

```powershell
Copy-Item Directory.Build.props.example Directory.Build.props
# 编辑 Directory.Build.props 中的 GameDir 与 BepInExDir
dotnet build .\Silksong_HealthBar.sln -c Release
```

也可直接传入路径：

```powershell
dotnet build .\Silksong_HealthBar.sln -c Release `
  -p:GameDir='D:\Games\Hollow Knight Silksong' `
  -p:BepInExDir='D:\Games\Hollow Knight Silksong\BepInEx'
```

输出位于 `Silksong_HealthBar/bin/Release/netstandard2.1/Silksong_HealthBar.dll`。

在仓库根目录用 PowerShell 7 运行 `pwsh -File ./scripts/verify-repository.ps1` 可执行无需游戏的回归检查。编译成功后运行 `pwsh -File ./scripts/package.ps1`，手动安装包和 Thunderstore 格式的压缩包会生成到 `artifacts/2.1.4/`。再次打包时请用 `-Destination` 指定新的输出目录。游戏内测试步骤见 [tests/README.md](tests/README.md)。

## 当前版本兼容性

`v2.1.4` 在 Windows 游戏 1.1.33404 与 BepInEx 5.4.23.4 上编译，完成启动、菜单内组件和模拟战斗检查。特殊房间仍需实战复测。启动前检查基础 API，补丁安装失败时清理已挂接的回调。主要依赖如下。

- `HealthManager.TakeDamage(HitInstance)`
- `HealthManager.SendDamageTo`
- `HealthManager.hp`、`isDead`、两种 `ApplyExtraDamage` 重载和死亡、禁用及重置回调
- `HitInstance.IsHeroDamage`

实际游戏版本更新后，请先重新执行构建，再按 [CONTRIBUTING.md](CONTRIBUTING.md) 的清单进行实机回归。

## 主要配置

| 分组 | 配置 | 默认值 | 说明 |
| --- | --- | ---: | --- |
| Display | `ShowEnemyHealthBar` | `true` | 普通敌人血条 |
| Display | `ShowBossHealthBar` | `true` | BOSS 血条 |
| Display | `ShowDamageText` | `true` | 伤害数字 |
| Display | `ConfigGUI_Hotkey` | `Home` | 游戏内设置热键 |
| HealthBar | `HideDelay` | `1.5` | 命中后自动隐藏延迟 |
| HealthBar | `FillMarginLeft` / `FillMarginRight` | `0` / `0` | 普通血条左右填充边距 |
| HealthBar | `KeepWhileGuarding` | `true` | 碰撞体暂时关闭时保留血条至超时 |
| BossHealthBar | `HideDelay` | `0` | 0 跟随普通血条，可单独调整至 60 秒 |
| BossHealthBar | `DisplayRange` | `40` | 常规 Boss 血条显示距离，范围为 5 到 100 |
| BossHealthBar | `HealthThreshold` | `105` | 最大血量大于该值时使用 BOSS 样式 |
| BossHealthBar | `BossMaxHealth` | `3000` | 覆盖层接受的最大合理血量 |
| CustomTexture | `Enabled` | `false` | 启用自定义填充材质 |
| CustomTexture | `TrimTransparentMargins` | `true` | 裁掉填充图外围透明像素 |
| CustomTexture | `EnemyBackgroundEnabled` | `false` | 使用 `BG_Enemy.png` |
| CustomTexture | `BossBackgroundEnabled` | `false` | 使用 `BG_Boss.png` |

其余尺寸、颜色、边距、字号、圆角与位置配置可在游戏内面板或配置文件中修改。

## 开发与安全

- 贡献规范与测试清单：[CONTRIBUTING.md](CONTRIBUTING.md)
- 安全问题报告：[SECURITY.md](SECURITY.md)
- 更新记录：[CHANGELOG.md](CHANGELOG.md)

## 作者与许可

作者：Xiaohai 小海（[Bilibili](https://space.bilibili.com/2055787437)）

下载：[Thunderstore](https://thunderstore.io/c/hollow-knight-silksong/p/XiaohaiMod/ShowDamage_HealthBar/)

本项目代码按 [MIT License](LICENSE) 发布，二次发布与修改须保留版权与许可声明。游戏及其资源版权归原权利人所有。
