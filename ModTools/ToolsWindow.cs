using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.PlayerScripts;
using UnityEngine;

namespace ModTools
{
    /// <summary>
    /// The Mod Tools window (IMGUI). This game build is missing parts of Unity's IMGUI (text fields, DrawTexture,
    /// scroll views...), so only methods confirmed to be native are used: GUI.Window, GUI.Box/Button/Label with a
    /// Rect, the GUILayout calls that take an Il2CppReferenceArray of options, and GetRect with a style.
    /// </summary>
    public static class ToolsWindow
    {
        public static bool IsOpen { get; private set; }

        static float _openAt = -1f;
        static Rect _window;
        static GUI.WindowFunction _windowFunc;
        const int WindowId = 0x4D4F4454;

        static List<Teleport.Destination> _destinations = new();
        static int _listOffset;
        static string _status = "";
        static Teleport.Destination _pendingTeleport;
        static bool _closeRequested;
        static Il2CppScheduleOne.GameInput.ExitDelegate _exitDelegate;

        // ---------------------------------------------------------------- open / close

        public static void OpenSoon(float delay) => _openAt = Time.unscaledTime + delay;

        public static void Open()
        {
            if (IsOpen) return;
            if (Player.Local == null) { Mod.Log.Msg("Mod Tools: load a save first."); return; }
            Mod.Trace("tools window opening");
            IsOpen = true;
            _status = "";
            Refresh();
            SetPlayerControl(false);
            try
            {
                _exitDelegate ??= new Action<Il2CppScheduleOne.ExitAction>(OnExitPressed);
                Il2CppScheduleOne.GameInput.RegisterExitListener(_exitDelegate, 100);
            }
            catch (Exception e) { Mod.Log.Warning($"Could not register Esc handler: {e.Message}"); }
        }

        public static void Close()
        {
            if (!IsOpen) return;
            Mod.Trace("tools window closing");
            IsOpen = false;
            _closeRequested = false;
            try { if (_exitDelegate != null) Il2CppScheduleOne.GameInput.DeregisterExitListener(_exitDelegate); } catch { }
            SetPlayerControl(true);
        }

        // Called by the game's input code when Esc is pressed: guarded, and the close happens next frame.
        static void OnExitPressed(Il2CppScheduleOne.ExitAction action)
        {
            try
            {
                if (!IsOpen || action == null || action.Used) return;
                action.used = true;
                _closeRequested = true;
            }
            catch (Exception e) { Mod.Log.Error($"Esc handler failed: {e.Message}"); }
        }

        static void SetPlayerControl(bool enabled)
        {
            try
            {
                var cam = PlayerSingleton<PlayerCamera>.Instance;
                if (cam != null)
                {
                    if (enabled)
                    {
                        cam.RemoveActiveUIElement("ModTools");
                        if (cam.ActiveUIElementCount == 0) { cam.SetCanLook(true); cam.LockMouse(true); }
                    }
                    else
                    {
                        cam.AddActiveUIElement("ModTools");
                        cam.SetCanLook(false);
                        cam.FreeMouse(true);
                    }
                }
                var move = PlayerSingleton<PlayerMovement>.Instance;
                if (move != null) move.CanMove = enabled;
                var inv = PlayerSingleton<PlayerInventory>.Instance;
                if (inv != null) inv.SetInventoryEnabled(enabled);
            }
            catch (Exception e) { Mod.Log.Warning($"Could not change player controls: {e.Message}"); }
        }

        static void Refresh()
        {
            try { _destinations = Teleport.OwnedDestinations(); }
            catch (Exception e) { _destinations = new(); _status = "Could not read properties: " + e.Message; }
            _listOffset = 0;
        }

        public static void Update()
        {
            // Teleport after the window has closed and controls are back, so the move isn't fighting the UI lock.
            if (!IsOpen && _pendingTeleport != null)
            {
                var d = _pendingTeleport; _pendingTeleport = null;
                var problem = Teleport.To(d);
                if (problem != null) { Mod.Log.Msg("Teleport: " + problem); Open(); _status = problem; }
            }

            if (_openAt >= 0 && Time.unscaledTime >= _openAt) { _openAt = -1f; Open(); }
            if (!IsOpen) return;
            if (_closeRequested) { Close(); return; }

            // Keep the cursor free and the player frozen while open (other systems may re-enable them).
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            try
            {
                var cam = PlayerSingleton<PlayerCamera>.Instance;
                if (cam != null && cam.CanLook) cam.SetCanLook(false);
                var move = PlayerSingleton<PlayerMovement>.Instance;
                if (move != null && move.CanMove) move.CanMove = false;
            }
            catch { }
        }

