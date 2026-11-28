using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.UI.Phone;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ModTools
{
    /// <summary>
    /// Adds a "MOD" icon to the phone's home screen, copied from the game's own app-icon template.
    ///
    /// No Harmony hooks on the phone: a hook puts .NET code inside the game's call, and if the game hits an internal
    /// error there it can't unwind through the .NET code and the game aborts (this crashed the NPC Customization mod
    /// when opening the phone). Instead the icon is added by checking for the home screen once a second, and any game
    /// scripts are stripped from the copy so only plain Unity UI is left.
    /// </summary>
    public static class PhoneIcon
    {
        static GameObject _icon, _holder;
        static Sprite _sprite;
        static float _nextCheck;
        static bool _closePhonePending;

        public static void Update()
        {
            if (_closePhonePending) { _closePhonePending = false; ClosePhone(); }
            if (_icon != null || Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + 1f;
            try { Create(PlayerSingleton<HomeScreen>.Instance); } catch { }
        }

        static void Create(HomeScreen hs)
        {
            if (hs == null || hs.appIconPrefab == null || hs.appIconContainer == null) return;
            try
            {
                if (_holder == null)
                {
                    _holder = new GameObject("ModTools_IconHolder");
                    _holder.SetActive(false);
                    UnityEngine.Object.DontDestroyOnLoad(_holder);
                }
                var icon = UnityEngine.Object.Instantiate(hs.appIconPrefab, _holder.transform);
                icon.name = "ModTools_AppIcon";
                var stripped = new List<string>();
                foreach (var mb in icon.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null) continue;
                    var type = mb.GetIl2CppType();
                    if ((type.Namespace ?? "").StartsWith("UnityEngine")) continue;
                    stripped.Add(type.Name);
                    try { UnityEngine.Object.DestroyImmediate(mb); } catch { }
                }

                foreach (var t in icon.GetComponentsInChildren<Text>(true))
                {
                    if (IsBadge(t.transform, icon.transform)) continue;
                    t.text = "MOD";
                    break;
                }
                foreach (var tr in icon.GetComponentsInChildren<Transform>(true))
                    if (tr != icon.transform && tr.name.IndexOf("notif", StringComparison.OrdinalIgnoreCase) >= 0) tr.gameObject.SetActive(false);

                // Icon picture: the deepest Image (the root one is the button background).
                Image pic = null; int best = -1;
                foreach (var img in icon.GetComponentsInChildren<Image>(true))
                {
                    if (img.gameObject == icon) continue;
                    int depth = 0; for (var p = img.transform; p != null && p != icon.transform; p = p.parent) depth++;
                    if (depth > best) { best = depth; pic = img; }
                }
                if (pic != null) { pic.sprite = MakeSprite(); pic.color = Color.white; }

                var button = icon.GetComponent<Button>() ?? icon.GetComponentInChildren<Button>(true);
                if (button != null)
                {
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(new Action(OnClicked)));
                }

                icon.transform.SetParent(hs.appIconContainer, false);
                icon.SetActive(true);
                _icon = icon;
                Mod.Log.Msg("Added MOD app to the phone" + (stripped.Count > 0 ? $" (removed game scripts from the copy: {string.Join(", ", stripped)})" : ""));
            }
            catch (Exception e)
            {
                Mod.Log.Warning($"Could not add the MOD phone app: {e.Message}");
            }
        }

        static bool IsBadge(Transform t, Transform root)
        {
            for (var p = t; p != null && p != root; p = p.parent)
                if (p.name.IndexOf("notif", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        // Called by the game's UI code: guarded so nothing can escape into the game.
        static void OnClicked()
        {
            try
            {
                Mod.Trace("MOD app tapped");
                _closePhonePending = true;   // close the phone next frame, the same way Esc does
                ToolsWindow.OpenSoon(0.15f);
            }
            catch (Exception e) { Mod.Log.Error($"MOD app click failed: {e.Message}"); }
        }

        static void ClosePhone()
        {
            try { PersistentSingleton<Il2CppScheduleOne.GameInput>.Instance?.Exit(Il2CppScheduleOne.ExitType.Primary); } catch { }
            try
            {
                var phone = PlayerSingleton<Phone>.Instance;
                if (phone != null && phone.IsOpen) phone.SetIsOpen(false);
            }
            catch { }
        }

        /// <summary>Generated icon: dark slate with an orange wrench.</summary>
        static Sprite MakeSprite()
        {
            if (_sprite != null) return _sprite;
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { name = "ModTools_Icon" };
            var top = new Color(0.22f, 0.25f, 0.30f); var bottom = new Color(0.12f, 0.13f, 0.16f);
            var orange = new Color(1f, 0.6f, 0.15f);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    var c = Color.Lerp(bottom, top, y / (float)S);
                    // wrench along the diagonal: a handle bar plus a ring head with a notch
                    float u = (x - S / 2f) / S, v = (y - S / 2f) / S;
                    float along = (u + v) * 0.7071f, across = (u - v) * 0.7071f;
                    bool handle = Mathf.Abs(across) < 0.06f && along > -0.36f && along < 0.12f;
                    float hx = along - 0.2f, hy = across;
                    float r = Mathf.Sqrt(hx * hx + hy * hy);
                    bool head = r < 0.17f && r > 0.07f && !(hx > 0 && Mathf.Abs(hy) < 0.06f);
                    if (handle || head) c = orange;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            _sprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            UnityEngine.Object.DontDestroyOnLoad(tex);
            UnityEngine.Object.DontDestroyOnLoad(_sprite);
            return _sprite;
        }
    }
}
