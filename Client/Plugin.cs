using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using KeyboardShortcut = BepInEx.Unity.IL2CPP.Configuration.KeyboardShortcut;
using Comfort.Common;
using EFT;
using EFT.Hideout;
using UnityEngine;

namespace CultistCircle.Client;

[BepInPlugin("com.zezinho.cultistcircleplanner", "zezinho-CultistCirclePlanner", "1.1.1")]
[BepInDependency("com.sptushonka.core")]
public class Plugin : BasePlugin
{
    internal static ManualLogSource LogSource = null!;

    public override void Load()
    {
        LogSource = Log;
        try
        {
            new ScrollPatch().Enable();
        }
        catch (Exception ex)
        {
            Log.LogWarning($"The hideout may zoom while the window scrolls: {ex.Message}");
        }

        Ticker.Window = new CircleWindow(Config);
        AddComponent<Ticker>();
    }
}

/// <summary>Unity calls this one every frame; the window itself is an ordinary class.</summary>
public class Ticker : MonoBehaviour
{
    internal static CircleWindow? Window;

    public Ticker(IntPtr pointer) : base(pointer)
    {
    }

    public void Update() => Window?.Update();

    public void OnGUI() => Window?.OnGUI();
}

internal sealed partial class CircleWindow
{
    private static readonly JsonSerializerOptions JsonOptions = new() { IncludeFields = true, NumberHandling = JsonNumberHandling.AllowReadingFromString };
    private readonly GUI.WindowFunction _draw;

    private const float W = 760, H = 820, Pad = 20;

    private ConfigEntry<bool> _portuguese = null!;
    private ConfigEntry<KeyboardShortcut> _hotkey = null!;
    private ConfigEntry<int> _scale = null!;

    private readonly IconCache _icons = new();
    private readonly ClickBlocker _blocker = new();
    private readonly ToolbarButton _toolbar;
    private HideoutScreenOverlay? _overlay;
    private float _nextLookup;
    private float _lastToggle;
    private bool _open;
    private Rect _window = new(0, 0, W, H);
    private Ui _ui = null!;
    private string _tooltip = "";

    private readonly ConfigFile _config;

    public CircleWindow(ConfigFile config)
    {
        _config = config;
        _toolbar = new ToolbarButton("CultistCircleButton", CircleUnlocked);
        _portuguese = config.Bind("General", "Portuguese", false, "Show the window in Portuguese");
        _hotkey = config.Bind("General", "Open key", new KeyboardShortcut(KeyCode.None), "Opens the Cultist Circle window in the hideout (none by default: use the circle button in the left toolbar)");
        _scale = config.Bind("General", "Window scale %", 100, new ConfigDescription("Size of the window. Ctrl + mouse wheel over the window changes it too", new AcceptableValueRange<int>(70, 140)));
        _draw = new Action<int>(DrawWindow);
    }

    private bool PT => _portuguese.Value;

    private string T(string en, string pt) => PT ? pt : en;

    private static Player? RaidPlayer => Singleton<GameWorld>.Instantiated && Singleton<GameWorld>.Instance is { } world && world.TryCast<HideoutGameWorld>() is null ? world.MainPlayer : null;

    // The hideout screen wins: it is never open in a raid, while the world can look like a raid's depending on other mods
    private bool InRaid => !InHideout && RaidPlayer != null;

    private bool InHideout => _overlay != null && _overlay.isActiveAndEnabled;

    // The circle can only be used once its hideout area is built
    private static bool CircleUnlocked() =>
        Singleton<HideoutRepresentation>.Instantiated && Singleton<HideoutRepresentation>.Instance.AreaDatas.Any(a => a.Template.Type == EAreaType.CircleOfCultists && a.CurrentLevel >= 1);

    public void Update()
    {
        // Scene-wide searches stutter on big raid maps, and the hideout screens do not exist there
        if (Time.unscaledTime >= _nextLookup)
        {
            _nextLookup = Time.unscaledTime + 1f;
            if (!InRaid && _overlay == null) _overlay = UnityEngine.Object.FindObjectOfType<HideoutScreenOverlay>(true);
        }

        if (_open && (!InHideout || !CircleUnlocked()))
        {
            _open = false;
        }

        if (_overlay != null)
        {
            _toolbar.Sync(_overlay, _open, () => "Cultist Circle", Toggle);
        }

        if (InHideout && _hotkey.Value.MainKey != KeyCode.None && _hotkey.Value.IsDown() && CircleUnlocked())
        {
            Toggle();
        }

        ScrollPatch.Blocked = _open && InHideout;
        _blocker.Sync(_open && InHideout, new Rect(_window.x * Ui.Scale, _window.y * Ui.Scale, _window.width * Ui.Scale, _window.height * Ui.Scale));
    }

    private void Toggle()
    {
        if (!CircleUnlocked()) return;
        if (_open)
        {
            // The game can hand over the same click twice; only that echo may not close a window it just opened
            if (Time.unscaledTime - _lastToggle >= 0.25f) _open = false;
            return;
        }

        _lastToggle = Time.unscaledTime;
        _open = true;
        _window.x = (Screen.width / Ui.Scale - _window.width) / 2;
        _window.y = (Screen.height / Ui.Scale - _window.height) / 2;
        CircleOpen();
    }

    public void OnGUI()
    {
        if (!_open || !InHideout)
        {
            return;
        }

        Ui.UserScale = _scale.Value / 100f;
        _ui ??= new Ui();
        var matrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Ui.Scale, Ui.Scale, 1));

        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
        {
            _open = false;
            Event.current.Use();
        }

        // Ctrl + wheel over the window resizes it
        if (Event.current.type == EventType.ScrollWheel && Event.current.control && _window.Contains(Event.current.mousePosition))
        {
            _scale.Value = Mathf.Clamp(_scale.Value - (int)Mathf.Sign(Event.current.delta.y) * 5, 70, 140);
            Event.current.Use();
        }

        if (_open)
        {
            _window = GUI.Window(0x5A5B, _window, _draw, GUIContent.none, _ui.Plain);
        }

        GUI.matrix = matrix;
    }

    private void DrawWindow(int id)
    {
        var ui = _ui;
        GUI.DrawTexture(new Rect(0, 0, W, H), ui.Bg);
        ui.Box(new Rect(0, 0, W, H), ui.Clear, ui.Line);
        GUI.DrawTexture(new Rect(0, 0, W, 3), ui.OrangeTex);
        DrawCircleWindow();
    }
}

// Read by name through reflection by the BepInEx configuration manager
internal sealed class ConfigurationManagerAttributes
{
    public bool? Browsable;
}
