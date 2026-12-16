using UnityEngine;
using BepInEx.Configuration;
using System.Collections.Generic;

namespace HealthbarPlugin
{
    public class ConfigGUI : MonoBehaviour
    {
        private bool showGUI;
        private volatile bool dirty;
        private float applyAt = float.PositiveInfinity;
        private void Changed(object sender, SettingChangedEventArgs args) => dirty = true;
        private Rect windowRect = new Rect(20, 20, 400, 600);
        private Vector2 scrollPosition = Vector2.zero;
        private bool isEnglish = false; // 默认中文
        private CursorLockMode previousCursorLockMode;
        private bool previousCursorVisible;

        // 语言文本字典
        private Dictionary<string, string> texts = new Dictionary<string, string>
        {
            // 窗口标题
            {"window_title_cn", "Silksong HealthBar 配置面板"},
            {"window_title_en", "Silksong HealthBar Config Panel"},

            // 分组标题
            {"display_settings_cn", "=== 显示开关配置 ==="},
            {"display_settings_en", "=== Display Settings ==="},
            {"damage_text_settings_cn", "=== 伤害文本配置 ==="},
            {"damage_text_settings_en", "=== Damage Text Settings ==="},
            {"healthbar_settings_cn", "=== 血条配置 ==="},
            {"healthbar_settings_en", "=== Health Bar Settings ==="},
            {"boss_settings_cn", "=== BOSS血条配置 ==="},
            {"boss_settings_en", "=== Boss Health Bar Settings ==="},

            // 配置项
            {"show_enemy_healthbar_cn", "显示普通敌人血条"},
            {"show_enemy_healthbar_en", "Show Normal Enemy Health Bars"},
            {"show_boss_healthbar_cn", "显示BOSS血条"},
            {"show_boss_healthbar_en", "Show Boss Health Bars"},
            {"show_damage_text_cn", "显示伤害文本"},
            {"show_damage_text_en", "Show Damage Text"},
            {"damage_text_use_sign_cn", "显示+/-符号"},
            {"damage_text_use_sign_en", "Show +/- Signs"},
            {"damage_text_use_sign_label_cn", "伤害文本使用符号:"},
            {"damage_text_use_sign_label_en", "Damage Text Use Signs:"},

            // 滑块标签
            {"damage_text_duration_cn", "伤害文本持续时间"},
            {"damage_text_duration_en", "Damage Text Duration"},
            {"damage_text_fontsize_cn", "伤害文本字体大小"},
            {"damage_text_fontsize_en", "Damage Text Font Size"},
            {"damage_text_color_cn", "伤害文本颜色 (十六进制):"},
            {"damage_text_color_en", "Damage Text Color (Hex):"},

            {"healthbar_fill_color_cn", "血条填充颜色 (十六进制):"},
            {"healthbar_fill_color_en", "Health Bar Fill Color (Hex):"},
            {"healthbar_background_color_cn", "血条背景颜色 (十六进制):"},
            {"healthbar_background_color_en", "Health Bar Background Color (Hex):"},

            {"healthbar_width_cn", "血条宽度"},
            {"healthbar_width_en", "Health Bar Width"},
            {"healthbar_height_cn", "血条高度"},
            {"healthbar_height_en", "Health Bar Height"},
            {"show_healthbar_numbers_cn", "显示血量数字"},
            {"show_healthbar_numbers_en", "Show Health Numbers"},
            {"healthbar_numbers_fontsize_cn", "血量数字字体大小"},
            {"healthbar_numbers_fontsize_en", "Health Numbers Font Size"},
            {"healthbar_numbers_color_cn", "血量数字颜色 (十六进制):"},
            {"healthbar_numbers_color_en", "Health Numbers Color (Hex):"},
            {"healthbar_hide_delay_cn", "血条隐藏延迟"},
            {"healthbar_hide_delay_en", "Health Bar Hide Delay"},
            {"healthbar_numbers_vertical_offset_cn", "血量数字垂直偏移"},
            {"healthbar_numbers_vertical_offset_en", "Health Numbers Vertical Offset"},
            {"healthbar_numbers_inside_bar_cn", "血量数字显示在血条内部"},
            {"healthbar_numbers_inside_bar_en", "Show Health Numbers Inside Bar"},
            {"healthbar_numbers_auto_white_cn", "血量低于49%时自动变白"},
            {"healthbar_numbers_auto_white_en", "Auto White on Low Health (49%)"},
            {"healthbar_fill_margin_top_cn", "血条填充物上边距"},
            {"healthbar_fill_margin_top_en", "Health Bar Fill Top Margin"},
            {"healthbar_fill_margin_bottom_cn", "血条填充物下边距"},
            {"healthbar_fill_margin_bottom_en", "Health Bar Fill Bottom Margin"},
            {"enemy_left_cn", "普通血条填充左边距"},
            {"enemy_left_en", "Enemy fill left margin"},
            {"enemy_right_cn", "普通血条填充右边距"},
            {"enemy_right_en", "Enemy fill right margin"},
            {"keep_guard_cn", "格挡、起飞时保留血条至超时"},
            {"keep_guard_en", "Keep bars while guarding or flying until timeout"},
            {"boss_delay_cn", "BOSS 隐藏延迟（0 跟随普通血条）"},
            {"boss_delay_en", "Boss delay (0 uses normal delay)"},
            {"boss_range_cn", "BOSS 显示距离"},
            {"boss_range_en", "Boss display range"},

            {"boss_max_hp_cn", "跟踪血量上限"},
            {"boss_max_hp_en", "Maximum tracked health"},
            {"boss_health_threshold_cn", "BOSS血量阈值"},
            {"boss_health_threshold_en", "Boss Health Threshold"},
            {"boss_healthbar_fill_color_cn", "BOSS血条填充颜色 (十六进制):"},
            {"boss_healthbar_fill_color_en", "Boss Health Bar Fill Color (Hex):"},
            {"boss_healthbar_background_color_cn", "BOSS血条背景颜色 (十六进制):"},
            {"boss_healthbar_background_color_en", "Boss Health Bar Background Color (Hex):"},
            {"boss_healthbar_width_cn", "BOSS血条宽度"},
            {"boss_healthbar_width_en", "Boss Health Bar Width"},
            {"boss_healthbar_height_cn", "BOSS血条高度"},
            {"boss_healthbar_height_en", "Boss Health Bar Height"},
            {"boss_healthbar_bottom_position_cn", "BOSS血条显示在底部"},
            {"boss_healthbar_bottom_position_en", "Show Boss Health Bar at Bottom"},
            {"boss_healthbar_name_color_cn", "BOSS名字颜色 (十六进制):"},
            {"boss_healthbar_name_color_en", "Boss Name Color (Hex):"},
            {"show_boss_healthbar_numbers_cn", "显示BOSS血量数字"},
            {"show_boss_healthbar_numbers_en", "Show Boss Health Numbers"},
            {"boss_healthbar_numbers_color_cn", "BOSS血量数字颜色 (十六进制):"},
            {"boss_healthbar_numbers_color_en", "Boss Health Numbers Color (Hex):"},
            {"boss_healthbar_fill_margin_top_cn", "BOSS血条填充物上边距"},
            {"boss_healthbar_fill_margin_top_en", "Boss Health Bar Fill Top Margin"},
            {"boss_healthbar_fill_margin_bottom_cn", "BOSS血条填充物下边距"},
            {"boss_healthbar_fill_margin_bottom_en", "Boss Health Bar Fill Bottom Margin"},
            {"boss_healthbar_fill_margin_left_cn", "BOSS血条填充物左边距"},
            {"boss_healthbar_fill_margin_left_en", "Boss Health Bar Fill Left Margin"},
            {"boss_healthbar_fill_margin_right_cn", "BOSS血条填充物右边距"},
            {"boss_healthbar_fill_margin_right_en", "Boss Health Bar Fill Right Margin"},

            // 血条形状
            {"healthbar_shape_cn", "敌人血条形状"},
            {"healthbar_shape_en", "Enemy Health Bar Shape"},
            {"boss_healthbar_shape_cn", "BOSS血条形状"},
            {"boss_healthbar_shape_en", "Boss Health Bar Shape"},
            {"shape_rectangle_cn", "长方形"},
            {"shape_rectangle_en", "Rectangle"},
            {"shape_rounded_cn", "圆角"},
            {"shape_rounded_en", "Rounded"},
            // 圆角半径
            {"corner_radius_cn", "圆角半径"},
            {"corner_radius_en", "Corner Radius"},
            {"boss_corner_radius_cn", "BOSS血条圆角半径"},
            {"boss_corner_radius_en", "Boss Health Bar Corner Radius"},

            // 自定义材质
            {"custom_texture_settings_cn", "=== 自定义材质配置 ==="},
            {"custom_texture_settings_en", "=== Custom Texture Settings ==="},
            {"use_custom_textures_cn", "启用自定义血条材质"},
            {"use_custom_textures_en", "Enable Custom Health Bar Textures"},
            {"trim_transparent_margins_cn", "自动裁剪填充贴图外围透明区域"},
            {"trim_transparent_margins_en", "Trim Transparent Margins from Fill Textures"},
            {"use_custom_enemy_background_cn", "启用自定义普通敌人血条背景"},
            {"use_custom_enemy_background_en", "Enable Custom Enemy Background"},
            {"use_custom_boss_background_cn", "启用自定义BOSS血条背景"},
            {"use_custom_boss_background_en", "Enable Custom Boss Background"},
            {"custom_texture_scale_mode_cn", "材质缩放模式"},
            {"custom_texture_scale_mode_en", "Texture Scale Mode"},
            {"scale_mode_stretch_cn", "拉伸适应"},
            {"scale_mode_stretch_en", "Stretch to Fit"},
            {"scale_mode_aspect_cn", "保持比例"},
            {"scale_mode_aspect_en", "Keep Aspect Ratio"},
            {"reload_textures_cn", "重新加载材质"},
            {"reload_textures_en", "Reload Textures"},
            {"texture_path_info_cn", "材质路径: DLL目录/Texture/\nHpBar.png (敌人填充) | BG_Enemy.png (敌人背景)\nHpBar_Boss.png (BOSS填充) | BG_Boss.png (BOSS背景)"},
            {"texture_path_info_en", "Texture Path: DLL Directory/Texture/\nHpBar.png (Enemy Fill) | BG_Enemy.png (Enemy Background)\nHpBar_Boss.png (Boss Fill) | BG_Boss.png (Boss Background)"},

            // 性能优化
            {"performance_settings_cn", "=== 性能优化配置 ==="},
            {"performance_settings_en", "=== Performance Settings ==="},
            {"use_simplified_corners_cn", "使用简化圆角算法（推荐）"},
            {"use_simplified_corners_en", "Use Simplified Corner Algorithm (Recommended)"},

            // 按钮
            {"save_config_cn", "保存配置"},
            {"save_config_en", "Save Config"},
            {"reset_defaults_cn", "恢复默认值"},
            {"reset_defaults_en", "Reset to Defaults"},
            {"close_panel_cn", "关闭面板"},
            {"close_panel_en", "Close Panel"},

            // 单位
            {"seconds_cn", "秒"},
            {"seconds_en", "s"},

            {"display_tips_cn","点击保存或关闭面板即可应用修改。自定义贴图优先于默认形状。" },
            {"display_tips_en","Save or close to apply changes. Custom textures take priority over shapes." }
        };

