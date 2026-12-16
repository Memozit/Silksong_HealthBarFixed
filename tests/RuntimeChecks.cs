using System;
using TeamCherry.Localization;
using GameLanguage = TeamCherry.Localization.Language;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Plugin = HealthbarPlugin.Plugin;
using Fsm = HutongGames.PlayMaker.Fsm;
using FsmState = HutongGames.PlayMaker.FsmState;
using FsmInt = HutongGames.PlayMaker.FsmInt;

// Test-only BepInEx plugin. Never distribute with the mod.
[BepInPlugin("local.healthbar.runtimechecks", "HealthBar runtime checks", "1.0.0")]
[BepInDependency(Plugin.PLUGIN_GUID)]
public sealed class RuntimeChecks : BaseUnityPlugin
{
    private const string Normal = "EnemyHealthBar.Canvas", Boss = "BossHealthBar.Canvas", Popup = "DamageText.";
    private static HealthbarPlugin.DamageTextManager Damage => HealthbarPlugin.DamageTextManager.Instance;
    private int passed;
    private readonly List<string> results = new List<string>();

    private readonly List<GameObject> created = new List<GameObject>();

    // Use the current language for this test process without submitting the
    // first-run language picker or persisting a language selection.
    private void Awake()
    {
        if (!Environment.GetCommandLineArgs().Contains("-healthbar-checks")) return;
        new Harmony("local.healthbar.runtimechecks").Patch(
            AccessTools.Method(typeof(StartManager), "CheckIsLanguageSet"),
            postfix: new HarmonyMethod(typeof(RuntimeChecks), nameof(UseCurrentLanguage)));
    }

    private static void UseCurrentLanguage(ref bool __result) => __result = true;

    private IEnumerator Start()
    {
        if (!Environment.GetCommandLineArgs().Contains("-healthbar-checks")) yield break;
        float start = Time.realtimeSinceStartup;
        while (GameManager.UnsafeInstance == null && Time.realtimeSinceStartup - start < 55) yield return null;
        yield return new WaitForSecondsRealtime(1.5f);
        Logger.LogInfo($"Startup scene {SceneManager.GetActiveScene().name}");
        // A const from a referenced assembly is inlined at compile time. Read the actual
        // loaded plugin metadata, even if the runner reuses the test DLL across A/B runs.
        string version = Plugin.Instance.Info.Metadata.Version.ToString();
        bool baseline = Environment.GetCommandLineArgs().Contains("-healthbar-baseline");
        bool oldNames = Environment.GetCommandLineArgs().Contains("-healthbar-name-baseline");
        bool previous = Environment.GetCommandLineArgs().Contains("-healthbar-213");
        results.Add($"Game {Application.version} / {SceneManager.GetActiveScene().name} / Plugin {version}");
        if (Environment.GetCommandLineArgs().Contains("-healthbar-settings-only"))
        {
            bool ok = Plugin.Instance.isActiveAndEnabled && version == "2.1.4" &&
                SceneManager.GetActiveScene().name == "Menu_Title";
            results.Add(ok ? "CONFIG STARTUP PASS" : "CONFIG STARTUP FAIL");
            System.IO.File.WriteAllLines(System.IO.Path.Combine(Paths.GameRootPath, "healthbar-checks.txt"), results);
            Application.Quit(ok ? 0 : 1);
            yield break;
        }
        int exitCode = 1;
        var gui = Damage.GetComponent<HealthbarPlugin.ConfigGUI>();
        var toggle = AccessTools.Method(typeof(HealthbarPlugin.ConfigGUI), "SetOpen");
        if (toggle != null)
        {
            Plugin.HealthBarShape.Value = 2;
            Plugin.BossHealthBarShape.Value = 2;
            Plugin.HealthBarWidth.Value = 725f;
            Plugin.HealthBarHideDelay.Value = 12f;
            toggle.Invoke(gui, new object[] { true });
            yield return null;
            yield return null;
        }
        try
        {
            Check(version == (baseline ? "2.1.1" : oldNames ? "2.1.2" : previous ? "2.1.3" : "2.1.4"), "loaded plugin metadata matches selected test");
            if (toggle != null)
            {
                Check(Plugin.HealthBarWidth.Value == 725f && Plugin.HealthBarHideDelay.Value == 12f,
                    "GUI preserves valid cfg values outside old slider ranges");
                Check(Plugin.HealthBarShape.Value == 2 && Plugin.BossHealthBarShape.Value == 2,
                    "GUI keeps built-in rounded shapes");
                toggle.Invoke(gui, new object[] { false });
                Plugin.HealthBarShape.Value = 1;
                Plugin.BossHealthBarShape.Value = 1;
                Plugin.HealthBarWidth.Value = 135f;
                Plugin.HealthBarHideDelay.Value = 1.5f;
            }
            Check(GameManager.UnsafeInstance != null && SceneManager.GetActiveScene().name == "Menu_Title", "menu only");
            Check(Plugin.Instance.isActiveAndEnabled, "plugin active");
            Plugin.Instance.Config.SaveOnConfigSet = false;
            if (!oldNames) Benchmark();
            if (!baseline) CheckNames(oldNames);
            if (!baseline && !oldNames) MeasureCrowd();
            if (!baseline && !oldNames && !previous) Run();
            results.Add($"RUNTIME PASS {passed} checks");
            Logger.LogInfo(results.Last());
            exitCode = 0;
        }
        catch (Exception e)
        {
            Logger.LogError($"RUNTIME FAIL after {passed} checks: {e}");
            results.Add($"RUNTIME FAIL after {passed} checks: {e}");
        }
        finally
        {
            foreach (var go in created)
                if (go != null) { go.SetActive(false); Destroy(go); }
        }
        yield return null;
        if (exitCode == 0 && Resources.FindObjectsOfTypeAll<Canvas>().Any(
            c => (c.name == Normal || c.name == Boss || (c.name.StartsWith(Popup) && c.gameObject.activeInHierarchy))))
        {
            exitCode = 1;
            results.Add("RUNTIME FAIL canvas survived deferred destruction");
            Logger.LogError(results.Last());
        }
        System.IO.File.WriteAllLines(System.IO.Path.Combine(Paths.GameRootPath, "healthbar-checks.txt"), results);
        yield return new WaitForSecondsRealtime(2f);
        Application.Quit(exitCode);
    }

