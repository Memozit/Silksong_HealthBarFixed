using TeamCherry.Localization;
using GameLanguage = TeamCherry.Localization.Language;
using UnityEngine;
using UnityEngine.UI;

namespace HealthbarPlugin
{
    public abstract class HealthBarView : MonoBehaviour
    {
        private HealthManager healthManager;
        private string encounterName;
        private int encounterHp;
        private int maximumHealth;
        private LanguageCode displayedLanguage;
        private int nameRetries;
        private float nextNameCheck;
        private float worldOffsetY = 1.5f;
        private Vector3? lastWorldPosition;
        private Color numberColor;
        private int formattedMax;
        private string maxSuffix;
        private bool retired;
        private GameObject uiRoot;
        internal bool HasUi => !retired && uiRoot != null && fillImage != null;
        private RectTransform panelRect;
        private Image backgroundImage;
        private Image fillImage;
        private Text healthText;
        private Text nameText;

        public HealthManager Manager => healthManager;
        public int MaxHealth => maximumHealth;
        public bool BossStyle => IsBossStyle;
        public bool IsDisplayed => uiRoot != null && uiRoot.activeSelf;

        protected abstract bool IsBossStyle { get; }

        public void Initialize(HealthManager manager, int observedMaximum)
        {
            if (manager == null)
            {
                return;
            }

            healthManager = manager;
            maximumHealth = Mathf.Max(maximumHealth, observedMaximum);
            if (!IsBossStyle)
            {
                CacheWorldOffset();
            }

            EnsureUi();
            RefreshValues();
        }

        public void RecordMaxHealth(int health)
        {
            maximumHealth = Mathf.Max(maximumHealth, health);
            RefreshValues();
        }

        public void OnDamageTaken()
        {
            if (healthManager == null || healthManager.hp <= 0 || healthManager.isDead || retired)
            {
                HideImmediately();
                return;
            }
            EnsureUi();
            RefreshValues();
            Show(healthManager.transform.position);
        }

        public void RecreateHealthBar()
        {
            bool wasVisible = IsDisplayed;
            DestroyUi();
            EnsureUi();
            RefreshValues();
            SetVisible(wasVisible && IsStyleEnabled());
        }

        public void RefreshValues()
        {
            if ((healthManager == null && encounterName == null) || fillImage == null)
            {
                return;
            }

            int current = encounterName == null ? healthManager.hp : encounterHp;
            if (current > maximumHealth && current <= Plugin.BossMaxHealth.Value)
            {
                maximumHealth = current;
            }

            float ratio = maximumHealth > 0 ? Mathf.Clamp01((float)current / maximumHealth) : 0f;
            fillImage.fillAmount = ratio;
            if (healthText != null)
            {
                if (formattedMax != maximumHealth || maxSuffix == null)
                {
                    formattedMax = maximumHealth;
                    maxSuffix = "/" + maximumHealth;
                }
                healthText.text = Mathf.Max(0, current).ToString() + maxSuffix;
                healthText.color = Plugin.HealthBarNumbersAutoWhiteOnLowHealth.Value && ratio < 0.49f
                    ? Color.white
                    : numberColor;
            }

            if (current <= 0)
            {
                HideImmediately();
            }
        }

        // Some bosses have more than one HP source, and one has no HealthManager.
        // The view stays on the plugin's own root, separate from all fight objects.
        internal void ShowEncounter(string name, int current, int max)
        {
            bool changed = !HasUi || encounterHp != current || maximumHealth != max;
            encounterName = name;
            encounterHp = current;
            maximumHealth = max;
            EnsureUi();
            if (changed) RefreshValues();
            Show(default);
        }

        public void HideImmediately()
        {
            SetVisible(false);
        }