        private string GetText(string key)
        {
            return texts.TryGetValue(key + (isEnglish ? "_en" : "_cn"), out string value) ? value : key;
        }

        private void OnEnable()
        {
            if (Plugin.Instance != null) Plugin.Instance.Config.SettingChanged += Changed;
        }

        private void Update()
        {
            if (Input.GetKeyDown(Plugin.ConfigGUI_Hotkey.Value)) SetOpen(!showGUI);
            // External configuration windows can change many settings in one drag.
            // Batch changes on the main thread, never rebuild the HUD on each event.
            if (showGUI || !Plugin.Ready) return;
            if (dirty)
            {
                dirty = false;
                applyAt = Time.unscaledTime + 0.35f;
            }
            if (Time.unscaledTime >= applyAt) SaveAndApply();
        }

        private void LateUpdate()
        {
            if (!showGUI) return;
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
        }

        private void SetOpen(bool open)
        {
            if (showGUI == open) return;
            showGUI = open;
            if (open)
            {
                if (!float.IsPositiveInfinity(applyAt)) dirty = true;
                previousCursorLockMode = Cursor.lockState;
                previousCursorVisible = Cursor.visible;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = previousCursorLockMode;
                Cursor.visible = previousCursorVisible;
                if (Plugin.Instance != null)
                {
                    if (dirty && Plugin.Ready) SaveAndApply();
                }
            }
        }

