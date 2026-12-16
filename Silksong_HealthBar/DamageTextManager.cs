using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthbarPlugin
{
    public sealed class DamageTextManager : MonoBehaviour
    {
        private const int MaximumActiveTexts = 32;
        private const float RiseDistance = 1.4f;

        private sealed class Slot
        {
            internal GameObject Root;
            internal Text Label;
            internal Vector3 StartPosition;
            internal float StartedAt;
            internal float Duration;
            internal float Alpha;
        }

        // Recycle nodes as well as their canvases. List order disambiguates
        // simultaneous hits, including bursts larger than the pool.
        private readonly LinkedList<Slot> active = new LinkedList<Slot>();
        private readonly Stack<LinkedListNode<Slot>> available = new Stack<LinkedListNode<Slot>>(MaximumActiveTexts);
        private string colorSetting;
        private Color color;
        private int lastFrame = -1, burst;
        private Vector3 lastPosition;

        public static DamageTextManager Instance { get; private set; }
        public static Font SharedFont { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            SharedFont = LoadFont();
        }

        public void ShowDamageText(Vector3 worldPosition, int damage)
        {
            if (!Plugin.Ready || damage <= 0 || !Plugin.ShowDamageText.Value)
            {
                return;
            }

            Slot slot = AcquireSlot();
            int frame = Time.frameCount;
            burst = lastFrame == frame && (worldPosition - lastPosition).sqrMagnitude < 0.25f ? burst + 1 : 0;
            lastPosition = worldPosition;
            lastFrame = frame;
            float offset = burst == 0 ? 0f : (burst % 2 == 1 ? 1f : -1f) * (1 + (burst - 1) / 2 % 3);
            slot.StartPosition = worldPosition + Vector3.up + Vector3.right * (offset * Plugin.DamageTextFontSize.Value * 0.85f / 55f);
            slot.StartedAt = Time.unscaledTime;
            slot.Duration = Plugin.DamageTextDuration.Value;
            slot.Label.text = Plugin.DamageTextUseSign.Value ? "-" + damage : damage.ToString();
            slot.Label.fontSize = Plugin.DamageTextFontSize.Value;
            if (colorSetting == null || colorSetting != Plugin.DamageTextColor.Value)
            {
                colorSetting = Plugin.DamageTextColor.Value;
                color = HealthBarView.ParseColor(colorSetting, new Color(0.86f, 0.08f, 0.24f, 1f));
            }
            slot.Alpha = color.a;
            slot.Label.color = color;
            slot.Root.transform.position = slot.StartPosition;
            if (!slot.Root.activeSelf) slot.Root.SetActive(true);
        }

        public void ClearAllDamageTexts()
        {
            while (active.First != null) Recycle(active.First);
            lastFrame = -1;
        }

        private void Update()
        {
            if (active.Count > 0) Tick(Time.unscaledTime);
        }

        internal void Tick(float now)
        {
            if (!Plugin.ShowDamageText.Value)
            {
                ClearAllDamageTexts();
                return;
            }
            for (var node = active.First; node != null;)
            {
                var next = node.Next;
                var slot = node.Value;
                float progress = Mathf.Clamp01((now - slot.StartedAt) / slot.Duration);
                if (progress >= 1f || slot.Root == null || slot.Label == null)
                {
                    Recycle(node);
                }
                else
                {
                    slot.Root.transform.position = slot.StartPosition + Vector3.up * (RiseDistance * progress);
                    Color tint = slot.Label.color;
                    tint.a = slot.Alpha * (1f - progress);
                    slot.Label.color = tint;
                }
                node = next;
            }
        }

        private void OnDisable() => ClearAllDamageTexts();

        private void OnDestroy()
        {
            ClearAllDamageTexts();
            available.Clear();
            if (Instance == this)
            {
                Instance = null;
                SharedFont = null;
            }
        }

        private void Recycle(LinkedListNode<Slot> node)
        {
            active.Remove(node);
            if (node.Value.Root != null) node.Value.Root.SetActive(false);
            available.Push(node);
        }

        private Slot AcquireSlot()
        {
            LinkedListNode<Slot> node;
            if (available.Count > 0) node = available.Pop();
            else if (active.Count < MaximumActiveTexts) node = new LinkedListNode<Slot>(CreateSlot(active.Count));
            else
            {
                node = active.First;
                active.RemoveFirst();
            }
            if (node.Value.Root == null || node.Value.Label == null)
            {
                if (node.Value.Root != null) Destroy(node.Value.Root);
                node.Value = CreateSlot(active.Count + available.Count);
            }
            active.AddLast(node);
            return node.Value;
        }

        private Slot CreateSlot(int index)
        {
            GameObject root = new GameObject("DamageText." + index, typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(transform, false);
            root.transform.localScale = Vector3.one * 0.01f;

            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 110;

            GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(root.transform, false);
            rect.sizeDelta = new Vector2(500f, 140f);

            Text label = textObject.GetComponent<Text>();
            label.font = SharedFont;
            label.alignment = TextAnchor.MiddleCenter;
            label.fontStyle = FontStyle.Bold;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;

            root.SetActive(false);
            return new Slot { Root = root, Label = label };
        }

        private static Font LoadFont()
        {
            string[] builtInNames = { "LegacyRuntime.ttf", "Arial.ttf" };
            foreach (string name in builtInNames)
            {
                try
                {
                    Font font = Resources.GetBuiltinResource<Font>(name);
                    if (font != null)
                    {
                        return font;
                    }
                }
                catch (UnityException)
                {
                    // The built-in font name differs between Unity generations.
                }
            }

            Font[] fonts = Resources.FindObjectsOfTypeAll<Font>();
            return fonts.Length > 0 ? fonts[0] : null;
        }
    }
}