    private void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        results.Add($"PASS {++passed} {name}");
        Logger.LogInfo(results.Last());
    }

    private HealthManager Spawn(int hp, string name = "Test enemy")
    {
        var go = new GameObject(name);
        created.Add(go);
        go.SetActive(false);
        go.AddComponent<BoxCollider2D>();
        var hm = go.AddComponent<HealthManager>();
        hm.hp = hp;
        var scaling = AccessTools.Field(typeof(HealthManager), "damageScaling");
        if (scaling.GetValue(hm) == null) scaling.SetValue(hm, Activator.CreateInstance(scaling.FieldType, true));
        var drops = AccessTools.Field(typeof(HealthManager), "itemDropGroups");
        if (drops.GetValue(hm) == null) drops.SetValue(hm, Activator.CreateInstance(drops.FieldType));
        go.SetActive(true);
        return hm;
    }

    private static Canvas[] All(string name) => FindObjectsByType<Canvas>(FindObjectsSortMode.None)
        .Where(c => (name == Popup ? c.name.StartsWith(Popup) : c.name == name) && c.gameObject.activeInHierarchy).ToArray();

    private static string TextOf(string name) => string.Join("|",
        All(name).SelectMany(c => c.GetComponentsInChildren<Text>()).Select(t => t.text));

    private static float Slot(Canvas c) => ((RectTransform)c.transform.Find("Panel")).anchoredPosition.y;

    private HitInstance Attack(int damage, bool hero = true) => new HitInstance
    {
        Source = gameObject, AttackType = AttackTypes.Generic, DamageDealt = damage, Multiplier = 1f, IsHeroDamage = hero
    };

    // Same work on both builds. The timing includes the game's Hit and immediate UI changes,
    // but excludes rendering, frame updates, creation, JIT warm-up and result formatting.
    private void Benchmark()
    {
        Plugin.ShowDamageText.Value = false;
        Plugin.BossMaxHealth.Value = 100000;
        Plugin.BossHealthThreshold.Value = 100000;
        var actor = Spawn(50000);
        var hit = Attack(1);
        for (int i = 0; i < 200; ++i) actor.Hit(hit);
        Check(actor.hp == 49800 && TextOf(Normal) == "49800/50000", "warm-up: 200 hits and one visible bar");
        Measure(actor, hit, "bars");
        Check(actor.hp == 35800 && TextOf(Normal) == "35800/50000", "14,000 hits accounted for");
        Plugin.ShowDamageText.Value = true;
        for (int i = 0; i < 200; ++i) actor.Hit(hit);
        Measure(actor, hit, "bars+numbers");
        Check(actor.hp == 21600 && TextOf(Normal) == "21600/50000" && All(Popup).Length == 32,
            "second benchmark with damage text on");
        Damage.ClearAllDamageTexts();
        actor.SetDead();
        results.Add($"OBSERVE after SetDead hp={actor.hp} visible={All(Normal).Length}");
        actor.gameObject.SetActive(false);
        results.Add($"OBSERVE after disable visible={All(Normal).Length}");
        var pooled = Spawn(40);
        pooled.Hit(Attack(1));
        int beforeDisable = All(Normal).Length;
        pooled.gameObject.SetActive(false);
        results.Add($"OBSERVE pool alone before={beforeDisable} after={All(Normal).Length}");
        Damage.ClearAllDamageTexts();
        Plugin.BossMaxHealth.Value = 3000;
        Plugin.BossHealthThreshold.Value = 105;
    }

    private void MeasureCrowd()
    {
        Plugin.ShowDamageText.Value = Plugin.ShowBossHealthBar.Value = Plugin.ShowEnemyHealthBar.Value = false;
        var hidden = Spawn(20000);
        var attack = Attack(1);
        for (int i = 0; i < 200; ++i) hidden.Hit(attack);
        Measure(hidden, attack, "disabled");
        Check(hidden.hp == 5800 && !All(Normal).Any() && !All(Boss).Any() && !All(Popup).Any(),
            "all displays off during 14,200 hits");
        hidden.SetDead();
        Plugin.ShowBossHealthBar.Value = Plugin.ShowEnemyHealthBar.Value = true;
        var crowd = Enumerable.Range(0,64).Select(i => Spawn(75)).ToArray();
        foreach (var actor in crowd) Extra(actor, 1);
        var tick = (Action<Vector3?, float>)Delegate.CreateDelegate(typeof(Action<Vector3?, float>),
            AccessTools.Method(Coordinator, "Tick"));
        var now = Time.unscaledTime;
        tick(Vector3.zero, now);
        Check(All(Normal).Length == 64, "64 nearby enemies have distinct bars");
        var samples = new double[7];
        var watch = new System.Diagnostics.Stopwatch();
        for (int k = 0; k < samples.Length; ++k)
        {
            watch.Restart();
            for (int i = 0; i < 200; ++i) tick(Vector3.zero, now);
            watch.Stop();
            samples[k] = watch.Elapsed.TotalMilliseconds;
            results.Add($"SAMPLE crowd {k+1} ms={samples[k]:F3}");
        }
        Array.Sort(samples);
        results.Add($"MEDIAN crowd 64 stationary bars 200 ticks ms={samples[3]:F3}");
        var initial = All(Normal).Select(c => c.transform.position).First();
        foreach (var actor in crowd) actor.transform.position += Vector3.right * 3;
        tick(Vector3.zero, now);
        Check(All(Normal).All(c => c.transform.position.x == initial.x + 3), "all bars follow a moving crowd");
        tick(Vector3.zero, now + 10);
        Check(!All(Normal).Any(), "timeout releases the entire crowd");
        foreach (var actor in crowd) actor.SetDead();
        Plugin.ShowDamageText.Value = true;
    }

    private void Measure(HealthManager actor, HitInstance hit, string scenario)
    {
        var watch = new System.Diagnostics.Stopwatch();
        var elapsed = new double[7];
        var bytes = new long[7];
        for (int k = 0; k < elapsed.Length; ++k)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            watch.Restart();
            for (int i = 0; i < 2000; i++) actor.Hit(hit);
            watch.Stop();
            bytes[k] = GC.GetAllocatedBytesForCurrentThread() - before;
            elapsed[k] = watch.Elapsed.TotalMilliseconds;
            results.Add($"SAMPLE {scenario} {k+1} ms={elapsed[k]:F3} bytes={bytes[k]}");
        }
        Array.Sort(elapsed);
        Array.Sort(bytes);
        results.Add($"MEDIAN {scenario} 2000 hits ms={elapsed[3]:F3} bytes={bytes[3]}");
        if (bytes[6] == 0) results.Add("Allocation counter unavailable; ignore bytes=0.");
    }

    private static readonly Type Coordinator = typeof(Plugin).Assembly.GetType("HealthbarPlugin.HealthBarCoordinator");
    private static readonly Type Encounters = typeof(Plugin).Assembly.GetType("HealthbarPlugin.EncounterBars");
    private void Tick(float offset = 0)
    {
        float now = Time.unscaledTime + offset;
        AccessTools.Method(Coordinator, "Tick").Invoke(null, new object[] { Vector3.zero, now });
        if (Encounters != null) AccessTools.Method(Encounters, "Tick").Invoke(null, new object[] { now });
        AccessTools.Method(Damage.GetType(), "Tick").Invoke(Damage, new object[] { now });
    }

    private void Refresh() => AccessTools.Method(Coordinator, "RefreshAllViews").Invoke(null, null);
    private void Extra(HealthManager owner, int amount) => owner.ApplyExtraDamage(Attack(amount));

    private void CheckCustomTexture()
    {
        // Use only a temporary folder in the separate test install.
        var type = typeof(HealthbarPlugin.CustomTextureManager);
        string folder = System.IO.Path.Combine(Paths.GameRootPath, "texture-test-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(folder);
        var path = System.IO.Path.Combine(folder, "HpBar.png");
        var bg = System.IO.Path.Combine(folder, "BG_Enemy.png");
        var texture = new Texture2D(8, 4, TextureFormat.RGBA32, false);
        try
        {
            var pixels = new Color32[32];
            for (int y = 1; y <= 2; y++)
                for (int x = 1; x <= 6; x++) pixels[y * 8 + x] = Color.white;
            texture.SetPixels32(pixels);
            texture.Apply();
            byte[] png = ImageConversion.EncodeToPNG(texture);
            System.IO.File.WriteAllBytes(path, png);
            System.IO.File.WriteAllBytes(bg, png);
            HealthbarPlugin.CustomTextureManager.ReloadTextures();
            AccessTools.Field(type, "textureFolderPath").SetValue(null, folder);
            Plugin.UseCustomTextures.Value = true;
            Plugin.UseCustomEnemyBackground.Value = true;
            Plugin.CustomTextureScaleMode.Value = 2;
            Refresh();
            var images = All(Normal).SelectMany(c => c.GetComponentsInChildren<Image>()).ToArray();
            var fills = images.Where(g => g.name == "Fill").ToArray();
            Check(fills.Length == 2 && fills.All(g => g.preserveAspect && g.sprite.texture.width == 8 &&
                g.sprite.rect.width == 6 && g.sprite.rect.height == 2 && g.type == Image.Type.Filled)
                && fills[0].sprite == fills[1].sprite, "PNG trimmed and shared");
            Check(images.Where(g => g.name == "Background").All(g => g.sprite.rect.width == 8),
                "background keeps its transparent border");
            Check(!fills[0].sprite.texture.isReadable, "CPU texture copy released");
            Plugin.TrimCustomTextureMargins.Value = false;
            Refresh();
            Check(HealthbarPlugin.CustomTextureManager.GetEnemyHealthBarTexture().rect.width == 8,
                "trim option off");
            Plugin.TrimCustomTextureMargins.Value = true;
            texture.SetPixels32(new Color32[32]);
            texture.Apply();
            System.IO.File.WriteAllBytes(path, ImageConversion.EncodeToPNG(texture));
            HealthbarPlugin.CustomTextureManager.Dispose();
            Check(HealthbarPlugin.CustomTextureManager.GetEnemyHealthBarTexture() == null, "transparent fill fallback");
            System.IO.File.WriteAllBytes(path, new byte[20]);
            HealthbarPlugin.CustomTextureManager.Dispose();
            Check(HealthbarPlugin.CustomTextureManager.GetEnemyHealthBarTexture() == null, "invalid fill fallback");
        }
        finally
        {
            Destroy(texture);
            System.IO.File.Delete(path);
            System.IO.File.Delete(bg);
            System.IO.Directory.Delete(folder);
            HealthbarPlugin.CustomTextureManager.ReloadTextures();
            Plugin.UseCustomEnemyBackground.Value = false;
        }
        Refresh();
        Check(All(Normal).Length == 2 && All(Normal).All(c => c.GetComponentsInChildren<Image>().Single(g => g.name == "Fill")
            .sprite.texture.width == 1042), "bundled enemy texture reload");
        Check(HealthbarPlugin.CustomTextureManager.GetBossHealthBarTexture()?.texture.width == 1350,
            "bundled boss texture loaded");
        Plugin.UseCustomTextures.Value = false;
        Refresh();
    }

    private void CheckNames(bool oldVersion)
    {
        var code = GameLanguage.CurrentLanguage();
        results.Add($"Name check language {code}");
        bool chinese = code == LanguageCode.ZH || code == LanguageCode.ZH_TW || code == LanguageCode.ZH_CN;
        foreach (var (obj, key) in new[]
        {
            ("Bay Pirate Boss", "NAME_PIRATE_BOSS"),
            ("Blue Angel", "NAME_BLUEBLOOD_ANGEL"),
            ("Bay Pirate Hulk Kelp Variant", "NAME_PIRATE_BOSS_KELP"),
            ("Bay Gull Huge (1)(Clone)", "NAME_GULL_BOSS"),
            ("Bay Pirate Hulk", "NAME_PIRATE_HUGE"),
            ("Lost Lace Boss", "NAME_LOST_LACE"),
            ("Last Judge", "NAME_LAST_JUDGE"),
            ("Black_Thread_Core_Citadel (1)", "NAME_BLACK_THREAD_CORE"),
            ("Lace Boss2 New", "NAME_LACE")
        })
        {
            var target = Spawn(obj == "Blue Angel" ? 1750 : 400, obj);
            target.Hit(Attack(1));
            Tick();
            var label = All(Boss).Single().GetComponentsInChildren<Text>().Single(t => t.name == "Name");
            string expected = GameLanguage.Get(key, "Journal");
            results.Add($"LABEL {obj} -> {label.text} / expected {expected}");
            if (!oldVersion)
            {
                Check(label.text == expected && !string.IsNullOrWhiteSpace(expected) && !expected.StartsWith("!!")
                    && (!chinese || expected.Any(c => c >= 0x3400 && c <= 0x9fff)), "localized " + obj);
                if (chinese) Check(label.font.HasCharacter(expected[0]), "font supports first glyph of " + obj);
            }
            target.SetDead();
            Damage.ClearAllDamageTexts();
        }
        if (oldVersion) return;
        var resolver = typeof(Plugin).Assembly.GetType("HealthbarPlugin.BossNames");
        var resolve = AccessTools.Method(resolver, "FromObjectName");
        string Find(string obj, string room) => (string)resolve.Invoke(null, new object[] { obj, room });
        Check(Find("Dancer A", "Cog_Dancers_Boss") == GameLanguage.Get("NAME_CLOCKWORK_DANCER","Journal") &&
              Find("Dancer B", "Clover_10") == GameLanguage.Get("NAME_CLOVER_DANCER","Journal"),
              "duplicate actor IDs respect the scene");
        Check(Find("Head","Bay_Island_Basement_Boss") == GameLanguage.Get("NAME_BLUEBLOOD_WHALE","Journal")
            && Find("Head","Unrelated") == null, "whale head is scene-specific");
        Check(Find("Dock Guard Slasher","Dock_09") != Find("Dock Guard Thrower","Dock_09"),
            "separate title keys for the brothers");
        var missing = Spawn(190,"Missing Boss(Clone)");
        Extra(missing, 2);
        Tick();
        var text = All(Boss).Single().GetComponentsInChildren<Text>().Single(t => t.name == "Name");
        Check(chinese ? text.text == "强敌" || text.text == "強敵" : text.text == "Missing Boss", "unknown name fallback");
        var view = missing.GetComponent<HealthbarPlugin.BossHealthBar>();
        var viewType = typeof(HealthbarPlugin.HealthBarView);
        missing.gameObject.name = "Blue Angel";
        AccessTools.Field(viewType, "nextNameCheck").SetValue(view, -1f);
        Tick();
        Check(text.text == GameLanguage.Get("NAME_BLUEBLOOD_ANGEL","Journal"), "deferred name resolution");
        text.text = "outdated";
        AccessTools.Field(viewType, "displayedLanguage").SetValue(view, LanguageCode.N);
        Tick();
        Check(text.text == GameLanguage.Get("NAME_BLUEBLOOD_ANGEL","Journal"), "language cache invalidation");
        missing.SetDead();
        var unknown = Spawn(201, "Unknown Test Actor(Clone)");
        Extra(unknown, 1);
        Tick();
        var unknownView = unknown.GetComponent<HealthbarPlugin.BossHealthBar>();
        for (int i = 0; i < 3; ++i)
        {
            AccessTools.Field(viewType, "nextNameCheck").SetValue(unknownView, -1f);
            Tick();
        }
        Check((int)AccessTools.Field(viewType, "nameRetries").GetValue(unknownView) == 0 &&
            (chinese ? TextOf(Boss).Contains("强敌") || TextOf(Boss).Contains("強敵") : TextOf(Boss).Contains("Unknown Test Actor")),
            "unknown actor stops retrying without showing a localization key");
        unknown.SetDead();
        var childOwner = Spawn(500, "UnmappedController");
        var child = new GameObject("InactiveLinkedChild");
        child.SetActive(false);
        child.transform.SetParent(childOwner.transform);
        var linked = child.AddComponent<EnemyDeathEffectsRegular>();
        var record = EnemyJournalManager.GetRecord("Pirate Boss");
        Check(record != null, "real journal record available");
        var records = EnemyJournalManager.GetAllEnemies();
        int missingTranslations = records.Count(r => r == null || string.IsNullOrWhiteSpace((string)r.DisplayName)
            || (chinese && !((string)r.DisplayName).Any(c => c >= 0x3400 && c <= 0x9fff)));
        results.Add($"JOURNAL language={code}, total={records.Count}, missing={missingTranslations}");
        Check(records.Count > 0 && missingTranslations == 0, "journal display names available");
        AccessTools.Field(typeof(EnemyDeathEffects), "journalRecord").SetValue(linked, record);
        Extra(childOwner, 1);
        Tick();
        Check(TextOf(Boss).Contains((string)record.DisplayName), "inactive child with real journal record");
        childOwner.SetDead();
        Damage.ClearAllDamageTexts();
        var path = System.IO.Path.Combine(Paths.GameRootPath, "healthbar-name-cases.tsv");
        if (!System.IO.File.Exists(path)) return;
        int total = 0, bay = 0, mismatch = 0;
        foreach (var line in System.IO.File.ReadLines(path))
        {
            var parts = line.Split('\t');
            string value = Find(parts[1], parts[0]);
            string expected = GameLanguage.Get(parts[3], parts[2]);
            if (string.IsNullOrEmpty(value) || value != expected || value.StartsWith("!!"))
            {
                results.Add($"MISMATCH {parts[0]} / {parts[1]} -> {value} / expected {expected}");
                ++mismatch;
            }
            if (parts[0].StartsWith("bay_")) ++bay;
            ++total;
        }
        results.Add($"NAME CASES total={total}, bay={bay}, mismatch={mismatch}");
        Check(total > 0 && mismatch == 0, "name-only replay of selected scene objects");
    }

    private static PlayMakerFSM MakeFsm(GameObject target, string name, params FsmInt[] variables)
    {
        var wasActive = target.activeSelf;
        target.SetActive(false);
        var machine = target.AddComponent<PlayMakerFSM>();
        machine.enabled = false;
        machine.Fsm = new Fsm
        {
            Name = name, States = Array.Empty<FsmState>(),
            Events = Array.Empty<HutongGames.PlayMaker.FsmEvent>(),
            GlobalTransitions = Array.Empty<HutongGames.PlayMaker.FsmTransition>(),
            Variables = new HutongGames.PlayMaker.FsmVariables { IntVariables = variables }
        };
        target.SetActive(wasActive);
        return machine;
    }

    private static void State(PlayMakerFSM machine, string name)
    {
        var state = new FsmState(machine.Fsm) { Name = name };
        AccessTools.Field(typeof(Fsm), "activeState").SetValue(machine.Fsm, state);
    }

    private void CheckEncounters()
    {
        var root = new GameObject("Boss Scene");
        created.Add(root);
        void Bind(string room) => AccessTools.Method(Encounters, "Bind").Invoke(null,
            new object[] { room, root.transform, Damage.gameObject });
        void Clear() => AccessTools.Method(Encounters, "Clear").Invoke(null, null);
        var head = Spawn(400, "Giant Centipede Head");
        var tail = Spawn(400, "Giant Centipede Butt");
        head.transform.SetParent(root.transform);
        tail.transform.SetParent(root.transform);
        var room = SceneManager.CreateScene("Bellway_Centipede_Arena");
        AccessTools.Method(Encounters, "Enter").Invoke(null, new object[] { room, Damage.gameObject });
        SceneManager.MoveGameObjectToScene(root, room);
        Tick(0.3f);
        Check(AccessTools.Field(Encounters, "active").GetValue(null) != null,
            "deferred encounter binding after late Boss Scene creation");
        Tick();
        Check(!All(Boss).Any(), "Bell Eater stays hidden on spawn");
        Extra(head, 12);
        Extra(tail, 8);
        Tick();
        Check(All(Boss).Length == 1 && TextOf(Boss).Contains("780/800") && head.hp == 388 && tail.hp == 392,
            "Bell Eater combines both ends without writing either HP");
        head.hp = -75;
        Tick();
        Check(TextOf(Boss).Contains("317/800"), "negative end is included in the signed total");
        tail.hp = 75;
        Tick();
        Check(!All(Boss).Any() && !head.isDead && !tail.isDead, "combined zero hides without forcing a kill");
        Clear();
        head.SetDead();
        tail.SetDead();
        SceneManager.MoveGameObjectToScene(root, SceneManager.GetActiveScene());
        SceneManager.UnloadSceneAsync(room);

        var silk = Spawn(1204, "Silk Boss");
        silk.transform.SetParent(root.transform);
        var budgets = new[] {100,192,240,110,242,340}.Select((v,i) => new FsmInt("P" + (i+1) + " HP") { Value = v }).ToArray();
        var phase = MakeFsm(silk.gameObject, "Phase Control", budgets);
        State(phase, "P1");
        silk.hp = 100;
        Bind("cradle_03");
        Extra(silk, 6);
        Tick();
        Check(TextOf(Boss).Contains("1218/1224") && silk.hp == 94, "Silk uses actual phase budgets instead of prefab HP");
        silk.hp = -3;
        Tick();
        Check(TextOf(Boss).Contains("1121/1224"), "Silk retains overkill at phase boundary");
        State(phase, "P2");
        silk.hp += 192;
        Tick();
        Check(TextOf(Boss).Contains("1121/1224"), "Silk refill does not inflate the display");
        State(phase, "HP Check 3");
        silk.hp = 0;
        Tick();
        State(phase, "Stagger Pause");
        Tick();
        Check(TextOf(Boss).Contains("692/1224"), "Silk keeps remaining phases through the stagger");
        State(phase, "P6");
        silk.hp = 5;
        Tick();
        Check(TextOf(Boss).Contains("5/1224"), "Silk final phase");
        silk.hp = 0;
        Tick();
        Check(!All(Boss).Any(), "Silk clears at the end");
        State(phase, "P1");
        silk.hp = 100;
        Extra(silk, 9);
        Tick();
        Check(TextOf(Boss).Contains("1215/1224"), "Silk retry starts a fresh budget");
        Clear();
        silk.SetDead();
        Damage.ClearAllDamageTexts();

        var fire = new GameObject("Wisp Pyre Effigy");
        fire.transform.SetParent(root.transform);
        var coreHp = new FsmInt("HP") { Value = 250 };
        var core = MakeFsm(fire, "Take Damage", coreHp);
        var summon = MakeFsm(fire, "Summon Control");
        var exposed = new HutongGames.PlayMaker.FsmBool("Core Exposed");
        summon.FsmVariables.BoolVariables = new[] { exposed };
        State(summon, "Wait");
        State(core, "Idle");
        var arms = new List<PlayMakerFSM>();
        foreach (string suffix in new[] {"BL", "BR", "TL", "TR"})
        {
            var arm = new GameObject("Brazier Arm " + suffix);
            arm.transform.SetParent(fire.transform);
            var fsm = MakeFsm(arm, "wisp_brazier_arm", new FsmInt("HP") { Value = 100 });
            State(fsm, "Idle");
            arms.Add(fsm);
        }
        Bind("belltown_08");
        Tick();
        Check(!All(Boss).Any(), "Flame stays hidden before lantern damage");
        arms[0].FsmVariables.FindFsmInt("HP").Value -= 14;
        Tick();
        Check(TextOf(Boss).Contains("636/650") && TextOf(Boss).Contains(GameLanguage.Get("NAME_WISP_PYRE_EFFIGY", "Journal")),
            "Flame has one localized bar for all four lanterns and the core");
        State(arms[0], "Break");
        Tick();
        Check(TextOf(Boss).Contains("550/650"), "hit-count break contributes zero even with positive lantern HP");
        exposed.Value = true;
        Tick();
        Check(TextOf(Boss).Contains("250/650"), "exposed core ignores stale lantern HP");
        exposed.Value = false;
        foreach (var arm in arms) State(arm, "Pop Core");
        Tick();
        core.FsmVariables.FindFsmInt("HP").Value = 221;
        Tick();
        Check(TextOf(Boss).Contains("221/650") && !All(Popup).Any(), "core transitions without fabricated damage numbers");
        Refresh();
        Tick();
        Check(All(Boss).Length == 1, "special meter survives settings refresh without duplication");
        State(core, "Break");
        Tick();
        Check(!All(Boss).Any(), "Flame clears on scripted break");
        State(summon, "Retry");
        Tick();
        State(summon, "Wait");
        State(core, "Idle");
        exposed.Value = true;
        Tick();
        Check(TextOf(Boss).Contains("221/650"), "Flame retry resets broken parts");
        State(summon, "Final Hit");
        Tick();
        Check(!All(Boss).Any(), "Flame scripted victory hides a positive core value");
        Clear();
        root.SetActive(false);
    }

    private static int prefixes, postfixes, seenDamage;
    private static void BeforeOther(HitInstance __0) { ++prefixes; seenDamage = __0.DamageDealt; }
    private static void AfterOther() { ++postfixes; }

    private void CheckOtherObserver()
    {
        var other = new Harmony("local.healthbar.secondobserver");
        var actor = Spawn(30);
        int callbacks = 0;
        actor.TookDamage += () => ++callbacks;
        try
        {
            other.Patch(AccessTools.Method(typeof(HealthManager), "TakeDamage", new[] { typeof(HitInstance) }),
                prefix: new HarmonyMethod(typeof(RuntimeChecks), nameof(BeforeOther)),
                postfix: new HarmonyMethod(typeof(RuntimeChecks), nameof(AfterOther)));
            actor.Hit(Attack(7));
            Tick();
            Check(prefixes == 1 && postfixes == 1 && seenDamage == 7 && callbacks == 1 && actor.hp == 23 &&
                TextOf(Popup) == "-7", "second Harmony observer sees unmodified damage and one callback");
        }
        finally { other.UnpatchSelf(); actor.SetDead(); Damage.ClearAllDamageTexts(); }
    }

    private void Run()
    {
        Check(Harmony.GetAllPatchedMethods().Count(m => Harmony.GetPatchInfo(m).Owners.Contains(Plugin.PLUGIN_GUID)) == 9,
            "nine Harmony targets");
        CheckOtherObserver();
        var passive = Spawn(120);
        passive.Hit(Attack(2, false));
        passive.ApplyExtraDamage(2);
        passive.ApplyExtraDamage(Attack(1, false));
        Tick();
        Check(passive.hp == 115 && All(Boss).Length == 0 && All(Normal).Length == 0 && All(Popup).Length == 0,
            "non-player or unknown damage never opens UI");
        Extra(passive, 2);
        Tick();
        Check(TextOf(Boss).Contains("113/120") && TextOf(Popup) == "-2", "initial max after earlier unattributed damage");
        passive.ApplyExtraDamage(4);
        Tick();
        Check(TextOf(Boss).Contains("109/120") && TextOf(Popup) == "-2", "unattributed damage updates existing HP only");
        passive.SetDead();
        Damage.ClearAllDamageTexts();
        var mob = Spawn(105);
        Check(All(Normal).Length == 0 && All(Boss).Length == 0, "no UI on spawn");
        Extra(mob, 10);
        Tick();
        Check(TextOf(Normal) == "95/105" && All(Boss).Length == 0, "first hit and exact threshold");
        Check(TextOf(Popup) == "-10", "one damage popup");
        Check(All(Normal).Single().GetComponentsInChildren<Graphic>().All(g => !g.raycastTarget), "no UI input capture");
        mob.SetDead();
        Check(mob.hp == 95 && All(Normal).Length == 0, "positive HP SetDead hides immediately");
        mob.HealToMax();
        Tick();
        Check(All(Normal).Length == 0, "no automatic resurrection on heal");
        Extra(mob, 5);
        Tick();
        Check(TextOf(Normal) == "100/105", "reacquire on next hit");
        mob.gameObject.SetActive(false);
        mob.gameObject.SetActive(true);
        Tick();
        Check(!All(Normal).Any(), "same-frame object pooling");
        Extra(mob, 2);
        Tick();
        Check(TextOf(Normal) == "98/105", "max HP after pooling");
        Tick(2f);
        Check(!All(Normal).Any(), "timeout releases view");
        Extra(mob, 1);
        Tick();
        Check(TextOf(Normal) == "97/105", "timeout keeps maximum HP for next hit");
        mob.enabled = false;
        mob.enabled = true;
        Tick();
        Check(!All(Normal).Any(), "component-only disable and re-enable");
        Extra(mob, 2);
        Tick();
        mob.SendDeathEvent();
        Check(!All(Normal).Any(), "direct death event with HP left");
        Extra(mob, 2);
        Tick();
        mob.hp = 0;
        Tick();
        Check(!All(Normal).Any(), "zero HP without death flag");
        mob.RefillHP();
        Extra(mob, 1);
        Tick();
        mob.isDead = true;
        Tick();
        Check(!All(Normal).Any(), "direct isDead write");
        mob.RefillHP();
        Extra(mob, 4);
        Tick();
        mob.GetComponent<Collider2D>().enabled = false;
        Tick();
        Check(TextOf(Normal) == "101/105", "guarding or flying keeps the last confirmed hit");
        Plugin.KeepGuardingEnemies.Value = false;
        Tick();
        Check(!All(Normal).Any(), "temporary collider hide");
        mob.GetComponent<Collider2D>().enabled = true;
        Tick();
        Check(TextOf(Normal) == "101/105", "recover after temporary hide");
        Plugin.KeepGuardingEnemies.Value = true;
        Tick(6f);
        Check(!All(Normal).Any() && !All(Popup).Any(), "bar and popups expire");
        Plugin.ShowEnemyHealthBar.Value = false;
        Extra(mob, 3);
        Tick();
        Check(!All(Normal).Any() && TextOf(Popup) == "-3", "damage independent of hidden bars");
        Plugin.ShowDamageText.Value = false;
        Plugin.ShowEnemyHealthBar.Value = true;
        Tick();
        Check(TextOf(Normal) == "98/105" && !All(Popup).Any(), "re-enable bar and clear popups");
        mob.SetIsDead(true);
        Check(!All(Normal).Any(), "SetIsDead(true)");
        var carried = Spawn(65, "Skarr Scout");
        Extra(carried, 10);
        Tick();
        carried.hp = 65;
        Tick();
        Check(!All(Normal).Any(), "direct refill on a carried enemy leaves no full bar");
        Extra(carried, 3);
        Tick();
        Check(TextOf(Normal) == "62/65", "a fresh hit after direct refill reacquires the same object");
        carried.transform.localScale = new Vector3(-1, 1, 1);
        Tick();
        Check(All(Normal).Single().transform.lossyScale.x > 0, "turning enemy does not mirror the canvas");
        carried.SetDead();
        // PR #4 and issue #3: direct negative HP without a death callback.
        var overkill = Spawn(200, "Last Judge");
        Extra(overkill, 1);
        Tick();
        Check(TextOf(Boss).Contains("199/200"), "boss visible before overkill");
        overkill.hp = -7;
        Tick();
        Check(!overkill.isDead && !All(Boss).Any() && !TextOf(Boss).Contains("-7"),
            "negative boss HP removes bar and label without a death event");

        // PR #7: damage numbers must work with both kinds of health bars off.
        Plugin.ShowEnemyHealthBar.Value = false;
        Plugin.ShowBossHealthBar.Value = false;
        Plugin.ShowDamageText.Value = true;
        Damage.ClearAllDamageTexts();
        var textOnlyMob = Spawn(20);
        var textOnlyBoss = Spawn(230, "Last Judge");
        Extra(textOnlyMob, 3);
        Extra(textOnlyBoss, 9);
        Tick();
        Check(!All(Normal).Any() && !All(Boss).Any() && All(Popup).Length == 2 &&
            TextOf(Popup).Contains("-3") && TextOf(Popup).Contains("-9"),
            "both bar types off still allow damage numbers for both targets");
        Check(!(bool)AccessTools.Property(Coordinator, "HasWork").GetValue(null), "numbers alone do not need bar ticks");
        textOnlyMob.SetDead();
        textOnlyBoss.SetDead();
        Damage.ClearAllDamageTexts();
        Plugin.ShowDamageText.Value = false;
        var disabled = Spawn(25);
        Extra(disabled, 4);
        Tick();
        Check(disabled.hp == 21 && !All(Popup).Any() && !(bool)AccessTools.Property(Coordinator, "HasWork").GetValue(null),
            "all displays off leaves damage untouched and needs no bar ticks");
        Plugin.ShowEnemyHealthBar.Value = true;
        Plugin.ShowBossHealthBar.Value = true;
        Plugin.ShowDamageText.Value = false;
        var a = Spawn(220, "Flower Queen Boss");
        var b = Spawn(250, "Splinter Queen");
        Extra(a, 130);
        Extra(b, 1);
        Tick();
        Check(All(Boss).Length == 2 && TextOf(Boss).Contains("90/220"), "two bosses keep classification after damage");
        Check(TextOf(Boss).Contains(GameLanguage.Get("NAME_FLOWER_QUEEN", "Journal")) &&
            TextOf(Boss).Contains(GameLanguage.Get("NAME_SPLINTER_QUEEN", "Journal")),
            "Nyleth and Sister Splinter labels stay attached to their own bars");
        Check(All(Boss).Select(Slot).Distinct().Count() == 2, "separate slots");
        Check(All(Boss).Single(c => c.GetComponentsInChildren<Text>().Any(t => t.text == "90/220"))
            .GetComponentsInChildren<Text>().Single(t => t.name == "Health").color == Color.white,
            "auto-white applies to boss labels");
        a.transform.position = new Vector3(25, 0, 0);
        Tick();
        Check(Plugin.BossRange.Value == 40 && All(Boss).Length == 2, "wider default boss range");
        Plugin.BossRange.Value = 20;
        Tick();
        Check(Slot(All(Boss).Single()) == 42f, "off-screen boss frees slot");
        Plugin.BossRange.Value = 40;
        Plugin.BossHideDelay.Value = 5;
        Tick(3f);
        Check(All(Boss).Length == 2, "custom range and timeout keep distant bosses");
        Plugin.BossHideDelay.Value = 0;
        Plugin.BossRange.Value = 20;
        a.transform.position = Vector3.zero;
        Tick();
        a.hp = 0;
        Tick();
        Check(Slot(All(Boss).Single()) == 42f && TextOf(Boss).Contains("249/250"), "dead boss frees slot");
        Plugin.BossHealthBarShape.Value = 2;
        Plugin.BossHealthBarBottomPosition.Value = false;
        Plugin.UseCustomTextures.Value = false;
        Refresh();
        Tick();
        var boss = All(Boss).Single();
        var fill = boss.GetComponentsInChildren<Image>().Single(g => g.name == "Fill");
        Check(Slot(boss) == -42f && fill.sprite.texture.width == 128 &&
            Mathf.Approximately(fill.fillAmount, 249f / 250f), "top layout and shared rounded fallback");
        Check(((RectTransform)boss.transform.Find("Panel/Name")).anchoredPosition.y < 0, "top boss name stays on screen");
        Plugin.BossHealthThreshold.Value = 250;
        Tick();
        Check(!All(Boss).Any() && TextOf(Normal) == "249/250", "live threshold switch leaves one bar");
        b.RefillHP();
        Tick();
        Check(!All(Normal).Any() && !All(Boss).Any(), "refill clears prior life");
        Extra(Spawn(5000), 5);
        Tick();
        Check(!All(Boss).Any(), "over-cap target filtered");
        var noDamage = Spawn(22);
        Extra(noDamage, 0);
        Tick();
        Check(!All(Normal).Any(), "zero damage does not activate UI");
        Plugin.ShowDamageText.Value = true;
        mob.RefillHP();
        mob.ApplyTagDamage(new DamageTag.DamageTagInstance { amount = 7, isHeroDamage = true });
        Tick();
        Check(TextOf(Normal) == "98/105" && TextOf(Popup) == "-7", "tag damage counted once");
        mob.gameObject.SetActive(false);
        Tick(6f);
        var shared = Spawn(300, "Core");
        var limb = Spawn(10, "Limb");
        AccessTools.Field(typeof(HealthManager), "sendDamageTo").SetValue(limb, shared);
        var attack = new HitInstance
        {
            Source = gameObject, IsHeroDamage = true, DamageDealt = 6, AttackType = AttackTypes.Generic, Multiplier = 1f
        };
        limb.Hit(attack);
        Tick();
        Check(limb.hp == 10 && shared.hp == 294 && TextOf(Boss).Contains("294/300") &&
            !All(Normal).Any() && TextOf(Popup) == "-6", "Hit to TakeDamage on shared health");
        shared.gameObject.SetActive(false);
        Tick(6f);
        var regular = Spawn(24);
        regular.Hit(attack);
        Tick();
        Check(TextOf(Normal) == "18/24" && TextOf(Popup) == "-6", "ordinary Hit through TakeDamage");
        Tick(6f);
        regular.TookDamage += () => Extra(regular, 2);
        regular.Hit(attack);
        Tick();
        Check(TextOf(Normal) == "10/24" && All(Popup).Length == 2 &&
            TextOf(Popup).Contains("-6") && TextOf(Popup).Contains("-2"), "nested hit counts once per amount");
        Extra(regular, 14);
        Tick();
        Check(regular.isDead && !All(Normal).Any() && TextOf(Popup).Contains("-14"), "lethal hit keeps popup only");
        Tick(6f);
        var recycled = Spawn(26);
        recycled.TookDamage += () => { recycled.gameObject.SetActive(false); recycled.gameObject.SetActive(true); };
        recycled.Hit(attack);
        Tick();
        Check(!All(Normal).Any(), "in-flight postfix cannot reopen a pooled target");
        Damage.ClearAllDamageTexts();
        var switched = Spawn(30);
        switched.TookDamage += () => AccessTools.Method(typeof(Plugin), "OnSceneChanged").Invoke(Plugin.Instance,
            new object[] { SceneManager.GetActiveScene(), default(Scene) });
        switched.Hit(attack);
        Tick();
        Check(!All(Normal).Any() && !All(Popup).Any(), "in-flight hit lost across scene change");
        var replacement = Spawn(32);
        Extra(replacement, 8);
        Tick();
        Check(TextOf(Normal) == "24/32", "next spawn is independent");
        // Call just our handler. Switching the game itself to a fabricated scene
        // invokes unrelated world loading logic that requires real level assets.
        AccessTools.Method(typeof(Plugin), "OnSceneChanged").Invoke(Plugin.Instance,
            new object[] { SceneManager.GetActiveScene(), default(Scene) });
        Check(!All(Normal).Any() && !All(Popup).Any(), "scene callback clears UI and damage queue");
        Extra(replacement, 1);
        Tick();
        Plugin.HealthBarNumbersVerticalOffset.Value = 0.85f;
        Plugin.HealthBarNumbersInsideBar.Value = true;
        Refresh();
        Tick();
        Check(All(Normal).Single().GetComponentInChildren<Text>().rectTransform.anchoredPosition.y == 0f,
            "inside numbers use local offset");
        Plugin.HealthBarNumbersInsideBar.Value = false;
        Refresh();
        Tick();
        Check(Mathf.Approximately(All(Normal).Single().GetComponentInChildren<Text>().rectTransform.anchoredPosition.y, 97.5f),
            "outside offset restored");
        Plugin.ShowHealthBarNumbers.Value = false;
        Refresh();
        Tick();
        Check(!All(Normal).Single().GetComponentsInChildren<Text>().Any(), "disable HP numbers");
        Plugin.ShowHealthBarNumbers.Value = true;
        Plugin.HealthBarShape.Value = 2;
        Refresh();
        Tick();
        var sibling = Spawn(42);
        Extra(sibling, 3);
        Tick();
        Check(All(Normal).Length == 2 && All(Normal).Select(c => c.GetComponentInChildren<Image>().sprite)
            .Distinct().Count() == 1, "shared rounded sprite");
        Plugin.HealthBarFillMarginTop.Value = 40;
        Plugin.HealthBarFillMarginBottom.Value = 40;
        Refresh();
        var rect = All(Normal).First().transform.Find("Panel/Background/Fill").GetComponent<RectTransform>();
        Check(Mathf.Approximately(rect.rect.height, 1f), "large margins preserve one pixel");
        Plugin.HealthBarFillMarginLeft.Value = 4;
        Plugin.HealthBarFillMarginRight.Value = 6;
        Refresh();
        rect = All(Normal).First().transform.Find("Panel/Background/Fill").GetComponent<RectTransform>();
        Check(rect.offsetMin.x == 4 && rect.offsetMax.x == -6, "normal left and right margins are independent");
        CheckCustomTexture();
        sibling.SetDead();
        replacement.SetDead();
        Check(!All(Normal).Any(), "round bars and numbers removed together");
        AccessTools.Method(typeof(HealthbarPlugin.ConfigGUI), "ResetToDefaults").Invoke(Damage.GetComponent<HealthbarPlugin.ConfigGUI>(), null);
        Check(Plugin.HealthBarNumbersVerticalOffset.Value == 0.3f && Plugin.BossHealthThreshold.Value == 105 &&
            Plugin.DamageTextColor.Value == "#DC143CFF" && !Plugin.UseCustomTextures.Value, "reset to bound defaults");
        Damage.ClearAllDamageTexts();
        Plugin.DamageTextColor.Value = "#FF000080";
        for (int i = 1; i <= 40; i++) Damage.ShowDamageText(Vector3.zero, i);
        var popupValues = All(Popup).Select(c => -int.Parse(c.GetComponentInChildren<Text>().text)).OrderBy(v => v);
        Check(popupValues.SequenceEqual(Enumerable.Range(9,32)), "newest 32 simultaneous hits survive");
        Tick(1f);
        Check(All(Popup).All(c => Mathf.Abs(c.GetComponentInChildren<Text>().color.a - 0.251f) < 0.01f),
            "configured alpha respected during fade");
        Tick(6f);
        var nested = Spawn(70);
        nested.TookDamage += () => nested.ApplyExtraDamage(2);
        nested.Hit(attack);
        Tick();
        Check(TextOf(Popup) == "-6" && TextOf(Normal) == "62/70", "nested unknown damage excluded from player's total");
        nested.SetDead();
        Tick(6f);
        for (int i = 0; i < 100; ++i)
        {
            replacement.RefillHP();
            Extra(replacement, 1);
            Tick();
            replacement.SetDead();
        }
        Check(!All(Normal).Any() && !All(Boss).Any(), "100 repeated lifetimes leave no active bars");
        Tick(6f);
        Check(!All(Popup).Any(), "burst expires");
        CheckEncounters();
        Plugin.DamageTextColor.Value = " 00FF00FF ";
        Damage.ShowDamageText(Vector3.zero, 7);
        Check(All(Popup).Single().GetComponentInChildren<Text>().color == Color.green, "pasted hex without hash or with spaces");
        Damage.ClearAllDamageTexts();
        replacement.RefillHP();
        Extra(replacement, 1);
        Tick();
        Plugin.Instance.enabled = false;
        Check(!All(Boss).Any() && !All(Normal).Any() && !All(Popup).Any(), "plugin disable cleans all UI");
        Extra(replacement, 1);
        Check(!All(Normal).Any() && !All(Popup).Any(), "disabled hooks do not recreate UI");
        Plugin.Instance.enabled = true;
        Extra(replacement, 2);
        Tick();
        Check(TextOf(Normal) == "28/32" && TextOf(Popup) == "-2", "enable after disable");
        Plugin.Instance.enabled = false;
    }
}
