// Sound Safe - تیم همدل
// یه لایهٔ کوچیک روی API دسترس‌پذیری یونیتی ۶:
// هر «صفحه» یه لیست آیتمه؛ هم روی صفحه کشیده می‌شه (برای بیناها)
// هم به صورت AccessibilityNode به تاک‌بک/ویس‌اور/نریتور داده می‌شه.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Accessibility;

namespace Hamdel.SoundSafe
{
    public sealed class UiItem
    {
        public string Label;            // چیزی که صفحه‌خوان می‌خونه
        public string VisualText;       // متن روی صفحه (اگه خالی باشه همون Label)
        public string Hint = "";
        public AccessibilityRole Role = AccessibilityRole.Button;
        public Func<string> Value;      // برای اسلایدر و تاگل
        public Func<bool> IsOn;         // فقط برای تاگل
        public Action OnInvoke;         // دوبار ضربه / اینتر
        public Action OnIncrement;      // کشیدن بالا (اسلایدر)
        public Action OnDecrement;      // کشیدن پایین (اسلایدر)
        public bool Focus;              // وقتی صفحه باز شد، فوکوس بیاد روی این

        [NonSerialized] public Rect Rect;
        [NonSerialized] public AccessibilityNode Node;

        public bool Interactive => OnInvoke != null || OnIncrement != null;
    }

    public sealed class AccessibleScreen
    {
        readonly List<UiItem> m_Items = new List<UiItem>();
        AccessibilityHierarchy m_Hierarchy;
        Vector2Int m_LastSize;

        public IReadOnlyList<UiItem> Items => m_Items;

        public void Show(List<UiItem> items)
        {
            m_Items.Clear();
            m_Items.AddRange(items);
            Layout();
            BuildHierarchy();
        }

        // باید بعد از هر تغییر مقدار صدا زده بشه تا صفحه‌خوان مقدار تازه رو بدونه
        public void Refresh()
        {
            foreach (var item in m_Items)
            {
                if (item.Node == null) continue;
                if (item.Value != null) item.Node.value = item.Value();
                if (item.IsOn != null)
                    item.Node.state = item.IsOn() ? AccessibilityState.Selected : AccessibilityState.None;
            }
        }

        public void Tick()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size == m_LastSize) return;
            Layout();
            foreach (var item in m_Items)
                if (item.Node != null) item.Node.frame = item.Rect;
            AssistiveSupport.notificationDispatcher.SendLayoutChanged();
        }

        public void Announce(string text)
        {
            if (AssistiveSupport.isScreenReaderEnabled)
                AssistiveSupport.notificationDispatcher.SendAnnouncement(text);
        }

        // وقتی کاربر تاک‌بک رو وسط بازی روشن کرد، درخت دوباره وصل بشه
        public void OnScreenReaderStatusChanged(bool enabled)
        {
            if (enabled && m_Hierarchy != null)
                AssistiveSupport.activeHierarchy = m_Hierarchy;
        }

        public void Clear()
        {
            AssistiveSupport.activeHierarchy = null;
            m_Hierarchy = null;
        }

        void Layout()
        {
            m_LastSize = new Vector2Int(Screen.width, Screen.height);
            float margin = Screen.width * 0.06f;
            float gap = Screen.height * 0.015f;
            int n = Mathf.Max(1, m_Items.Count);
            float h = Mathf.Min(Screen.height * 0.16f, (Screen.height - margin * 2 - gap * (n - 1)) / n);
            float y = margin;
            foreach (var item in m_Items)
            {
                item.Rect = new Rect(margin, y, Screen.width - margin * 2, h);
                y += h + gap;
            }
        }

        void BuildHierarchy()
        {
            m_Hierarchy = new AccessibilityHierarchy();
            AccessibilityNode focus = null;

            foreach (var item in m_Items)
            {
                var node = m_Hierarchy.AddNode(item.Label);
                node.role = item.Role;
                node.hint = item.Hint;
                node.frame = item.Rect;
                if (item.Value != null) node.value = item.Value();
                if (item.IsOn != null)
                    node.state = item.IsOn() ? AccessibilityState.Selected : AccessibilityState.None;

                var captured = item;
                if (item.OnInvoke != null)
                {
                    // در نسخه‌های قبل از ۶.۳ اسم این رویداد selected بود
                    node.invoked += () =>
                    {
                        captured.OnInvoke();
                        Refresh();
                        return true;
                    };
                }
                if (item.OnIncrement != null)
                    node.incremented += () => { captured.OnIncrement(); Refresh(); };
                if (item.OnDecrement != null)
                    node.decremented += () => { captured.OnDecrement(); Refresh(); };

                item.Node = node;
                if (item.Focus && focus == null) focus = node;
            }

            AssistiveSupport.activeHierarchy = m_Hierarchy;
            // به صفحه‌خوان می‌گیم «صفحه عوض شد» و فوکوس رو می‌بریم روی آیتم اصلی
            AssistiveSupport.notificationDispatcher.SendScreenChanged(focus);
        }
    }
}