        private void OnDisable()
        {
            if (Plugin.Instance != null) Plugin.Instance.Config.SettingChanged -= Changed;
            SetOpen(false);
        }

        private void OnGUI()
        {
            if (!showGUI) return;
            windowRect.width = Mathf.Min(400, Screen.width);
            windowRect.height = Mathf.Min(600, Screen.height);
            windowRect.x = Mathf.Clamp(windowRect.x, 0, Screen.width - windowRect.width);
            windowRect.y = Mathf.Clamp(windowRect.y, 0, Screen.height - windowRect.height);
            windowRect = GUI.Window(GetInstanceID(), windowRect, ConfigWindow, GetText("window_title"));
        }

        private static float Slider(ConfigEntry<float> entry)
        {
            var limits = (AcceptableValueRange<float>)entry.Description.AcceptableValues;
            return GUILayout.HorizontalSlider(entry.Value, limits.MinValue, limits.MaxValue);
        }

        private static int Slider(ConfigEntry<int> entry)
        {
            var limits = (AcceptableValueRange<int>)entry.Description.AcceptableValues;
            // Keep common thresholds adjustable while preserving large values entered in the cfg.
            int upper = entry == Plugin.BossHealthThreshold ? Mathf.Max(1000, entry.Value) : limits.MaxValue;
            return Mathf.RoundToInt(GUILayout.HorizontalSlider(entry.Value, limits.MinValue, upper));
        }

