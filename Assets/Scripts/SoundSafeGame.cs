// Sound Safe (گاوصندوق صوتی) - تیم همدل
// یه بازی کاملاً صوتی: سه تا قفل، هر کدوم یه رقم مخفی از ۰ تا ۹.
// قفل رو می‌چرخونی، بوق «گرم و سرد» می‌گه چقدر نزدیکی، و امتحانش می‌کنی.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Accessibility;

namespace Hamdel.SoundSafe
{
    public sealed class SoundSafeGame : MonoBehaviour
    {
        const int LockCount = 3;
        const string BestKey = "soundsafe.best";
        const string AnnounceKey = "soundsafe.announce";

        enum Mode { Menu, Help, Play, Won }

        AccessibleScreen m_Screen;
        AudioSource m_Audio;
        AudioClip m_Click, m_Wrong, m_Unlock, m_Win, m_Start;
        readonly AudioClip[] m_Prox = new AudioClip[10];

        Mode m_Mode;
        int[] m_Secret = new int[LockCount];
        int m_LockIndex;
        int m_Dial;
        int m_Tries;
        float m_StartTime;
        float m_WinSeconds;
        GUIStyle m_ButtonStyle, m_LabelStyle, m_HeaderStyle;

        bool AnnounceDial
        {
            get => PlayerPrefs.GetInt(AnnounceKey, 1) == 1;
            set { PlayerPrefs.SetInt(AnnounceKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // بدون نیاز به ساختن صحنه: یونیتی خودش اینو بعد از لود صحنه اجرا می‌کنه
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<SoundSafeGame>() != null) return;
            var go = new GameObject("Sound Safe");
            DontDestroyOnLoad(go);
            go.AddComponent<SoundSafeGame>();
        }

        void Awake()
        {
            Application.targetFrameRate = 30;
            if (Camera.main == null)
            {
                var cam = new GameObject("Camera").AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.07f, 0.09f, 0.14f);
                cam.tag = "MainCamera";
            }

            m_Audio = gameObject.AddComponent<AudioSource>();
            gameObject.AddComponent<AudioListener>();
            m_Click = Tones.Click("click");
            m_Wrong = Tones.Beep("wrong", 140f, 0.35f, 0.5f, square: true);
            m_Unlock = Tones.Melody("unlock", new[] { 523f, 659f, 784f }, 0.11f);
            m_Win = Tones.Melody("win", new[] { 523f, 659f, 784f, 1047f, 784f, 1047f }, 0.14f);
            m_Start = Tones.Melody("start", new[] { 392f, 523f }, 0.1f);
            for (int d = 0; d < 10; d++) m_Prox[d] = Tones.Proximity(d);

            m_Screen = new AccessibleScreen();
        }

        void OnEnable() => AssistiveSupport.screenReaderStatusChanged += OnReaderChanged;
        void OnDisable()
        {
            AssistiveSupport.screenReaderStatusChanged -= OnReaderChanged;
            m_Screen?.Clear();
        }

        void Start() => ShowMenu();

        void OnReaderChanged(bool enabled) => m_Screen.OnScreenReaderStatusChanged(enabled);

        // ---------------- صفحه‌ها ----------------

        void ShowMenu()
        {
            m_Mode = Mode.Menu;
            int best = PlayerPrefs.GetInt(BestKey, 0);
            m_Screen.Show(new List<UiItem>
            {
                new UiItem { Label = "گاوصندوق صوتی", VisualText = "SOUND SAFE", Role = AccessibilityRole.Header },
                new UiItem { Label = "شروع بازی", VisualText = "Start", Focus = true,
                             Hint = "سه تا قفل منتظرتن", OnInvoke = StartGame },
                new UiItem { Label = "راهنما", VisualText = "How to play", OnInvoke = ShowHelp },
                new UiItem { Label = "اعلام عدد قفل", VisualText = "Speak dial number", Role = AccessibilityRole.Toggle,
                             Hint = "اگه صفحه‌خوانت عدد رو دوبار می‌خونه خاموشش کن",
                             IsOn = () => AnnounceDial,
                             Value = () => AnnounceDial ? "روشن" : "خاموش",
                             OnInvoke = () => { AnnounceDial = !AnnounceDial; Play(m_Click); } },
                new UiItem { Label = best > 0 ? $"بهترین رکورد: {Fa(best)} تلاش" : "هنوز رکوردی نداری",
                             VisualText = best > 0 ? $"Best: {best} tries" : "No record yet",
                             Role = AccessibilityRole.StaticText },
                new UiItem { Label = "خروج", VisualText = "Quit", OnInvoke = Application.Quit },
            });
        }

