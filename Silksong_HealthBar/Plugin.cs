using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HealthbarPlugin
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.Xiaohai.HealthbarAndDamageShow";
        public const string PluginName = "Healthbar&DamageShow";
        public const string PluginVersion = "2.1.4";

        internal const float EnemyFillMarginMaximum = 40f;
        internal const float BossFillMarginMaximum = 80f;

        // Keep the old constant names for binary/source compatibility with integrations.
        public const string PLUGIN_GUID = PluginGuid;
        public const string PLUGIN_NAME = PluginName;
        public const string PLUGIN_VERSION = PluginVersion;

        public static Plugin Instance { get; private set; }
        public static ManualLogSource logger;

        public static ConfigEntry<bool> ShowEnemyHealthBar;
        public static ConfigEntry<bool> ShowBossHealthBar;
        public static ConfigEntry<bool> ShowDamageText;
        public static ConfigEntry<KeyCode> ConfigGUI_Hotkey;

        public static ConfigEntry<float> DamageTextDuration;
        public static ConfigEntry<int> DamageTextFontSize;
        public static ConfigEntry<string> DamageTextColor;
        public static ConfigEntry<bool> DamageTextUseSign;

        public static ConfigEntry<string> HealthBarFillColor;
        public static ConfigEntry<string> HealthBarBackgroundColor;
        public static ConfigEntry<float> HealthBarWidth;
        public static ConfigEntry<float> HealthBarHeight;
        public static ConfigEntry<bool> ShowHealthBarNumbers;
        public static ConfigEntry<int> HealthBarNumbersFontSize;
        public static ConfigEntry<string> HealthBarNumbersColor;
        public static ConfigEntry<float> HealthBarHideDelay;
        public static ConfigEntry<float> HealthBarNumbersVerticalOffset;
        public static ConfigEntry<bool> HealthBarNumbersInsideBar;
        public static ConfigEntry<bool> HealthBarNumbersAutoWhiteOnLowHealth;
        public static ConfigEntry<float> HealthBarFillMarginTop;
        public static ConfigEntry<float> HealthBarFillMarginBottom;
        public static ConfigEntry<float> HealthBarFillMarginLeft;
        public static ConfigEntry<float> HealthBarFillMarginRight;
        public static ConfigEntry<float> BossHideDelay;
        public static ConfigEntry<float> BossRange;
        public static ConfigEntry<bool> KeepGuardingEnemies;

        public static ConfigEntry<int> BossHealthThreshold;
        public static ConfigEntry<string> BossHealthBarFillColor;
        public static ConfigEntry<string> BossHealthBarBackgroundColor;
        public static ConfigEntry<float> BossHealthBarWidth;
        public static ConfigEntry<float> BossHealthBarHeight;
        public static ConfigEntry<bool> BossHealthBarBottomPosition;
        public static ConfigEntry<string> BossHealthBarNameColor;
        public static ConfigEntry<bool> ShowBossHealthBarNumbers;
        public static ConfigEntry<string> BossHealthBarNumbersColor;
        public static ConfigEntry<float> BossMaxHealth;
        public static ConfigEntry<float> BossHealthBarFillMarginTop;
        public static ConfigEntry<float> BossHealthBarFillMarginBottom;
        public static ConfigEntry<float> BossHealthBarFillMarginLeft;
        public static ConfigEntry<float> BossHealthBarFillMarginRight;

        public static ConfigEntry<int> HealthBarShape;
        public static ConfigEntry<int> BossHealthBarShape;
        public static ConfigEntry<int> HealthBarCornerRadius;
        public static ConfigEntry<int> BossHealthBarCornerRadius;

        public static ConfigEntry<bool> UseCustomTextures;
        public static ConfigEntry<int> CustomTextureScaleMode;
        public static ConfigEntry<bool> TrimCustomTextureMargins;
        public static ConfigEntry<bool> UseCustomEnemyBackground;
        public static ConfigEntry<bool> UseCustomBossBackground;

        private Harmony harmony;
        private GameObject runtimeRoot;

        private void Awake()
        {
            Instance = this;
            logger = Logger;
            try
            {
                Config.SaveOnConfigSet = false;
                BindConfiguration();
                NormalizeValues();
                SaveSettings();
                ValidateGameApi();
                CustomTextureManager.Initialize();
                runtimeRoot = new GameObject("HealthBar.Runtime");
                DontDestroyOnLoad(runtimeRoot);
                runtimeRoot.AddComponent<DamageTextManager>();
                runtimeRoot.AddComponent<ConfigGUI>();
                harmony = new Harmony(PluginGuid);
                harmony.PatchAll(typeof(Plugin).Assembly);
                SceneManager.activeSceneChanged += OnSceneChanged;
                Ready = true;
                Logger.LogInfo($"{PluginName} v{PluginVersion} 已加载，按 {ConfigGUI_Hotkey.Value} 打开设置。");
            }
            catch (Exception exception)
            {
                Logger.LogError($"初始化失败，血条已停用。{exception}");
                enabled = false;
                Shutdown();
            }
        }

        internal static bool Ready { get; private set; }

        internal void NormalizeValues()
        {
            foreach (var pair in Config)
            {
                var entry = pair.Value;
                if (entry.BoxedValue is float value && (float.IsNaN(value) || float.IsInfinity(value)))
                    entry.BoxedValue = entry.DefaultValue;
            }
            if (ConfigGUI_Hotkey.Value == KeyCode.None) ConfigGUI_Hotkey.Value = KeyCode.Home;
        }

        internal void SaveSettings()
        {
            try { Config.Save(); }
            catch (Exception error) { Logger.LogWarning($"配置写入失败，本次仅在内存生效。{error.Message}"); }
        }

        private void OnEnable()
        {
            if (runtimeRoot == null) return;
            runtimeRoot.SetActive(true);
            Ready = true;
            EncounterBars.Enter(SceneManager.GetActiveScene(), runtimeRoot);
        }

        private void OnDisable()
        {
            Ready = false;
            OnSceneChanged(default, default);
            if (runtimeRoot != null) runtimeRoot.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!Ready) return;
            EncounterBars.Tick(Time.unscaledTime);
            if (!HealthBarCoordinator.HasWork) return;
            var hero = HeroController.UnsafeInstance;
            HealthBarCoordinator.Tick(hero == null ? (Vector3?)null : hero.transform.position, Time.unscaledTime);
        }

        private void OnSceneChanged(Scene from, Scene to)
        {
            EncounterBars.Clear();
            BossNames.ClearReports();
            HealthBarCoordinator.RemoveAllViews();
            if (DamageTextManager.Instance != null) DamageTextManager.Instance.ClearAllDamageTexts();
            if (Ready) EncounterBars.Enter(to, runtimeRoot);
        }

        private void OnDestroy()
        {
            Shutdown();
            logger = null;
            Instance = null;
        }

        private void Shutdown()
        {
            Ready = false;
            SceneManager.activeSceneChanged -= OnSceneChanged;
            try { harmony?.UnpatchSelf(); }
            catch (Exception error) { Logger.LogWarning(error); }
            harmony = null;
            EncounterBars.Clear();
            HealthBarCoordinator.RemoveAllViews();
            CustomTextureManager.Dispose();
            RoundedSpriteCache.Dispose();
            if (runtimeRoot != null) Destroy(runtimeRoot);
            runtimeRoot = null;
        }

        private static void ValidateGameApi()
        {
            MethodInfo takeDamage = AccessTools.Method(typeof(HealthManager), "TakeDamage", new[] { typeof(HitInstance) });
            PropertyInfo sendDamageTo = AccessTools.Property(typeof(HealthManager), "SendDamageTo");
            FieldInfo hp = AccessTools.Field(typeof(HealthManager), "hp");

            if (takeDamage == null || sendDamageTo == null || hp?.FieldType != typeof(int)
                || AccessTools.Field(typeof(HealthManager), "isDead")?.FieldType != typeof(bool)
                || AccessTools.Field(typeof(HitInstance), "IsHeroDamage")?.FieldType != typeof(bool))
            {
                throw new MissingMemberException("游戏版本不匹配，请检查 TakeDamage、SendDamageTo、hp、isDead 和 IsHeroDamage。");
            }
        }

        private void BindConfiguration()
        {
            ShowEnemyHealthBar = Config.Bind("Display", "ShowEnemyHealthBar", true, "是否显示普通敌人血条 / Show normal enemy health bars");
            ShowBossHealthBar = Config.Bind("Display", "ShowBossHealthBar", true, "是否显示 BOSS 血条 / Show boss health bars");
            ShowDamageText = Config.Bind("Display", "ShowDamageText", true, "是否显示伤害数字 / Show damage numbers");
            ConfigGUI_Hotkey = Config.Bind("Display", "ConfigGUI_Hotkey", KeyCode.Home, "配置面板热键 / Configuration panel hotkey");

            DamageTextDuration = BindRange("DamageText", "Duration", 2f, 0.1f, 10f, "伤害数字持续时间 / Damage number duration");
            DamageTextFontSize = BindRange("DamageText", "FontSize", 55, 10, 160, "伤害数字字号 / Damage number font size");
            DamageTextColor = Config.Bind("DamageText", "DamageColor", "#DC143CFF", "伤害数字颜色 / Damage number color");
            DamageTextUseSign = Config.Bind("DamageText", "UseSign", true, "伤害数字是否显示符号 / Prefix damage numbers with a sign");

            HealthBarFillColor = Config.Bind("HealthBar", "FillColor", "#BEB8B8FF", "普通血条填充颜色 / Enemy bar fill color");
            HealthBarBackgroundColor = Config.Bind("HealthBar", "BackgroundColor", "#00000085", "普通血条背景颜色 / Enemy bar background color");
            HealthBarWidth = BindRange("HealthBar", "Width", 135f, 32f, 1000f, "普通血条宽度 / Enemy bar width");
            HealthBarHeight = BindRange("HealthBar", "Height", 25f, 6f, 160f, "普通血条高度 / Enemy bar height");
            ShowHealthBarNumbers = Config.Bind("HealthBar", "ShowNumbers", true, "显示当前/最大血量 / Show current/max health");
            HealthBarNumbersFontSize = BindRange("HealthBar", "NumbersFontSize", 32, 8, 120, "普通血条字号 / Enemy health text size");
            HealthBarNumbersColor = Config.Bind("HealthBar", "NumbersColor", "#0E0404FF", "普通血量文字颜色 / Enemy health text color");
            HealthBarHideDelay = BindRange("HealthBar", "HideDelay", 1.5f, 0.1f, 60f, "无变化后隐藏延迟 / Hide delay after a hit");
            HealthBarNumbersVerticalOffset = BindRange("HealthBar", "NumbersVerticalOffset", 0.3f, -3f, 3f, "血量文字垂直偏移 / Health text vertical offset");
            HealthBarNumbersInsideBar = Config.Bind("HealthBar", "NumbersInsideBar", false, "在血条内部显示数值 / Put health text inside the bar");
            HealthBarNumbersAutoWhiteOnLowHealth = Config.Bind("HealthBar", "NumbersAutoWhiteOnLowHealth", true, "低血量时使用白字 / Use white text at low health");
            HealthBarFillMarginTop = BindRange("HealthBar", "FillMarginTop", 2f, 0f, EnemyFillMarginMaximum, "填充上边距 / Fill top margin");
            HealthBarFillMarginBottom = BindRange("HealthBar", "FillMarginBottom", 2f, 0f, EnemyFillMarginMaximum, "填充下边距 / Fill bottom margin");
            HealthBarFillMarginLeft = BindRange("HealthBar", "FillMarginLeft", 0f, 0f, EnemyFillMarginMaximum, "填充左边距 / Fill left margin");
            HealthBarFillMarginRight = BindRange("HealthBar", "FillMarginRight", 0f, 0f, EnemyFillMarginMaximum, "填充右边距 / Fill right margin");
            KeepGuardingEnemies = Config.Bind("HealthBar", "KeepWhileGuarding", true, "受击后短暂保留格挡或飞行中的血条 / Keep bars during temporary collider changes until timeout");
            BossHideDelay = BindRange("BossHealthBar", "HideDelay", 0f, 0f, 60f, "0 跟随普通血条 / Seconds after last hit, 0 uses normal delay");
            BossRange = BindRange("BossHealthBar", "DisplayRange", 40f, 5f, 100f, "普通 BOSS 血条显示距离 / Standard boss bar range");
            HealthBarShape = BindRange("HealthBar", "Shape", 1, 1, 2, "形状：1=矩形，2=圆角 / 1=rectangle, 2=rounded");
            HealthBarCornerRadius = BindRange("HealthBar", "CornerRadius", 30, 0, 128, "普通血条圆角半径 / Enemy bar corner radius");

            BossHealthThreshold = BindRange("BossHealthBar", "HealthThreshold", 105, 1, 1000000, "初始血量大于此值时使用 BOSS 血条 / Boss threshold");
            BossHealthBarFillColor = Config.Bind("BossHealthBar", "FillColor", "#BEB8B8FF", "BOSS 血条填充颜色 / Boss bar fill color");
            BossHealthBarBackgroundColor = Config.Bind("BossHealthBar", "BackgroundColor", "#00000080", "BOSS 血条背景颜色 / Boss bar background color");
            BossHealthBarWidth = BindRange("BossHealthBar", "Width", 900f, 100f, 3000f, "BOSS 血条宽度 / Boss bar width");
            BossHealthBarHeight = BindRange("BossHealthBar", "Height", 25f, 6f, 200f, "BOSS 血条高度 / Boss bar height");
            BossHealthBarBottomPosition = Config.Bind("BossHealthBar", "BottomPosition", true, "BOSS 血条位于屏幕下方 / Put boss bars at the bottom");
            BossHealthBarNameColor = Config.Bind("BossHealthBar", "NameColor", "#0E0404FF", "BOSS 名称颜色 / Boss name color");
            ShowBossHealthBarNumbers = Config.Bind("BossHealthBar", "ShowNumbers", true, "显示 BOSS 当前/最大血量 / Show boss health numbers");
            BossHealthBarNumbersColor = Config.Bind("BossHealthBar", "NumbersColor", "#0E0404FF", "BOSS 血量文字颜色 / Boss health text color");
            BossMaxHealth = BindRange("BossHealthBar", "BossMaxHealth", 3000f, 1f, 10000000f, "血条跟踪的最大合理血量 / Maximum health accepted by the overlay");
            BossHealthBarFillMarginTop = BindRange("BossHealthBar", "FillMarginTop", 2f, 0f, BossFillMarginMaximum, "BOSS 填充上边距 / Boss fill top margin");
            BossHealthBarFillMarginBottom = BindRange("BossHealthBar", "FillMarginBottom", 2f, 0f, BossFillMarginMaximum, "BOSS 填充下边距 / Boss fill bottom margin");
            BossHealthBarFillMarginLeft = BindRange("BossHealthBar", "FillMarginLeft", 2f, 0f, BossFillMarginMaximum, "BOSS 填充左边距 / Boss fill left margin");
            BossHealthBarFillMarginRight = BindRange("BossHealthBar", "FillMarginRight", 2f, 0f, BossFillMarginMaximum, "BOSS 填充右边距 / Boss fill right margin");
            BossHealthBarShape = BindRange("BossHealthBar", "Shape", 1, 1, 2, "形状：1=矩形，2=圆角 / 1=rectangle, 2=rounded");
            BossHealthBarCornerRadius = BindRange("BossHealthBar", "CornerRadius", 30, 0, 128, "BOSS 血条圆角半径 / Boss bar corner radius");

            UseCustomTextures = Config.Bind("CustomTexture", "Enabled", false, "使用 Texture 文件夹中的自定义材质 / Use custom textures");
            CustomTextureScaleMode = BindRange("CustomTexture", "ScaleMode", 1, 1, 2, "1=拉伸，2=保持比例 / 1=stretch, 2=preserve aspect");
            TrimCustomTextureMargins = Config.Bind("CustomTexture", "TrimTransparentMargins", true, "自动裁剪填充贴图外围透明像素 / Trim transparent outer pixels from fill textures");
            UseCustomEnemyBackground = Config.Bind("CustomTexture", "EnemyBackgroundEnabled", false, "使用 BG_Enemy.png / Use BG_Enemy.png");
            UseCustomBossBackground = Config.Bind("CustomTexture", "BossBackgroundEnabled", false, "使用 BG_Boss.png / Use BG_Boss.png");
        }

        private ConfigEntry<int> BindRange(string section, string key, int value, int min, int max, string description)
        {
            return Config.Bind(section, key, value, new ConfigDescription(description, new AcceptableValueRange<int>(min, max)));
        }

        private ConfigEntry<float> BindRange(string section, string key, float value, float min, float max, string description)
        {
            return Config.Bind(section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(min, max)));
        }
    }
}
