using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;
using Buttons = Triforge.Api.Buttons;

namespace SongsOfHyrule;

/// <summary>
/// The fountains Link has found, on the game's map of the world: the directions go from one to the next, as on the bird's map.
/// <paramref name="closed"/> gets the one chosen, or null.
/// </summary>
internal sealed class FountainScreen(IReadOnlyList<Fountains.Fountain> fountains, Action<Fountains.Fountain> closed) : ModHdScreen
{
    private const Buttons Choose = Buttons.A | Buttons.Y, Leave = Buttons.B | Buttons.X | Buttons.Start | Buttons.Select;
    private const Buttons Back = Buttons.Left | Buttons.Up, On = Buttons.Right | Buttons.Down;

    private static readonly Color s_pond = new(30, 52, 120);    // behind the fairy

    private int _at = Fountains.ClosestOf(fountains);
    private Buttons _before = (Buttons)~0;    // (what is held from before chooses nothing)
    private Fountains.Fountain _chosen;
    private Vector2?[] _places = Array.Empty<Vector2?>();    // in the window, as last drawn
    private float _reach;

    public override bool ShowsGame => true;
    public override bool DimsGame => false;
    public override bool KeepsSound => true;
    public override bool KeepsGameButtons => true;

    public void Start() => Game.Ui.Screens.Open(this);

    public override void OnClose() => closed(_chosen);

    public override void Update(UiInput input)
    {
        var held = Game.Controls.Held;
        var pressed = held & ~_before;
        _before = held;
        Keys.Follow(input, held);
        int step = ((pressed & On) != 0 ? 1 : 0) - ((pressed & Back) != 0 ? 1 : 0);
        if (step != 0) Move((_at + step + fountains.Count) % fountains.Count);
        bool choose = (pressed & Choose) != 0;
        if (input.Click)
        {
            int touched = Array.FindIndex(_places, p => p is { } at && Vector2.Distance(at, input.Mouse.ToVector2()) <= _reach);
            if (touched >= 0 && touched == _at) choose = true;
            else if (touched >= 0) Move(touched);
        }
        if (choose) _chosen = fountains[_at];
        if (choose || (pressed & Leave) != 0 || input.Back && pressed == 0) Close();
    }

    private void Move(int to)
    {
        if (to != _at) Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        _at = to;
    }

    public override void Draw(UiPainter p)
    {
        var map = Game.World.Map;
        float s = Math.Min(p.S, p.GameView.Width / (Game.Controls.ByTouch && p.Height > p.Width ? 440f : 620f));    // (larger letters on a phone held upright)
        float m = p.GameView.Height / 448f;    // the marks are as big on any screen as the map's own
        _reach = Math.Max(16 * m, p.FingerHeight / 2);
        _places = fountains.Select(f => map.PointOn(p, f.X, f.Y)).ToArray();
        for (int i = 0; i < _places.Length; i++)
            if (i != _at && _places[i] is { } at)
            {
                p.Disc(at, 7 * m, UiTheme.Panel);
                p.Disc(at, 5.2f * m, UiTheme.Gold);
            }
        if (_places[_at] is { } here)
        {
            float beat = 1 + 0.06f * MathF.Sin((float)Age * 6);
            p.Disc(here, 17.5f * m * beat, UiTheme.Panel);
            p.Disc(here, 16 * m * beat, UiTheme.Gold);
            p.Disc(here, 13.5f * m * beat, s_pond);
            if (Game.Sprites[SpriteId.Fairy].Pictures.Frame((int)(Age * 8) & 1)?.Image is { } fairy)
            {
                int high = (int)(22 * m), wide = high * fairy.Width / fairy.Height;
                p.Pixels(fairy.Width, fairy.Height, fairy.GetPixels(), new Rectangle((int)here.X - wide / 2, (int)here.Y - high / 2, wide, high));
            }
        }

        float zoom = s / p.S;
        var view = p.GameView;
        const string title = "Which fairy fountain?";
        int width = (int)(p.Measure(title, UiTextSize.Normal).X * zoom + 48 * s), height = (int)(46 * s);
        var box = new Rectangle(view.Center.X - width / 2, view.Y + (int)(14 * s), width, height);
        p.Panel(box);
        p.TextCentered(title, box.Center.X, box.Y + 8 * s, UiTheme.Gold, UiTextSize.Normal, zoom);

        var hints = fountains.Count > 1
            ? new[] { ("< >", "Another one"), (Keys.Name(Buttons.A), "Go"), (Keys.Name(Buttons.B), "Stay here") }
            : new[] { (Keys.Name(Buttons.A), "Go"), (Keys.Name(Buttons.B), "Stay here") };
        int wideHints = (int)(Keys.Width(p, zoom, hints) + 48 * s);
        var foot = new Rectangle(view.Center.X - wideHints / 2, view.Bottom - (int)(54 * s), wideHints, (int)(40 * s));
        p.Panel(foot);
        Keys.Draw(p, foot.Center.X, foot.Y + 9 * s, zoom, hints);
    }
}