        void ShowHelp()
        {
            m_Mode = Mode.Help;
            m_Screen.Show(new List<UiItem>
            {
                new UiItem { Label = "راهنما", VisualText = "How to play", Role = AccessibilityRole.Header, Focus = true },
                new UiItem { Label = "سه تا قفل داری، هر کدوم یه رقم مخفی از صفر تا نُه.", VisualText = "3 locks, each hides a digit 0-9.", Role = AccessibilityRole.StaticText },
                new UiItem { Label = "روی قفل که هستی، با کشیدن یه انگشت به بالا یا پایین رقم رو عوض کن. با کیبورد هم فلش بالا و پایین.", VisualText = "Swipe up/down (or arrow keys) to turn the dial.", Role = AccessibilityRole.StaticText },
                new UiItem { Label = "هرچی به رقم درست نزدیک‌تر بشی، بوق زیرتر و تندتر می‌شه. روی رقم درست یه دینگ دوتایی می‌شنوی.", VisualText = "Higher, faster beeps = closer. Double ding = right digit.", Role = AccessibilityRole.StaticText },
                new UiItem { Label = "وقتی مطمئن شدی، روی قفل دوبار ضربه بزن یا دکمهٔ امتحان کن رو بزن. با کیبورد اینتر.", VisualText = "Double-tap the dial or press Try (Enter).", Role = AccessibilityRole.StaticText },
                new UiItem { Label = "هرچی تلاش کمتر، رکوردت بهتر.", VisualText = "Fewer tries = better score.", Role = AccessibilityRole.StaticText },
                new UiItem { Label = "برگشت", VisualText = "Back", OnInvoke = ShowMenu },
            });
        }

        void StartGame()
        {
            for (int i = 0; i < LockCount; i++) m_Secret[i] = Random.Range(0, 10);
            m_LockIndex = 0;
            m_Tries = 0;
            m_StartTime = Time.time;
            Play(m_Start);
            ShowLock();
        }

        void ShowLock()
        {
            m_Mode = Mode.Play;
            // هر قفل از یه جای تصادفی شروع می‌شه که الکی رو جواب نباشه
            do { m_Dial = Random.Range(0, 10); } while (m_Dial == m_Secret[m_LockIndex]);

            m_Screen.Show(new List<UiItem>
            {
                new UiItem { Label = $"قفل {Fa(m_LockIndex + 1)} از {Fa(LockCount)}",
                             VisualText = $"Lock {m_LockIndex + 1} / {LockCount}", Role = AccessibilityRole.Header },
                new UiItem { Label = "قفل", VisualText = "", Role = AccessibilityRole.Slider, Focus = true,
                             Hint = "بالا و پایین بکش تا بچرخه، دوبار ضربه بزن تا امتحان کنی",
                             Value = () => Fa(m_Dial),
                             OnIncrement = () => TurnDial(+1),
                             OnDecrement = () => TurnDial(-1),
                             OnInvoke = TryDial },
                new UiItem { Label = "امتحان کن", VisualText = "Try", OnInvoke = TryDial },
                new UiItem { Label = "دوباره گوش بده", VisualText = "Listen again", OnInvoke = PlayProximity },
                new UiItem { Label = "تلاش‌ها", VisualText = "", Role = AccessibilityRole.StaticText,
                             Value = () => Fa(m_Tries) },
                new UiItem { Label = "برگشت به منو", VisualText = "Menu", OnInvoke = ShowMenu },
            });
            PlayProximity();
        }

        void ShowWin()
        {
            m_Mode = Mode.Won;
            m_WinSeconds = Time.time - m_StartTime;
            int best = PlayerPrefs.GetInt(BestKey, 0);
            bool record = best == 0 || m_Tries < best;
            if (record) { PlayerPrefs.SetInt(BestKey, m_Tries); PlayerPrefs.Save(); }

            string summary = $"با {Fa(m_Tries)} تلاش توی {Fa(Mathf.RoundToInt(m_WinSeconds))} ثانیه بازش کردی." +
                             (record ? " رکورد جدید زدی!" : "");
            Play(m_Win);
            m_Screen.Show(new List<UiItem>
            {
                new UiItem { Label = "گاوصندوق باز شد!", VisualText = "UNLOCKED!", Role = AccessibilityRole.Header, Focus = true },
                new UiItem { Label = summary, VisualText = $"{m_Tries} tries, {Mathf.RoundToInt(m_WinSeconds)} s" + (record ? " - NEW RECORD" : ""),
                             Role = AccessibilityRole.StaticText },
                new UiItem { Label = "دوباره بازی", VisualText = "Play again", OnInvoke = StartGame },
                new UiItem { Label = "منو", VisualText = "Menu", OnInvoke = ShowMenu },
            });
        }