        void ConfigWindow(int windowID)
        {
            // 语言切换按钮
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("中文", isEnglish ? GUI.skin.button : GUI.skin.box))
            {
                isEnglish = false;
            }
            if (GUILayout.Button("ENGLISH", isEnglish ? GUI.skin.box : GUI.skin.button))
            {
                isEnglish = true;
            }
            GUILayout.EndHorizontal();

            GUILayout.Label(GetText("display_tips"));

            GUILayout.Space(5);

            scrollPosition = GUILayout.BeginScrollView(scrollPosition);

            GUILayout.Label(GetText("display_settings"), GUI.skin.box);

            Plugin.ShowEnemyHealthBar.Value = GUILayout.Toggle(Plugin.ShowEnemyHealthBar.Value, GetText("show_enemy_healthbar"));
            Plugin.ShowBossHealthBar.Value = GUILayout.Toggle(Plugin.ShowBossHealthBar.Value, GetText("show_boss_healthbar"));
            Plugin.ShowDamageText.Value = GUILayout.Toggle(Plugin.ShowDamageText.Value, GetText("show_damage_text"));

            GUILayout.Label(GetText("damage_text_use_sign_label"));
            Plugin.DamageTextUseSign.Value = GUILayout.Toggle(Plugin.DamageTextUseSign.Value, GetText("damage_text_use_sign"));

            GUILayout.Space(10);
            GUILayout.Label(GetText("damage_text_settings"), GUI.skin.box);

            GUILayout.Label($"{GetText("damage_text_duration")}: {Plugin.DamageTextDuration.Value:F1}{GetText("seconds")}");
            Plugin.DamageTextDuration.Value = Slider(Plugin.DamageTextDuration);

            GUILayout.Label($"{GetText("damage_text_fontsize")}: {Plugin.DamageTextFontSize.Value}");
            Plugin.DamageTextFontSize.Value = Slider(Plugin.DamageTextFontSize);

            GUILayout.Label(GetText("damage_text_color"));
            GUILayout.BeginHorizontal();
            Plugin.DamageTextColor.Value = GUILayout.TextField(Plugin.DamageTextColor.Value);
            if (GUILayout.Button(isEnglish ? "Default red" : "恢复默认红色", GUILayout.ExpandWidth(false)))
                Plugin.DamageTextColor.Value = (string)Plugin.DamageTextColor.DefaultValue;
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.Label(GetText("healthbar_settings"), GUI.skin.box);