        public void ApplyManagedPosition(int visibleIndex)
        {
            if (!IsBossStyle || panelRect == null)
            {
                return;
            }

            bool bottom = Plugin.BossHealthBarBottomPosition.Value;
            panelRect.anchorMin = bottom ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 1f);
            panelRect.anchorMax = panelRect.anchorMin;
            panelRect.pivot = bottom ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 1f);
            float direction = bottom ? 1f : -1f;
            float spacing = Plugin.BossHealthBarHeight.Value + 54f;
            panelRect.anchoredPosition = new Vector2(0f, direction * (42f + visibleIndex * spacing));
        }

        internal void Show(Vector3 position)
        {
            if (retired || uiRoot == null) return;
            if (!IsBossStyle)
            {
                if (!lastWorldPosition.HasValue || !lastWorldPosition.Value.Equals(position))
                {
                    uiRoot.transform.position = position + Vector3.up * worldOffsetY;
                    lastWorldPosition = position;
                }
            }
            else if (nameText != null)
            {
                if (displayedLanguage != GameLanguage.CurrentLanguage()) RefreshName(true);
                else if (nameRetries > 0 && Time.unscaledTime >= nextNameCheck) RefreshName(false);
            }
            SetVisible(true);
        }

        internal void Retire()
        {
            if (retired) return;
            retired = true;
            DestroyUi();
            enabled = false;
            Destroy(this);
        }

        // The independent Canvas does not follow SetActive on the enemy.
        private void OnDisable()
        {
            if (!retired) DestroyUi();
        }

        private void OnDestroy() => DestroyUi();

        private void EnsureUi()
        {
            if (retired || uiRoot != null || (healthManager == null && encounterName == null))
            {
                return;
            }

            if (IsBossStyle)
            {
                CreateBossUi();
            }
            else
            {
                CreateEnemyUi();
            }

            uiRoot.SetActive(false);
        }

        private void CreateEnemyUi()
        {
            uiRoot = new GameObject("EnemyHealthBar.Canvas", typeof(RectTransform), typeof(Canvas));
            Canvas canvas = uiRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            uiRoot.transform.localScale = Vector3.one * 0.01f;
            uiRoot.transform.position = healthManager.transform.position + Vector3.up * worldOffsetY;

            panelRect = CreatePanel(uiRoot.transform, Plugin.HealthBarWidth.Value, Plugin.HealthBarHeight.Value);
            ConfigureImages(false);
            CreateHealthText(false);
        }

        private void CreateBossUi()
        {
            uiRoot = new GameObject("BossHealthBar.Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = uiRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = uiRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            panelRect = CreatePanel(uiRoot.transform, Plugin.BossHealthBarWidth.Value, Plugin.BossHealthBarHeight.Value);
            ConfigureImages(true);
            CreateBossName();
            CreateHealthText(true);
        }

        private RectTransform CreatePanel(Transform parent, float width, float height)
        {
            GameObject panel = new GameObject("Panel", typeof(RectTransform));
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            return rect;
        }

        private void ConfigureImages(bool boss)
        {
            Sprite rounded = TextureResources.GetRoundedSprite(boss);
            Sprite backgroundSprite = boss
                ? CustomTextureManager.GetBossBackgroundTexture()
                : CustomTextureManager.GetEnemyBackgroundTexture();

            GameObject background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            RectTransform backgroundRect = background.GetComponent<RectTransform>();
            backgroundRect.SetParent(panelRect, false);
            Stretch(backgroundRect, 0f, 0f, 0f, 0f);
            backgroundImage = background.GetComponent<Image>();
            backgroundImage.sprite = backgroundSprite != null ? backgroundSprite : rounded ?? TextureResources.SolidSprite;
            backgroundImage.color = backgroundSprite != null
                ? Color.white
                : ParseColor(boss ? Plugin.BossHealthBarBackgroundColor.Value : Plugin.HealthBarBackgroundColor.Value, new Color(0f, 0f, 0f, 0.5f));
            backgroundImage.raycastTarget = false;
            backgroundImage.preserveAspect = backgroundSprite != null && Plugin.CustomTextureScaleMode.Value == 2;

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.SetParent(backgroundRect, false);

            float top = boss ? Plugin.BossHealthBarFillMarginTop.Value : Plugin.HealthBarFillMarginTop.Value;
            float bottom = boss ? Plugin.BossHealthBarFillMarginBottom.Value : Plugin.HealthBarFillMarginBottom.Value;
            float left = boss ? Plugin.BossHealthBarFillMarginLeft.Value : Plugin.HealthBarFillMarginLeft.Value;
            float right = boss ? Plugin.BossHealthBarFillMarginRight.Value : Plugin.HealthBarFillMarginRight.Value;
            FitMargins(ref left, ref right, panelRect.sizeDelta.x);
            FitMargins(ref top, ref bottom, panelRect.sizeDelta.y);
            Stretch(fillRect, left, right, top, bottom);

            fillImage = fill.GetComponent<Image>();
            Sprite customFill = boss ? CustomTextureManager.GetBossHealthBarTexture() : CustomTextureManager.GetEnemyHealthBarTexture();
            fillImage.sprite = customFill != null ? customFill : rounded ?? TextureResources.SolidSprite;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 1f;
            fillImage.color = customFill != null ? Color.white : ParseColor(boss ? Plugin.BossHealthBarFillColor.Value : Plugin.HealthBarFillColor.Value, Color.white);
            fillImage.raycastTarget = false;
            fillImage.preserveAspect = customFill != null && Plugin.CustomTextureScaleMode.Value == 2;
        }

        private void CreateHealthText(bool boss)
        {
            bool show = boss ? Plugin.ShowBossHealthBarNumbers.Value : Plugin.ShowHealthBarNumbers.Value;
            if (!show)
            {
                return;
            }

            GameObject textObject = new GameObject("Health", typeof(RectTransform), typeof(Text));
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(panelRect, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = rect.anchorMin;
            rect.sizeDelta = new Vector2(panelRect.sizeDelta.x, 60f);
            float y = 0f;
            if (!boss && !Plugin.HealthBarNumbersInsideBar.Value)
            {
                y = panelRect.sizeDelta.y * 0.5f + Plugin.HealthBarNumbersVerticalOffset.Value * 100f;
            }
            rect.anchoredPosition = new Vector2(0f, y);

            numberColor = ParseColor(boss ? Plugin.BossHealthBarNumbersColor.Value : Plugin.HealthBarNumbersColor.Value, Color.white);
            healthText = textObject.GetComponent<Text>();
            healthText.font = DamageTextManager.SharedFont;
            healthText.fontSize = boss ? 24 : Plugin.HealthBarNumbersFontSize.Value;
            healthText.alignment = TextAnchor.MiddleCenter;
            healthText.raycastTarget = false;
            healthText.horizontalOverflow = HorizontalWrapMode.Overflow;
            healthText.verticalOverflow = VerticalWrapMode.Overflow;
        }

        private void CreateBossName()
        {
            GameObject textObject = new GameObject("Name", typeof(RectTransform), typeof(Text));
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(panelRect, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(panelRect.sizeDelta.x, 50f);
            float direction = Plugin.BossHealthBarBottomPosition.Value ? 1f : -1f;
            rect.anchoredPosition = new Vector2(0f, direction * (panelRect.sizeDelta.y * 0.5f + 28f));

            nameText = textObject.GetComponent<Text>();
            nameText.font = DamageTextManager.SharedFont;
            nameText.fontSize = 28;
            nameText.alignment = TextAnchor.MiddleCenter;
            nameText.color = ParseColor(Plugin.BossHealthBarNameColor.Value, Color.white);
            nameText.raycastTarget = false;
            nameText.supportRichText = false;
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            nameText.verticalOverflow = VerticalWrapMode.Overflow;
            RefreshName(true);
        }

        private void RefreshName(bool reset)
        {
            displayedLanguage = GameLanguage.CurrentLanguage();
            if (reset) nameRetries = 2;
            else --nameRetries;
            bool pending;
            if (encounterName != null)
            {
                string translated = BossNames.FromObjectName(encounterName, "");
                pending = translated == null;
                nameText.text = translated ?? BossNames.Fallback(displayedLanguage);
            }
            else nameText.text = BossNames.Resolve(healthManager, out pending);
            if (!pending) nameRetries = 0;
            else if (nameRetries > 0) nextNameCheck = Time.unscaledTime + (nameRetries == 2 ? 0.15f : 0.45f);
            else BossNames.ReportMissing(healthManager);
        }

        private void CacheWorldOffset()
        {
            Renderer renderer = GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                worldOffsetY = Mathf.Clamp(renderer.bounds.extents.y + 0.5f, 1f, 6f);
            }
        }

        private bool IsStyleEnabled()
        {
            return IsBossStyle ? Plugin.ShowBossHealthBar.Value : Plugin.ShowEnemyHealthBar.Value;
        }

        private void SetVisible(bool visible)
        {
            if (uiRoot == null)
            {
                return;
            }

            if (uiRoot.activeSelf == visible) return;
            uiRoot.SetActive(visible);
            if (this is BossHealthBar boss)
            {
                if (visible) BossHealthBarManager.Register(boss);
                else BossHealthBarManager.Unregister(boss);
            }
        }

        private void DestroyUi()
        {
            if (uiRoot != null && uiRoot.activeSelf) uiRoot.SetActive(false);
            if (this is BossHealthBar boss) BossHealthBarManager.Unregister(boss);
            if (uiRoot != null)
            {
                Destroy(uiRoot);
            }

            uiRoot = null;
            lastWorldPosition = null;
            panelRect = null;
            backgroundImage = null;
            fillImage = null;
            healthText = null;
            nameText = null;
        }

        private static void FitMargins(ref float first, ref float second, float extent)
        {
            float total = first + second;
            if (total <= extent - 1f) return;
            float scale = (extent - 1f) / total;
            first *= scale;
            second *= scale;
        }

        private static void Stretch(RectTransform rect, float left, float right, float top, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        internal static Color ParseColor(string value, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(value)) return fallback;
            value = value.Trim();
            if (value[0] != '#' && (value.Length == 6 || value.Length == 8) &&
                uint.TryParse(value, System.Globalization.NumberStyles.HexNumber,
                    System.Globalization.CultureInfo.InvariantCulture, out _)) value = "#" + value;
            return ColorUtility.TryParseHtmlString(value, out var parsed) ? parsed : fallback;
        }
    }

    public sealed class EnemyHealthBar : HealthBarView
    {
        protected override bool IsBossStyle => false;
    }

    public sealed class BossHealthBar : HealthBarView
    {
        protected override bool IsBossStyle => true;
    }
}
