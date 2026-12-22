using UnityEngine;
using UnityEngine.UI;

namespace BigWalkArchipelago.Patches.Menus
{
    // The title logo as six circles, which arrive on the beats of the splash and join up.
    internal static class TitleMenuArchipelagoLogo
    {
        private const string Tag = "[TitleLogo]";
        private const string ClonePrefix = "ApDot_";

        // The game shows these on the music's first four beats and hides them on the next four.
        private static readonly string[] SplashPaths =
        {
            "FadeGroup/GameObject (1)/HH Logo",
            "FadeGroup/GameObject (1)/Text (TMP)",
            "FadeGroup/GameObject/Text (TMP) (1)",
            "FadeGroup/GameObject/HH Logo (1)",
        };

        // Logo-local units: the Logo rect is 1000 x 1000, the dot sprites 450 x 450.
        private static readonly Vector2 RingCentre = new Vector2(0f, 15f);
        private const float RingRadius = 150f;
        private const float RingScale = 185f / 450f;
        // The size of the dots in the game's own logo.
        private const float ScatterScale = 0.6f;
        private const float TitleScale = 0.8f;

        private const float PopDuration = 0.2f;
        private const float JoinDelay = 0.35f;
        private const float JoinDuration = 0.65f;
        private const float PulseDuration = 0.22f;
        private const float PulseSize = 0.12f;
        // As long as the title screen's own fade.
        private const float TitleFadeDuration = 1f;

        private const int LastPopBeat = 6;
        private const int LastBeat = 8;

        // Scattered a sixth of a turn behind their place, so that they all turn as they join.
        // Drawn in this order, so each circle overlaps the ones before it, as in the AP icon.
        private static readonly Dot[] Dots =
        {
            new Dot("dot_red", "red", 90f, 0xBB3102, 3, 640f, 140f),
            new Dot("dot_yellow", "yellow", 150f, 0xF5CC47, 2, -60f, 120f),
            new Dot(null, "green", 30f, 0x49B38A, 4, 730f, -480f),
            new Dot("dot_blue", "blue", -150f, 0x4B72B0, 1, -740f, -20f),
            new Dot(null, "purple", -30f, 0x9A6BA8, 5, 60f, -580f),
            new Dot(null, "orange", -90f, 0xE0853A, 6, -700f, -560f),
        };

        private static Transform _titleMenu;
        private static Transform _logo;
        private static Image _title;
        private static int _logoIndex;
        private static RectTransform[] _rects;
        private static readonly float[] _popStarts = new float[Dots.Length];

        private static readonly GameObject[] _splashParts = new GameObject[SplashPaths.Length];
        private static readonly bool[] _seen = new bool[SplashPaths.Length];
        private static int _beat;

        // How far the dots are from their scattered places (0) to the ring (1).
        private static float _gathered = 1f;
        private static float _joinStart = -1f;
        private static float _pulseStart = -1f;

        private static bool _playing;
        private static float _titleStart = -1f;

        internal static void OnSplash(SplashMenu splash)
        {
            var menus = splash.transform.parent;
            var titleMenu = menus != null ? menus.Find("TitleMenu") : null;
            if (_playing || titleMenu == null || !Ready(titleMenu))
                return;

            for (int i = 0; i < SplashPaths.Length; i++)
            {
                var part = splash.transform.Find(SplashPaths[i]);
                if (part == null)
                {
                    Plugin.Log.LogWarning($"{Tag} {SplashPaths[i]} not found, the logo comes with the title.");
                    return;
                }
                _splashParts[i] = part.gameObject;
                _seen[i] = false;
            }

            _beat = 0;
            _gathered = 0f;
            _joinStart = -1f;
            _pulseStart = -1f;
            for (int i = 0; i < Dots.Length; i++)
                _popStarts[i] = -1f;
            SetTitleAlpha(0f);
            _logo.SetParent(menus, false);
            // Behind the splash, whose texts can reach the circles in some languages.
            _logo.SetSiblingIndex(splash.transform.GetSiblingIndex());
            _playing = true;
            Animate();
        }

        internal static void OnTitle(TitleMenu menu)
        {
            if (!Ready(menu.transform) || _logo.parent == menu.transform)
                return;

            // Above the title screen's fade cover, which would hide the circles for its duration.
            _logo.SetParent(menu.transform, false);
            _logo.SetAsLastSibling();
            _titleStart = Time.unscaledTime;

            // The splash was skipped: whatever is missing comes at once and joins the ring.
            if (_beat < LastBeat)
            {
                for (int beat = _beat + 1; beat <= LastPopBeat; beat++)
                    Pop(beat);
                _beat = LastBeat;
                _joinStart = Time.unscaledTime;
            }
            Animate();
        }

        internal static void FollowSplash()
        {
            if (!_playing || _beat >= LastBeat)
                return;

            int beat = _beat;
            for (int i = 0; i < _splashParts.Length; i++)
            {
                if (_splashParts[i].activeSelf)
                {
                    _seen[i] = true;
                    beat = Math.Max(beat, i + 1);
                }
                else if (_seen[i])
                {
                    beat = Math.Max(beat, _splashParts.Length + i + 1);
                }
            }
            while (_beat < beat)
                Play(++_beat);
        }