            GUILayout.Label(GetText("healthbar_fill_color"));
            Plugin.HealthBarFillColor.Value = GUILayout.TextField(Plugin.HealthBarFillColor.Value);

            GUILayout.Label(GetText("healthbar_background_color"));
            Plugin.HealthBarBackgroundColor.Value = GUILayout.TextField(Plugin.HealthBarBackgroundColor.Value);

            GUILayout.Label($"{GetText("healthbar_width")}: {Plugin.HealthBarWidth.Value:F0}");
            Plugin.HealthBarWidth.Value = Slider(Plugin.HealthBarWidth);

            GUILayout.Label($"{GetText("healthbar_height")}: {Plugin.HealthBarHeight.Value:F0}");
            Plugin.HealthBarHeight.Value = Slider(Plugin.HealthBarHeight);

            Plugin.ShowHealthBarNumbers.Value = GUILayout.Toggle(Plugin.ShowHealthBarNumbers.Value, GetText("show_healthbar_numbers"));

            GUILayout.Label($"{GetText("healthbar_numbers_fontsize")}: {Plugin.HealthBarNumbersFontSize.Value}");
            Plugin.HealthBarNumbersFontSize.Value = Slider(Plugin.HealthBarNumbersFontSize);

            GUILayout.Label(GetText("healthbar_numbers_color"));
            Plugin.HealthBarNumbersColor.Value = GUILayout.TextField(Plugin.HealthBarNumbersColor.Value);

            GUILayout.Label($"{GetText("healthbar_hide_delay")}: {Plugin.HealthBarHideDelay.Value:F1}{GetText("seconds")}");
            Plugin.HealthBarHideDelay.Value = Slider(Plugin.HealthBarHideDelay);

            GUILayout.Label($"{GetText("healthbar_numbers_vertical_offset")}: {Plugin.HealthBarNumbersVerticalOffset.Value:F2}");
            Plugin.HealthBarNumbersVerticalOffset.Value = Slider(Plugin.HealthBarNumbersVerticalOffset);

            Plugin.HealthBarNumbersInsideBar.Value = GUILayout.Toggle(Plugin.HealthBarNumbersInsideBar.Value, GetText("healthbar_numbers_inside_bar"));

            Plugin.HealthBarNumbersAutoWhiteOnLowHealth.Value = GUILayout.Toggle(Plugin.HealthBarNumbersAutoWhiteOnLowHealth.Value, GetText("healthbar_numbers_auto_white"));

            // 血条填充物边距配置
            GUILayout.Label($"{GetText("healthbar_fill_margin_top")}: {Plugin.HealthBarFillMarginTop.Value:F1}");
            Plugin.HealthBarFillMarginTop.Value = Slider(Plugin.HealthBarFillMarginTop);

            GUILayout.Label($"{GetText("healthbar_fill_margin_bottom")}: {Plugin.HealthBarFillMarginBottom.Value:F1}");
            Plugin.HealthBarFillMarginBottom.Value = Slider(Plugin.HealthBarFillMarginBottom);
            GUILayout.Label($"{GetText("enemy_left")}: {Plugin.HealthBarFillMarginLeft.Value:F1}");
            Plugin.HealthBarFillMarginLeft.Value = Slider(Plugin.HealthBarFillMarginLeft);
            GUILayout.Label($"{GetText("enemy_right")}: {Plugin.HealthBarFillMarginRight.Value:F1}");
            Plugin.HealthBarFillMarginRight.Value = Slider(Plugin.HealthBarFillMarginRight);
            Plugin.KeepGuardingEnemies.Value = GUILayout.Toggle(Plugin.KeepGuardingEnemies.Value, GetText("keep_guard"));

            // 敌人血条形状选择
            GUILayout.Label(GetText("healthbar_shape"));

            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(Plugin.HealthBarShape.Value == 1, GetText("shape_rectangle")))
                Plugin.HealthBarShape.Value = 1;
            if (GUILayout.Toggle(Plugin.HealthBarShape.Value == 2, GetText("shape_rounded")))
                Plugin.HealthBarShape.Value = 2;
            GUILayout.EndHorizontal();

