using Triforge.Api;
using Buttons = Triforge.Api.Buttons;
using Key = Microsoft.Xna.Framework.Input.Keys;

namespace SongsOfHyrule;

/// <summary>
/// What lowers and raises the flute's notes: the game's L and R, always, and for each a key and a controller button of the
/// player's own beside them. The Keybind Manager's table shows and changes these (its ModKey.cs tells how); with no choice made
/// they are L's and R's own. They count on the flute screen only, so they clash with nothing the same button does in the game.
/// </summary>
internal static class Pitch
{
    private const string Shared = "Triforge.Keybinds.v1";    // where the mods tell the Keybind Manager of their keys

    private static ModSettings s_settings;

    public static void Load(ModContext context)
    {
        s_settings = context.Settings;
        var all = AppDomain.CurrentDomain.GetData(Shared) as IList<IDictionary<string, object>>;
        if (all == null) AppDomain.CurrentDomain.SetData(Shared, all = new List<IDictionary<string, object>>());
        lock (all)
        {
            all.Add(Line(context.Mod, Buttons.L, "Flute: lower the note"));
            all.Add(Line(context.Mod, Buttons.R, "Flute: raise the note"));
        }
    }

    /// <summary>The game's buttons held now, for the flute: L and R are the player's own choice too.</summary>
    public static Buttons Held
    {
        get
        {
            var held = Game.Controls.Held;
            var bends = Buttons.None;
            foreach (var bend in new[] { Buttons.L, Buttons.R })
                foreach (bool keyboard in new[] { true, false })
                {
                    if (Chosen(bend, keyboard) is not { } input || !Game.Controls.IsHeld(input)) continue;
                    bends |= bend;
                    foreach (var button in Game.Controls.All)    // here it only bends, whatever it is in the game
                        if (input.Equals(Usual(button, keyboard))) held &= ~button;
                }
            return held | bends;
        }
    }

    /// <summary>What lowers (L) or raises (R) a note, as the player reads it.</summary>
    public static string Name(Buttons bend) =>
        Game.Controls.ByTouch ? bend.ToString() : Chosen(bend, Keys.ByKeyboard)?.Name ?? Keys.Name(bend);

    /// <summary>The same at a note's corner: the player's own choice if it is short enough and no note's letter, else the console's L or R, which do it too.</summary>
    public static string Mark(Buttons bend) =>
        !Game.Controls.ByTouch && Chosen(bend, Keys.ByKeyboard)?.Name is { Length: <= 2 } own and not ("A" or "B" or "X" or "Y") ? own : bend.ToString();

    private static ControlInput Usual(Buttons button, bool keyboard) => keyboard ? Game.Controls.Keyboard(button) : Game.Controls.Controller(button);

    // null: no choice of the player's
    private static ControlInput Chosen(Buttons bend, bool keyboard) => Input(s_settings.Get(At(bend, keyboard), ""), keyboard);

    private static string At(Buttons bend, bool keyboard) => $"{(keyboard ? "key" : "pad")}.{(bend == Buttons.L ? "lower" : "raise")}";

    private static ControlInput Input(string word, bool keyboard) =>
        string.IsNullOrEmpty(word) ? null : keyboard ? Enum.TryParse(word, out Key key) ? ControlInput.OfKey(key) : null : ControlInput.OfController(word);

    private static string Word(ControlInput input) => input == null ? "" : input.IsKeyboard ? input.Key.ToString() : input.ControllerName;

    // As ModKey.cs tells of a key; a side with no choice shows L's or R's own input, and clearing it goes back to that.
    private static Dictionary<string, object> Line(Mod mod, Buttons bend, string name)
    {
        Func<string> Get(bool keyboard) => () => Word(Chosen(bend, keyboard) ?? Usual(bend, keyboard));
        Action<string> Set(bool keyboard) => word => s_settings.Set(At(bend, keyboard), Input(word, keyboard) is { } input && !input.Equals(Usual(bend, keyboard)) ? word : "");
        return new()
        {
            ["mod"] = mod.Id, ["id"] = bend == Buttons.L ? "lower" : "raise", ["name"] = name, ["scope"] = mod.Id, ["mouse"] = false,
            ["getKey"] = Get(true), ["setKey"] = Set(true), ["getPad"] = Get(false), ["setPad"] = Set(false),
        };
    }
}