        internal static void Animate()
        {
            if (!_playing || _rects == null || _rects[0] == null)
                return;

            float now = Time.unscaledTime;
            if (_joinStart >= 0f)
            {
                float t = Mathf.Clamp01((now - _joinStart) / JoinDuration);
                // Pulled in faster and faster, then stopped by the others.
                _gathered = t * t * t;
                if (t >= 1f)
                {
                    _joinStart = -1f;
                    _pulseStart = now;
                }
            }
            PlaceAll(now);

            if (_titleStart < 0f)
                return;
            float shown = Mathf.Clamp01((now - _titleStart) / TitleFadeDuration);
            SetTitleAlpha(shown);
            if (shown >= 1f && _gathered >= 1f)
            {
                _playing = false;
                _titleStart = -1f;
                _logo.SetSiblingIndex(_logoIndex);
            }
        }

        internal static void Failed(Exception ex)
        {
            Plugin.Log.LogWarning($"{Tag} Failed to show the Archipelago logo, ignored: {ex.Message}");
            _playing = false;
            if (_logo == null || _titleMenu == null)
                return;
            _logo.SetParent(_titleMenu, false);
            _logo.SetSiblingIndex(_logoIndex);
            SetTitleAlpha(1f);
        }

        private static void Play(int beat)
        {
            if (beat <= LastPopBeat)
                Pop(beat);
            else
                _pulseStart = Time.unscaledTime;
            if (beat == LastBeat)
                _joinStart = Time.unscaledTime + JoinDelay;
        }

        private static void Pop(int beat)
        {
            for (int i = 0; i < Dots.Length; i++)
            {
                if (Dots[i].Beat == beat)
                    _popStarts[i] = Time.unscaledTime;
            }
        }

        private static void PlaceAll(float now)
        {
            float pulse = 0f;
            if (_pulseStart >= 0f)
            {
                float left = 1f - Mathf.Clamp01((now - _pulseStart) / PulseDuration);
                pulse = PulseSize * left * left;
            }

            float size = Mathf.Lerp(ScatterScale, RingScale, _gathered) * (1f + pulse);
            for (int i = 0; i < _rects.Length; i++)
            {
                float pop = _popStarts[i] < 0f ? 0f : EaseOutBack(Mathf.Clamp01((now - _popStarts[i]) / PopDuration));
                _rects[i].anchoredPosition = Vector2.Lerp(Dots[i].Scattered, Dots[i].InRing, _gathered);
                _rects[i].localScale = new Vector3(size * pop, size * pop, 1f);
            }
        }

        private static bool Ready(Transform titleMenu)
        {
            if (_rects == null || _rects[0] == null)
                Build(titleMenu);
            return _rects != null;
        }

        private static void Build(Transform titleMenu)
        {
            _rects = null;
            var logo = titleMenu.Find("Logo");
            var title = logo != null ? logo.Find("title") : null;
            var template = logo != null ? logo.Find("dot_red") : null;
            if (title == null || template == null)
            {
                Plugin.Log.LogWarning($"{Tag} Logo, title or dot_red not found, logo left as is.");
                return;
            }

            var rects = new RectTransform[Dots.Length];
            for (int i = 0; i < Dots.Length; i++)
            {
                var dot = Dots[i];
                Transform t = dot.GameName != null ? logo.Find(dot.GameName) : null;
                if (t == null)
                {
                    var copy = UnityEngine.Object.Instantiate(template.gameObject, logo, false);
                    copy.name = ClonePrefix + dot.Name;
                    t = copy.transform;
                }

                var image = t.GetComponent<Image>();
                if (image != null)
                {
                    image.color = dot.Colour;
                    image.raycastTarget = false;
                }

                var rect = t.Cast<RectTransform>();
                // Each dot keeps a different rotation so the rough sprite edge does not repeat.
                rect.localRotation = Quaternion.Euler(0f, 0f, dot.Angle * 7f);
                rect.anchoredPosition = dot.InRing;
                rect.localScale = new Vector3(RingScale, RingScale, 1f);
                rect.SetSiblingIndex(i);
                rects[i] = rect;
            }

            title.SetAsLastSibling();
            title.localScale = new Vector3(TitleScale, TitleScale, 1f);
            _title = title.GetComponent<Image>();
            if (_title != null)
                _title.raycastTarget = false;
            _titleMenu = titleMenu;
            _logo = logo;
            _logoIndex = logo.GetSiblingIndex();
            _playing = false;
            _titleStart = -1f;
            _rects = rects;
            Plugin.Log.LogInfo($"{Tag} Title logo replaced by the Archipelago circles.");
        }

        private static void SetTitleAlpha(float alpha)
        {
            if (_title == null)
                return;
            var colour = _title.color;
            colour.a = alpha;
            _title.color = colour;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        private readonly struct Dot
        {
            internal readonly string GameName;
            internal readonly string Name;
            internal readonly float Angle;
            internal readonly Color Colour;
            internal readonly int Beat;
            internal readonly Vector2 Scattered;
            internal readonly Vector2 InRing;

            internal Dot(string gameName, string name, float angle, int rgb, int beat, float x, float y)
            {
                GameName = gameName;
                Name = name;
                Angle = angle;
                Colour = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                Beat = beat;
                Scattered = new Vector2(x, y);
                float rad = angle * Mathf.Deg2Rad;
                InRing = RingCentre + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * RingRadius;
            }
        }
    }
}