            // 敌人血条圆角半径（仅在圆角模式下显示）
            if (Plugin.HealthBarShape.Value == 2)
            {
                GUILayout.Label($"{GetText("corner_radius")}: {Plugin.HealthBarCornerRadius.Value}");
                Plugin.HealthBarCornerRadius.Value = Slider(Plugin.HealthBarCornerRadius);
            }

            GUILayout.Space(10);
            GUILayout.Label(GetText("boss_settings"), GUI.skin.box);

            GUILayout.Label($"{GetText("boss_delay")}: {Plugin.BossHideDelay.Value:F1}s");
            Plugin.BossHideDelay.Value = Slider(Plugin.BossHideDelay);
            GUILayout.Label($"{GetText("boss_range")}: {Plugin.BossRange.Value:F0}");
            Plugin.BossRange.Value = Slider(Plugin.BossRange);
            GUILayout.Label($"{GetText("boss_health_threshold")}: {Plugin.BossHealthThreshold.Value}");
            Plugin.BossHealthThreshold.Value = Slider(Plugin.BossHealthThreshold);
            GUILayout.Label($"{GetText("boss_max_hp")}: {Plugin.BossMaxHealth.Value:F0}");
            Plugin.BossMaxHealth.Value = Mathf.Round(GUILayout.HorizontalSlider(Plugin.BossMaxHealth.Value,
                1f, Mathf.Max(10000f, Plugin.BossMaxHealth.Value)));

            GUILayout.Label(GetText("boss_healthbar_fill_color"));
            Plugin.BossHealthBarFillColor.Value = GUILayout.TextField(Plugin.BossHealthBarFillColor.Value);

            GUILayout.Label(GetText("boss_healthbar_background_color"));
            Plugin.BossHealthBarBackgroundColor.Value = GUILayout.TextField(Plugin.BossHealthBarBackgroundColor.Value);

            GUILayout.Label($"{GetText("boss_healthbar_width")}: {Plugin.BossHealthBarWidth.Value:F0}");
            Plugin.BossHealthBarWidth.Value = Slider(Plugin.BossHealthBarWidth);

            GUILayout.Label($"{GetText("boss_healthbar_height")}: {Plugin.BossHealthBarHeight.Value:F0}");
            Plugin.BossHealthBarHeight.Value = Slider(Plugin.BossHealthBarHeight);

            Plugin.BossHealthBarBottomPosition.Value = GUILayout.Toggle(Plugin.BossHealthBarBottomPosition.Value, GetText("boss_healthbar_bottom_position"));

            GUILayout.Label(GetText("boss_healthbar_name_color"));
            Plugin.BossHealthBarNameColor.Value = GUILayout.TextField(Plugin.BossHealthBarNameColor.Value);

            Plugin.ShowBossHealthBarNumbers.Value = GUILayout.Toggle(Plugin.ShowBossHealthBarNumbers.Value, GetText("show_boss_healthbar_numbers"));

            GUILayout.Label(GetText("boss_healthbar_numbers_color"));
            Plugin.BossHealthBarNumbersColor.Value = GUILayout.TextField(Plugin.BossHealthBarNumbersColor.Value);

            // BOSS血条填充物边距配置
            GUILayout.Label($"{GetText("boss_healthbar_fill_margin_top")}: {Plugin.BossHealthBarFillMarginTop.Value:F1}");
            Plugin.BossHealthBarFillMarginTop.Value = Slider(Plugin.BossHealthBarFillMarginTop);

            GUILayout.Label($"{GetText("boss_healthbar_fill_margin_bottom")}: {Plugin.BossHealthBarFillMarginBottom.Value:F1}");
            Plugin.BossHealthBarFillMarginBottom.Value = Slider(Plugin.BossHealthBarFillMarginBottom);

            GUILayout.Label($"{GetText("boss_healthbar_fill_margin_left")}: {Plugin.BossHealthBarFillMarginLeft.Value:F1}");
            Plugin.BossHealthBarFillMarginLeft.Value = Slider(Plugin.BossHealthBarFillMarginLeft);

            GUILayout.Label($"{GetText("boss_healthbar_fill_margin_right")}: {Plugin.BossHealthBarFillMarginRight.Value:F1}");
            Plugin.BossHealthBarFillMarginRight.Value = Slider(Plugin.BossHealthBarFillMarginRight);

