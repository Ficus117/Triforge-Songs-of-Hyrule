using Microsoft.Xna.Framework;
using GamePad = Microsoft.Xna.Framework.Input.GamePad;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace SongsOfHyrule;

/// <summary>A line of keys and what they do, with letters of any size, and what the player calls each button.</summary>
internal static class Keys
{
    /// <summary>The player last used a keyboard, not a controller.</summary>
    public static bool ByKeyboard { get; private set; } = true;

    /// <summary>The controller used last is a PlayStation's (its buttons have shapes) or a Nintendo's (its letters have no colors).</summary>
    public static bool IsPlayStation { get; private set; }
    public static bool IsNintendo { get; private set; }

    /// <summary>The notes are played on a controller: they show its own buttons.</summary>
    public static bool ByController => !ByKeyboard && !Game.Controls.ByTouch;

    /// <summary>What the player uses now, asked each frame of a screen.</summary>
    public static void Follow(Buttons held)
    {
        if (Game.Controls.HeldInputs(true).Count > 0) ByKeyboard = true;
        else if (held != 0)
        {
            ByKeyboard = false;
            LookAtController();
        }
    }

    // the kinds and their names as Triforge's own help of the keys tells them
    private static void LookAtController()
    {
        for (int i = 0; i < 4; i++)
        {
            var pad = GamePad.GetState(i);
            if (!pad.IsConnected || pad.Buttons == default && pad.DPad == default && pad.Triggers == default) continue;
            string name = GamePad.GetCapabilities(i).DisplayName ?? "";
            bool Has(params string[] words) => words.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase));
            IsPlayStation = Has("ps3", "ps4", "ps5", "playstation", "dualshock", "dualsense", "sony");
            IsNintendo = !IsPlayStation && Has("nintendo", "switch", "joy-con", "joycon", "pro controller");
            return;
        }
    }

    /// <summary>What is written on a note's button: the controller's own one that plays it, else the console's letter.</summary>
    public static string OnButton(Buttons button) =>
        ByController && Called(Game.Controls.Controller(button)) is { Length: > 0 } name ? name.Replace("Button ", "") : button.ToString();

    /// <summary>An input's name; a controller's as that controller has it on its shoulders and triggers.</summary>
    public static string Called(ControlInput input) => input is { IsKeyboard: false } ? (input.Name, IsPlayStation, IsNintendo) switch
    {
        ("LB", true, _) => "L1", ("RB", true, _) => "R1", ("LT", true, _) => "L2", ("RT", true, _) => "R2",
        ("LB", _, true) => "L", ("RB", _, true) => "R", ("LT", _, true) => "ZL", ("RT", _, true) => "ZR",
        _ => input.Name,
    } : input?.Name;

    public static string Name(Buttons button) =>
        Game.Controls.ByTouch ? button == Buttons.Start ? "Menu" : button.ToString()
        : Called(ByKeyboard ? Game.Controls.Keyboard(button) : Game.Controls.Controller(button)) ?? button.ToString();

    /// <summary>How wide <see cref="Draw"/> makes the line.</summary>
    public static float Width(UiPainter p, float zoom, (string Key, string What)[] hints) =>
        hints.Sum(h => Wide(p, zoom, h.Key) + Wide(p, zoom, h.What) + 42 * p.S * zoom) - 20 * p.S * zoom;

    public static void Draw(UiPainter p, float center, float y, float zoom, (string Key, string What)[] hints)
    {
        float s = p.S * zoom, line = p.LineHeight(UiTextSize.Small) * zoom, x = center - Width(p, zoom, hints) / 2;
        foreach (var (key, what) in hints)
        {
            var cap = new Rectangle((int)x, (int)(y - 2 * s), (int)(Wide(p, zoom, key) + 16 * s), (int)(line + 4 * s));
            p.Fill(cap, UiTheme.Gold * 0.7f);
            int rim = Math.Max(1, (int)(1.5f * s));
            p.Fill(new Rectangle(cap.X + rim, cap.Y + rim, cap.Width - 2 * rim, cap.Height - 2 * rim), new Color(35, 27, 18));
            p.Text(key, x + 8 * s, y, UiTheme.Gold, UiTextSize.Small, zoom);
            p.Text(what, cap.Right + 6 * s, y, UiTheme.Dim, UiTextSize.Small, zoom);
            x = cap.Right + 26 * s + Wide(p, zoom, what);
        }
    }

    private static float Wide(UiPainter p, float zoom, string text) => p.Measure(text, UiTextSize.Small).X * zoom;
}
