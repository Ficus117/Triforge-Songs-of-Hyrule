using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;
using Buttons = Triforge.Api.Buttons;

namespace SongsOfHyrule;

/// <summary>A line of keys and what they do, with letters of any size, and what the player calls each button.</summary>
internal static class Keys
{
    /// <summary>The player last used a keyboard, not a controller.</summary>
    public static bool ByKeyboard { get; private set; } = true;

    /// <summary>What the player uses now, asked each frame of a screen.</summary>
    public static void Follow(UiInput input, Buttons held)
    {
        if (input.Keyboard.GetPressedKeyCount() > 0) ByKeyboard = true;
        else if (held != 0) ByKeyboard = false;
    }

    public static string Name(Buttons button) =>
        Game.Controls.ByTouch ? button == Buttons.Start ? "Menu" : button.ToString()
        : (ByKeyboard ? Game.Controls.Keyboard(button) : Game.Controls.Controller(button))?.Name ?? button.ToString();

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
