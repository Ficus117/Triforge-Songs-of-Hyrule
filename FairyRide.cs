using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace SongsOfHyrule;

/// <summary>
/// Fairy's Motif at work: the map of the world opens to choose a fountain on, as the bird's does; then fairies wind up around
/// Link, the picture goes dark, and it comes back with him beside the fountain's pond. The song takes its magic only once
/// the fountain is chosen.
/// </summary>
internal sealed class FairyRide
{
    private enum Step { None, MapOpens, Choosing, MapCloses, Rising, Entering, Arriving }

    private const int MapModule = 14, WorldMap = 7;                    // the game's module of the menus, and its part for X's map
    private const int MapPlays = 5, MapLeaves = 6;                     // the map's own steps: the player's, and its way out
    private const int Rise = 72, Between = 9, Fairies = 9;             // the frames a fairy takes to the top, those between two of them, how many
    private const int FadeOut = 40, Dark = 12, FadeIn = 40, Unwind = 64;    // frames
    private const int Leaves = Between * (Fairies - 1) + Rise;         // the last fairy is at the top: all is dark
    private const int Settles = 10;                                    // the whole world's map is on the screen
    private const int TooLong = 600;                                   // something else took the game: the ride is over

    private Step _step;
    private int _time, _shown;
    private bool _wholeAsked;
    private Fountains.Fountain _to;
    private Func<bool, IEnumerable<MapMark>> _marks;    // the map's own, put away while a fountain is chosen
    private float _dark;

    /// <summary>The song was played: the map opens.</summary>
    public void Start()
    {
        var m = Game.Memory;
        _marks = Game.World.Map.MarksNow;
        Game.World.Map.MarksNow = _ => Array.Empty<MapMark>();
        Game.Actors.AreHeld = true;
        _wholeAsked = false;
        m.overworld_map_state = 0;
        m.submodule_index = WorldMap;
        m.saved_module_for_menu = m.main_module_index;
        m.main_module_index = MapModule;
        Go(Step.MapOpens);
    }

    /// <summary>The buttons, before each frame of the game: Link stands still, and the map shows the whole world.</summary>
    public void Read(InputArgs input)
    {
        if (_step == Step.None) return;
        input.Held = 0;
        if (_step != Step.MapOpens || _wholeAsked || Game.Memory.overworld_map_state != MapPlays || (Game.Memory.overworld_map_flags & 0x7f) == 0) return;
        input.Held = Buttons.L;
        _wholeAsked = true;
    }

    /// <summary>A frame of the game later.</summary>
    public void Update()
    {
        if (_step == Step.None) return;
        _time++;
        bool playing = Game.World.IsPlaying;
        switch (_step)
        {
            case Step.MapOpens:
                if (Game.Memory.overworld_map_state != MapPlays || Game.Memory.overworld_map_flags != 0 || Game.World.Map.Presence < 0.99f) _shown = 0;
                else if (++_shown >= Settles)
                {
                    Go(Step.Choosing);
                    new FountainScreen(Fountains.Here(), Chosen).Start();
                }
                break;
            case Step.MapCloses:
                if (!playing) break;
                if (_to == null) { Forget(); return; }
                Game.Sound.PlayEffect(SoundEffect.Fairy);
                Go(Step.Rising);
                break;
            case Step.Rising:
                if (!playing) { Forget(); return; }
                Game.Link.Facing = Facing.Down;
                _dark = Math.Clamp((_time - (Leaves - FadeOut)) / (float)FadeOut, 0, 1);
                Draw(Leaves);
                if (_time < Leaves) break;
                Go(Step.Entering);
                Fountains.Enter(_to);
                break;
            case Step.Entering:
                if (!playing || !Game.World.IsIndoors) break;
                if (_time <= Dark) break;
                Fountains.Arrived(_to);
                Go(Step.Arriving);
                break;
            case Step.Arriving:
                _dark = 1 - Math.Clamp((_time - Dark) / (float)FadeIn, 0, 1);
                Unwinding();
                if (_time >= Dark + Unwind) Forget();
                return;
        }
        if (_time > TooLong && _step != Step.Choosing) Forget();
    }

    /// <summary>The dark, over all of the game's picture, as in the game's own fades (Hud.AddUnder needs the HD shaders, which can be off).</summary>
    public void DrawDark(UiPainter p)
    {
        if (_dark > 0) p.Fill(p.GameView, Color.Black * _dark);
    }

    /// <summary>The ride is over, or the game was left or loaded again.</summary>
    public void Forget()
    {
        if (_step == Step.None) return;
        PutMarksBack();
        Game.Actors.AreHeld = false;
        _dark = 0;
        _to = null;
        _step = Step.None;
    }

    private void Go(Step step)
    {
        _step = step;
        _time = 0;
    }

    // The fountain chosen, or null: the map closes.
    private void Chosen(Fountains.Fountain to)
    {
        if (_step != Step.Choosing) return;
        _to = to;
        if (to != null) Game.Link.Magic -= Songs.Fairy.MagicNow;
        PutMarksBack();
        Game.Memory.overworld_map_state = MapLeaves;
        Go(Step.MapCloses);
    }

    private void PutMarksBack()
    {
        if (_step is Step.MapOpens or Step.Choosing) Game.World.Map.MarksNow = _marks;
        _marks = null;
    }

    // ---- the fairies

    private const int Feet = 20, Height = 54, Narrow = 15, Wide = 24;    // pixels

    // One after the other from his feet up, the way around him wider as they rise.
    private void Draw(int until)
    {
        for (int i = 0; i < Fairies; i++)
        {
            double up = (_time - i * Between) / (double)Rise;
            if (up is < 0 or > 1 || _time > until) continue;
            DrawFairy(i, up * 1.75 + i * 0.382, Narrow + (Wide - Narrow) * up, up * Height);
        }
    }

    // Beside the pond they fly apart, up and away.
    private void Unwinding()
    {
        double way = Math.Clamp((_time - Dark) / (double)Unwind, 0, 1);
        for (int i = 0; i < Fairies; i++)
        {
            double angle = way * 0.9 + i / (double)Fairies;
            DrawFairy(i, angle, Wide + 130 * way * way, Height * 0.4 + 60 * way);
        }
    }

    private void DrawFairy(int i, double turns, double radius, double up)
    {
        var frame = Game.Sprites[SpriteId.Fairy].Pictures.Frame((_time + i * 3) / 4 & 1);
        if (frame == null) return;
        double angle = turns * 2 * Math.PI, deep = Math.Sin(angle);
        int x = Game.Link.X + 8 + (int)Math.Round(Math.Cos(angle) * radius) - frame.Width / 2;
        int y = Game.Link.Y - Game.Link.Z + Feet + (int)Math.Round(deep * radius * 0.35 - up) - frame.Height / 2;
        int priority = Math.Max(2, Game.Memory.oam_priority_value >> 12 & 3);
        bool left = Math.Sin(angle) > 0;    // the way it flies: in front of him to the left
        if (deep >= 0) Game.Graphics.DrawWorldInFront(frame.Image, 0, x, y, priority, left);
        else Game.Graphics.DrawWorld(frame.Image, 0, x, y, priority, left);
    }
}