            // BOSS血条形状选择
            GUILayout.Label(GetText("boss_healthbar_shape"));

            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(Plugin.BossHealthBarShape.Value == 1, GetText("shape_rectangle")))
                Plugin.BossHealthBarShape.Value = 1;
            if (GUILayout.Toggle(Plugin.BossHealthBarShape.Value == 2, GetText("shape_rounded")))
                Plugin.BossHealthBarShape.Value = 2;
            GUILayout.EndHorizontal();

            // BOSS血条圆角半径（仅在圆角模式下显示）
            if (Plugin.BossHealthBarShape.Value == 2)
            {
                GUILayout.Label($"{GetText("boss_corner_radius")}: {Plugin.BossHealthBarCornerRadius.Value}");
                Plugin.BossHealthBarCornerRadius.Value = Slider(Plugin.BossHealthBarCornerRadius);
            }

            GUILayout.Space(10);
            GUILayout.Label(GetText("custom_texture_settings"), GUI.skin.box);

            Plugin.UseCustomTextures.Value = GUILayout.Toggle(Plugin.UseCustomTextures.Value, GetText("use_custom_textures"));
            Plugin.UseCustomEnemyBackground.Value = GUILayout.Toggle(Plugin.UseCustomEnemyBackground.Value, GetText("use_custom_enemy_background"));
            Plugin.UseCustomBossBackground.Value = GUILayout.Toggle(Plugin.UseCustomBossBackground.Value, GetText("use_custom_boss_background"));

            if (Plugin.UseCustomTextures.Value || Plugin.UseCustomEnemyBackground.Value || Plugin.UseCustomBossBackground.Value)
            {
                // 材质缩放模式选择
                GUILayout.Label(GetText("custom_texture_scale_mode"));
                GUILayout.BeginHorizontal();
                if (GUILayout.Toggle(Plugin.CustomTextureScaleMode.Value == 1, GetText("scale_mode_stretch")))
                    Plugin.CustomTextureScaleMode.Value = 1;
                if (GUILayout.Toggle(Plugin.CustomTextureScaleMode.Value == 2, GetText("scale_mode_aspect")))
                    Plugin.CustomTextureScaleMode.Value = 2;
                GUILayout.EndHorizontal();

                if (Plugin.UseCustomTextures.Value)
                    Plugin.TrimCustomTextureMargins.Value = GUILayout.Toggle(Plugin.TrimCustomTextureMargins.Value, GetText("trim_transparent_margins"));

                if (GUILayout.Button(GetText("reload_textures")))
                {
                    CustomTextureManager.ReloadTextures();
                    RecreateAllHealthBars();
                }

                GUILayout.Label(GetText("texture_path_info"), GUI.skin.textArea);
            }

            GUILayout.EndScrollView();

            GUILayout.Space(10);

            // 按钮布局
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(GetText("save_config")))
            {
                SaveAndApply();
            }

            if (GUILayout.Button(GetText("reset_defaults")))
            {
                ResetToDefaults();
            }
            GUILayout.EndHorizontal();

            if (GUILayout.Button(GetText("close_panel")))
            {
                SetOpen(false);
            }

            GUI.DragWindow();
        }

        /// <summary>
        /// 重新创建所有血条以应用新配置
        /// </summary>
        private void RecreateAllHealthBars()
        {
            try
            {
                // 清理所有当前显示的伤害文本
                if (DamageTextManager.Instance != null)
                {
                    DamageTextManager.Instance.ClearAllDamageTexts();
                }

                HealthBarCoordinator.RefreshAllViews();
            }
            catch (System.Exception e)
            {
                Plugin.logger.LogError($"重新创建血条时发生错误: {e.Message}");
            }
        }

        /// <summary>
        /// 恢复所有配置项为默认值
        /// </summary>
        private void ResetToDefaults()
        {
            foreach (var pair in Plugin.Instance.Config)
                pair.Value.BoxedValue = pair.Value.DefaultValue;
            SaveAndApply();
        }

        private void SaveAndApply()
        {
            applyAt = float.PositiveInfinity;
            Plugin.Instance.NormalizeValues();
            Plugin.Instance.SaveSettings();
            dirty = false;
            RecreateAllHealthBars();
        }
    }
}