        // ---------------- منطق بازی ----------------

        void TurnDial(int step)
        {
            m_Dial = (m_Dial + step + 10) % 10;
            m_Screen.Refresh();
            if (AnnounceDial) m_Screen.Announce(Fa(m_Dial));
            PlayProximity();
        }

        void PlayProximity()
        {
            int distance = Mathf.Abs(m_Dial - m_Secret[m_LockIndex]);
            m_Audio.PlayOneShot(m_Click);
            m_Audio.clip = m_Prox[distance];
            m_Audio.PlayDelayed(0.04f);
        }

        void TryDial()
        {
            if (m_Mode != Mode.Play) return;
            m_Tries++;
            if (m_Dial == m_Secret[m_LockIndex])
            {
                m_LockIndex++;
                if (m_LockIndex >= LockCount) { ShowWin(); return; }
                Play(m_Unlock);
                m_Screen.Announce($"قفل باز شد! حالا قفل {Fa(m_LockIndex + 1)}");
                ShowLock();
            }
            else
            {
                Play(m_Wrong);
                string dir = m_Dial < m_Secret[m_LockIndex] ? "بیشترش کن" : "کمترش کن";
                m_Screen.Refresh();
                m_Screen.Announce($"نه. {dir}");
            }
        }

        void Play(AudioClip clip) => m_Audio.PlayOneShot(clip);

        // ---------------- ورودی کیبورد (برای ویندوز و مک و کیبورد بلوتوثی) ----------------

        void Update()
        {
            m_Screen.Tick();
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (m_Mode == Mode.Menu) Application.Quit(); else ShowMenu();
            }
            if (m_Mode != Mode.Play) return;
            if (Input.GetKeyDown(KeyCode.UpArrow)) TurnDial(+1);
            if (Input.GetKeyDown(KeyCode.DownArrow)) TurnDial(-1);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) TryDial();
            if (Input.GetKeyDown(KeyCode.Space)) PlayProximity();
#endif
        }

        // ---------------- نمای تصویری ساده (برای کسی که کنارت نگاه می‌کنه) ----------------

        void OnGUI()
        {
            if (m_ButtonStyle == null)
            {
                int size = Mathf.Max(18, Screen.height / 28);
                m_ButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = size };
                m_LabelStyle = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                m_HeaderStyle = new GUIStyle(m_LabelStyle) { fontSize = size * 2, fontStyle = FontStyle.Bold };
            }

            foreach (var item in m_Screen.Items)
            {
                string text = string.IsNullOrEmpty(item.VisualText) ? "" : item.VisualText;
                if (item.Role == AccessibilityRole.Slider)
                {
                    // قفل: دو دکمهٔ کوچیک - و + کنار عدد
                    var r = item.Rect;
                    float w = r.height;
                    if (GUI.Button(new Rect(r.x, r.y, w, r.height), "-", m_ButtonStyle)) TurnDial(-1);
                    if (GUI.Button(new Rect(r.xMax - w, r.y, w, r.height), "+", m_ButtonStyle)) TurnDial(+1);
                    GUI.Label(new Rect(r.x + w, r.y, r.width - 2 * w, r.height), m_Dial.ToString(), m_HeaderStyle);
                    continue;
                }
                if (item.Role == AccessibilityRole.StaticText && item.Value != null && item.Label == "تلاش‌ها")
                    text = $"Tries: {m_Tries}";
                if (item.Role == AccessibilityRole.Toggle)
                    text = $"{item.VisualText}: {(AnnounceDial ? "ON" : "OFF")}";

                if (item.Interactive)
                {
                    if (GUI.Button(item.Rect, text, m_ButtonStyle)) item.OnInvoke?.Invoke();
                }
                else
                {
                    GUI.Label(item.Rect, text, item.Role == AccessibilityRole.Header ? m_HeaderStyle : m_LabelStyle);
                }
            }
        }

        // عددها رو فارسی کن تا صفحه‌خوان فارسی درست بخونه
        static string Fa(int n)
        {
            var s = n.ToString();
            var chars = s.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (chars[i] >= '0' && chars[i] <= '9') chars[i] = (char)('۰' + (chars[i] - '0'));
            return new string(chars);
        }
    }
}
