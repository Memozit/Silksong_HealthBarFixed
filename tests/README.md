# 运行回归与耗时对照

测试插件只用于独立的 Windows 游戏副本。该副本带有 BepInEx 5，目录根部有启动文件，`BepInEx/plugins` 内仅放待测 DLL、同级的原包 Texture 文件夹及测试 DLL。请使用独立配置。测试会在这个副本中重置模组配置，并通过命令行开关让本次启动使用当前语言进入主菜单。

## 无需游戏的检查

在仓库根目录运行 `pwsh -NoProfile -File ./scripts/verify-repository.ps1`。GitHub Actions 也会在推送和 PR 时执行。脚本将正式的 `HealthBarCoordinator.cs` 和测试替身 `CoordinatorChecks.cs` 一起编译，用两组社区反馈场景检查血条回收与伤害数字。测试替身只记录界面调用。它们不参与正式构建，也不验证 Unity 的画面渲染。

## 游戏副本复跑

先按仓库 README 编译正式库。在 PowerShell 中将 `$env:HEALTHBAR_TEST_GAME` 指向独立副本的根目录，在仓库根目录执行。

```powershell
$r = (Resolve-Path -LiteralPath $env:HEALTHBAR_TEST_GAME).Path
$p = Join-Path $r 'BepInEx\plugins'
if (Test-Path "$p\Texture") { throw 'Use a clean test copy with no existing Texture folder.' }
Copy-Item .\packaging\Texture -Destination $p -Recurse
Copy-Item .\tests\healthbar-name-cases.tsv -Destination $r
Copy-Item .\Silksong_HealthBar\bin\Release\netstandard2.1\Silksong_HealthBar.dll $p -Force
dotnet build .\tests\RuntimeChecks.csproj -c Release "-p:TestGame=$r" -p:NuGetAudit=false
if ($LASTEXITCODE) { throw 'Test build failed' }
Copy-Item .\tests\bin\Release\netstandard2.1\RuntimeChecks.dll $p -Force
$proc = Start-Process -WindowStyle Hidden -FilePath "$r\Hollow Knight Silksong.exe" -WorkingDirectory $r -ArgumentList '-batchmode -force-d3d11 -healthbar-checks -logFile runtime.log' -PassThru -Wait
$proc.ExitCode
Get-Content "$r\healthbar-checks.txt"
```

对照时先把副本中的正式 DLL 换为使用同一套依赖构建的原始 2.1.1，在测试工程重新构建后增加命令行参数 `-healthbar-baseline`。对照组执行两组计时并记录死亡和禁用后的可见画布数量。两组均应核对结果文件的时间、加载版本、日志和进程退出码，避免读取上轮残留文件。

## 2.1.3 名称回归

把仓库中的 `tests/healthbar-name-cases.tsv` 复制到独立游戏副本根目录，可启用 149 条场景对象名称回放。每行包含场景名、对象名、预期文本表和键。只校验名称选择，不加载对应房间。省略文件时其余测试仍运行。案例是本机构建的静态清单，部分目标由同一敌人在不同场景或不同位置重复出现。默认跟踪范围为初始 HP 大于 105 且不超过 3000。

使用 2.1.2 对照时，重新编译测试插件并附加 `-healthbar-name-baseline`。该模式只观察未绑定图鉴对象的原始标签。新版正常运行时检查实际标签、字形支持、场景重名、延迟查找、语言缓存失效、未知名称回退和未激活子物体的图鉴关联。语言缓存测试只模拟缓存失效，不切换或保存玩家语言。

## 社区反馈回归

- [PR #4](https://github.com/XiaoHaiiOvO/Silksong_HealthBar/pull/4) 和 [Issue #3](https://github.com/XiaoHaiiOvO/Silksong_HealthBar/issues/3) 的用例先显示 199/200 的 BOSS 血条，再直接将 HP 设为 −7，保持死亡标志为假。下一次显示更新后检查血条和标签都已消失。
- [PR #7](https://github.com/XiaoHaiiOvO/Silksong_HealthBar/pull/7) 的用例同时关闭普通和 BOSS 血条，开启伤害数字，验证两种目标都能单独显示伤害。

## 计时与边界

在 Menu_Title 场景内为合成目标创建真实 HealthManager 和 Collider2D。对同一目标发送游戏 Hit 调用，先关闭飘字，后开启。每种模式预热 200 击，再测 7 轮，每轮 2000 击。包含游戏扣血和即时 UI 操作，不包含跨帧渲染。记录全部样本和中位数。Unity 在本机的线程分配计数稳定为 0，不能用于推算 GC 或分配量。

其余测试检查玩家归属、伤害转交、标签、嵌套、复用、死亡、UI、贴图、配置及禁用。通过指定时间和坐标调用显示更新，并直接调用插件场景切换回调。测试结束先将合成目标停用和销毁，下一帧确认没有残余血条画布或活动飘字。测试没有读取玩家存档，也没有模拟真实地图资源加载。仅出现 `RUNTIME PASS` 且进程正常退出才算通过。不要将测试 DLL 放入正式安装或发布包。
