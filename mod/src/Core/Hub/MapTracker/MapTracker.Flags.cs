using UnityEngine;

namespace BigWalkArchipelago.Core.Hub
{
    internal static partial class MapTracker
    {
        // Renderers off only: the game keeps the flag and may set its state again.
        private static void Hide(GourdFlag flag)
        {
            HiddenFlags[flag.GetInstanceID()] = flag;
            foreach (var renderer in flag.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
        }

        private static void Show(GourdFlag flag)
        {
            if (!HiddenFlags.Remove(flag.GetInstanceID()))
                return;
            foreach (var renderer in flag.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = true;
        }

        private static void SetGrey(PropertyBlockHelper helper, bool grey)
        {
            var settings = helper != null ? helper.colorSettings : null;
            if (settings == null || settings.Length == 0)
                return;
            var id = helper.GetInstanceID();
            if (grey == Greyed.ContainsKey(id))
                return;

            if (grey)
            {
                var original = new Color[settings.Length];
                for (var i = 0; i < settings.Length; i++)
                {
                    // An element of an IL2CPP struct array comes back as a copy.
                    var setting = settings[i];
                    original[i] = setting.color;
                    setting.color = Color.Lerp(setting.color, Grey, GreyAmount);
                    settings[i] = setting;
                }
                Original[id] = original;
                Greyed[id] = helper;
            }
            else
            {
                if (Original.TryGetValue(id, out var original))
                {
                    for (var i = 0; i < settings.Length && i < original.Length; i++)
                    {
                        var setting = settings[i];
                        setting.color = original[i];
                        settings[i] = setting;
                    }
                }
                Original.Remove(id);
                Greyed.Remove(id);
            }
            helper.Refresh();
        }

        private static float SizeOf(byte state) =>
            (state & HintBit) != 0 ? HintSize : (state & GreyBit) != 0 ? GreySize : 1f;

        private static void Resize(GourdFlag flag, float size)
        {
            var id = flag.GetInstanceID();
            if (!FlagScales.TryGetValue(id, out var saved))
            {
                if (size == 1f)
                    return;
                saved = (flag, flag.transform.localScale);
                FlagScales[id] = saved;
            }
            flag.transform.localScale = saved.scale * size;
        }

        private static void ApplyFlags(Dictionary<string, byte> states)
        {
            foreach (var flag in _map.GetComponentsInChildren<GourdFlag>(true))
            {
                if (flag == null || !states.TryGetValue("puzzle:" + flag.saveablePropName, out var state))
                    continue;
                var hinted = (state & HintBit) != 0;
                if ((state & Visible) == 0)
                {
                    Hide(flag);
                    MarkHint(flag, false);
                    continue;
                }
                Show(flag);
                Resize(flag, SizeOf(state));
                MarkHint(flag, hinted);
                foreach (var helper in flag.GetComponentsInChildren<PropertyBlockHelper>(true))
                    SetGrey(helper, (state & GreyBit) != 0);
            }
        }

        // Raises the flag on a glowing wire, as the other markers stand on their stick.
        private static void MarkHint(GourdFlag flag, bool hinted)
        {
            var key = flag.GetInstanceID();
            FlagHints.TryGetValue(key, out var hint);
            if (hinted && hint.wire == null)
            {
                var foot = flag.transform.position;
                var home = flag.transform.localPosition;
                // A cylinder is two units tall.
                var wire = WorldButtons.MakeSlab("AP hint wire", foot + Vector3.up * ((HintLift - WireRoot) / 2f),
                    Quaternion.identity, new Vector3(WireWidth, (HintLift + WireRoot) / 2f, WireWidth), Gold,
                    PrimitiveType.Cylinder);
                wire.transform.SetParent(flag.transform.parent, true);
                flag.transform.position = foot + Vector3.up * HintLift;
                FlagHints[key] = (flag, home, wire);
                Glowing.Add(wire.GetComponent<Renderer>());
            }
            else if (!hinted && FlagHints.Remove(key))
                DropHint(hint);
        }

        private static void DropHint((GourdFlag flag, Vector3 home, GameObject wire) hint)
        {
            if (hint.flag != null)
                hint.flag.transform.localPosition = hint.home;
            if (hint.wire != null)
                UnityEngine.Object.Destroy(hint.wire);
        }

        private static void RestoreAll()
        {
            DestroyMarkers();
            foreach (var helper in new List<PropertyBlockHelper>(Greyed.Values))
            {
                if (helper != null)
                    SetGrey(helper, false);
            }
            Greyed.Clear();
            Original.Clear();
            foreach (var (flag, scale) in FlagScales.Values)
            {
                if (flag != null)
                    flag.transform.localScale = scale;
            }
            FlagScales.Clear();
            foreach (var flag in new List<GourdFlag>(HiddenFlags.Values))
            {
                if (flag != null)
                    Show(flag);
            }
            HiddenFlags.Clear();
        }
    }
}