        // ---------------------------------------------------------------- drawing

        static Il2CppReferenceArray<GUILayoutOption> O(params GUILayoutOption[] o) => new(o);
        static GUILayoutOption W(float w) => GUILayout.Width(w);
        static GUILayoutOption H(float h) => GUILayout.Height(h);

        public static void OnGUI()
        {
            if (!IsOpen) return;
            float scale = Mathf.Clamp(Screen.height / 1080f, 0.75f, 2f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float sw = Screen.width / scale, sh = Screen.height / scale;
            if (_window.width == 0) _window = new Rect((sw - 560) / 2, Mathf.Max(10, (sh - 640) / 2), 560, 640);
            _windowFunc ??= DelegateSupport.ConvertDelegate<GUI.WindowFunction>(new Action<int>(DrawWindow));
            _window = GUI.Window(WindowId, _window, _windowFunc, "Mod Tools  —  Esc to close");
            GUI.matrix = Matrix4x4.identity;
        }

        static void DrawWindow(int id)
        {
            try
            {
                GUILayout.BeginVertical(O());
                GUILayout.Label("TELEPORT  —  owned properties and businesses", O());
                GUILayout.BeginHorizontal(O());
                if (GUILayout.Button("Refresh list", O(W(140), H(26)))) Refresh();
                GUILayout.Label($"  {_destinations.Count} place(s)", O());
                GUILayout.EndHorizontal();
                GUILayout.Space(4);

                const int rows = 16; const float rowH = 30f, width = 530f;
                int maxOff = Math.Max(0, _destinations.Count - rows);
                _listOffset = Mathf.Clamp(_listOffset, 0, maxOff);
                var area = GUILayoutUtility.GetRect(width, rows * rowH, GUI.skin.label, O(W(width), H(rows * rowH)));
                GUI.Box(area, "");
                if (_destinations.Count == 0)
                    GUI.Label(new Rect(area.x + 10, area.y + 10, area.width - 20, 24), "No owned properties found.");
                for (int i = 0; i < rows && _listOffset + i < _destinations.Count; i++)
                {
                    var d = _destinations[_listOffset + i];
                    var r = new Rect(area.x + 4, area.y + i * rowH + 2, area.width - 8, rowH - 4);
                    GUI.Label(new Rect(r.x + 6, r.y + 4, r.width - 140, r.height), d.Name + (d.IsBusiness ? "   (business)" : ""));
                    if (GUI.Button(new Rect(r.xMax - 120, r.y, 120, r.height), "Teleport"))
                    {
                        _pendingTeleport = d;
                        Close();
                    }
                }
                var ev = Event.current;
                if (ev != null && ev.type == EventType.ScrollWheel && area.Contains(ev.mousePosition))
                { _listOffset = Mathf.Clamp(_listOffset + (ev.delta.y > 0 ? 3 : -3), 0, maxOff); ev.Use(); }

                if (_destinations.Count > rows)
                {
                    GUILayout.BeginHorizontal(O());
                    if (GUILayout.Button("Up", O(W(60), H(24)))) _listOffset = Math.Max(0, _listOffset - rows + 1);
                    GUILayout.Label($"  {_listOffset + 1}-{Math.Min(_destinations.Count, _listOffset + rows)} of {_destinations.Count}", O());
                    if (GUILayout.Button("Down", O(W(60), H(24)))) _listOffset = Math.Min(maxOff, _listOffset + rows - 1);
                    GUILayout.EndHorizontal();
                }

                GUILayout.Space(6);
                if (!string.IsNullOrEmpty(_status)) GUILayout.Label(_status, O());
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Close", O(H(30)))) Close();
                GUILayout.EndVertical();
            }
            catch (Exception e)
            {
                Mod.Log.Error($"Tools window UI error: {e.Message}");
            }
        }
    }
}
