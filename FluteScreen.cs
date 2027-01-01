using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Api;
using Triforge.Presentation.Ui;
using Buttons = Triforge.Api.Buttons;

namespace SongsOfHyrule;

/// <summary>
/// The flute in play, over the game, which waits: the eight buttons are its notes. The last six notes of a known song end it,
/// and <paramref name="closed"/> then gets the song, for Link to play (null: the player put the flute away). With a
/// <paramref name="lesson"/> it shows that song and plays its passage instead, as its teacher does.
/// </summary>
internal sealed class FluteScreen(FluteSound sound, Action<Song> closed, Song lesson = null) : ModHdScreen
{
    private const int Shown = 10;            // notes on the staff
    private const float Thumbs = 0.98f;      // a phone's cross and four buttons, both together, in heights of the screen (their usual size)
    private const float ButtonsUpright = 0.78f;    // a phone held upright: how high its buttons are at the foot, in widths of the screen
    private const double AfterSong = 1.1;    // seconds the song's name stays before it begins
    private const double AfterObstacle = 2.2;    // and the words that say why it doesn't
    private const double Together = 0.15;    // L or R this long after the note still bends it: two fingers are never quite at once
    private const double BeforeAnswer = 0.6;    // the notes still being played answer nothing
    private const double BeforePassage = 0.6, AfterPassage = 0.4;

    private readonly List<Played> _notes = new();
    private Buttons _before = (Buttons)~0, _sounding;    // (what opened the screen is no note)
    private Song _song;
    private string _obstacle;    // why the song does nothing
    private double _last, _playedAt, _songAt;
    private bool _passage, _book, _musicWasOff, _agreed;

    public override bool ShowsGame => true;
    public override bool DimsGame => false;
    public override bool KeepsSound => true;    // the notes are heard; the game's music rests

    public override bool KeepsGameButtons => true;    // on a phone: played with the buttons as the player has them

    public void Start()
    {
        _musicWasOff = Game.Sound.MusicOff;
        Game.Sound.MusicOff = true;
        if (lesson != null)
        {
            _notes.AddRange(lesson.Notes);
            _song = lesson;
        }
        Game.Ui.Screens.Open(this);
    }

    public override void OnClose()
    {
        sound.Stop();
        Game.Sound.MusicOff = _musicWasOff;
        closed(_song);
    }

    public override void Update(UiInput input)
    {
        double seconds = Age - _last;
        _last = Age;
        var held = Pitch.Held;
        var pressed = held & ~_before;
        _before = held;
        Keys.Follow(held);

        sound.Update(seconds, (held & _sounding) != 0);
        // Back with none of the game's buttons: Escape, or the menu's button of a touch screen (B is a note here)
        bool away = (pressed & Buttons.Start) != 0 || input.Back && pressed == 0;
        if (IsAsking) { Answer(pressed, away); return; }
        if (_song != null) { PlaySong(away); return; }
        if (away) { Close(); return; }
        if ((pressed & Buttons.Select) != 0) _book = !_book;

        foreach (var note in Note.All)
        {
            if ((pressed & note.Button) == 0) continue;
            _notes.Add(new Played(note, Bend(held)));
            _sounding = note.Button;
            _playedAt = Age;
            if (Sounds()) return;
        }
        if ((pressed & (Buttons.L | Buttons.R)) != 0 && (held & _sounding) != 0 && Age - _playedAt <= Together && _notes[^1].Bend != Bend(held))
        {
            _notes[^1] = _notes[^1] with { Bend = Bend(held) };
            Sounds();
        }
    }

    // The last note is heard; true when it ends a song.
    private bool Sounds()
    {
        sound.Play(_notes[^1]);
        _song = Songs.Heard(_notes);
        if (_song == null) return false;
        _book = false;
        _songAt = Age;
        _obstacle = _song.WhyNot;
        return true;
    }

    // The secret song does all at once what the teachers do one by one, and anybody may play it by chance: it asks first.
    private bool IsAsking => _song == Songs.Secret && !_agreed;

    private void Answer(Buttons pressed, bool away)
    {
        if (Age - _songAt < BeforeAnswer) return;
        if ((pressed & Buttons.A) != 0)
        {
            _agreed = true;
            _songAt = Age;
        }
        else if (away || (pressed & Buttons.B) != 0)
        {
            _song = null;
            _notes.Clear();
        }
    }

    // The song is there: its name, and then Link plays it, where it has a passage and he has the magic for it (Performance).
    // A teacher's is heard here, with its notes to look at.
    private void PlaySong(bool skip)
    {
        double since = Age - _songAt;
        if (!HasPassage)
        {
            if (skip || since >= (_obstacle == null ? AfterSong : AfterObstacle)) Close();
            return;
        }
        if (lesson == null)
        {
            if (skip || since >= BeforePassage) Close();
            return;
        }
        if (!_passage && since >= BeforePassage)
        {
            _passage = true;
            sound.PlayPassage(_song);
        }
        if (skip) sound.StopPassage();
        if (skip || since >= BeforePassage + _song.Passage + AfterPassage) Close();
    }

    private bool HasPassage => _song is { Passage: > 0 } && _obstacle == null;

    private static int Bend(Buttons held) => ((held & Buttons.R) != 0 ? 1 : 0) - ((held & Buttons.L) != 0 ? 1 : 0);

    public override void Draw(UiPainter p)
    {
        var (box, s) = Sheet(p);
        float zoom = s / p.S;    // of the letters
        int width = box.Width;
        if (_book)
        {
            // over the sheet; where the picture of a phone held upright is too low for it, under the sheet, down to the buttons
            var view = Picture(p);
            int gap = (int)(12 * s), top = view.Y + gap, high = box.Y - view.Y - 2 * gap;
            if (IsUpright(p) && high < Songs.Count * 40 * s)
                (top, high) = (box.Bottom + gap, (int)Math.Min(p.Height - ButtonsUpright * p.Width - box.Bottom - 2 * gap, Songs.Count * 72 * s));
            var book = new Rectangle(box.X, top, width, high);
            p.Panel(book);
            Drawing.Songbook(p, new Rectangle(book.X + (int)(24 * s), book.Y + (int)(8 * s), book.Width - (int)(48 * s), book.Height - (int)(16 * s)), s);
        }
        p.Panel(box);
        string title = _song == null ? "Flute" : IsAsking ? "Learn every song now, without the teachers?" : lesson != null ? $"You learned {(_song.Name.Contains("'s ") ? "" : "the ")}{_song.Name}!" : _obstacle ?? _song.Name;
        p.TextCentered(title, box.Center.X, box.Y + 8 * s, UiTheme.Gold, UiTextSize.Normal, zoom);
        DrawStaff(p, new Rectangle(box.X + (int)(30 * s), box.Y + (int)(58 * s), width - (int)(60 * s), (int)(96 * s)), s);
        DrawKeys(p, new Rectangle(box.X + (int)(30 * s), box.Y + (int)(216 * s), width - (int)(60 * s), 0), s);

        var hints = IsAsking ? new[] { (Keys.Name(Buttons.A), "Yes, all of them"), (Keys.Name(Buttons.B), "No") }
            : lesson != null ? new[] { (Keys.Name(Buttons.Start), "Skip") } : _song != null ? Array.Empty<(string, string)>()
            : new[]
            {
                (Keys.Name(Buttons.Start), "Put away"), (Keys.Name(Buttons.Select), _book ? "Close the songbook" : "Songbook"),
                ($"{Pitch.Name(Buttons.L)} / {Pitch.Name(Buttons.R)}", "Lower / raise"),
            };
        Keys.Draw(p, box.Center.X, box.Bottom - 32 * s, zoom, hints);
    }

    // The game's picture: all the window, but on a phone held upright.
    private static Rectangle Picture(UiPainter p) => IsUpright(p) ? p.GameView : new Rectangle(0, 0, p.Width, p.Height);

    private static bool IsUpright(UiPainter p) => Game.Controls.ByTouch && p.Height > p.Width;

    // Where the music sheet is, and its scale: at the foot of the game's picture; on a phone, between the cross and the buttons.
    private static (Rectangle Box, float Scale) Sheet(UiPainter p)
    {
        const float wide = 860, high = 332, edge = 12;
        var view = Picture(p);
        float s = Math.Min(p.S, view.Width / (wide + 2 * edge));
        if (IsUpright(p)) s = view.Width / (wide + 2 * edge);
        else if (Game.Controls.ByTouch) s = Math.Min(p.S, Math.Max(view.Width - Thumbs * view.Height, view.Width * 0.5f) / wide);
        int width = (int)(wide * s), height = (int)(high * s);
        return (new Rectangle(view.X + (view.Width - width) / 2, (int)(view.Bottom - height - 14 * s), width, height), s);
    }

    // The notes played, on a staff as high as they sound.
    private void DrawStaff(UiPainter p, Rectangle area, float s)
    {
        float half = area.Height / 8f, gap = area.Width / (float)Shown, radius = Math.Min(16 * s, gap * 0.42f);
        for (int line = 0; line < 5; line++)
            p.Fill(new Rectangle(area.X, (int)(area.Bottom - line * 2 * half), area.Width, Math.Max(1, (int)(2 * s))), UiTheme.Faint);
        int first = Math.Max(0, _notes.Count - Shown), song = _song == null ? int.MaxValue : _notes.Count - Songs.Length;
        for (int i = first; i < _notes.Count; i++)
        {
            var at = new Vector2(area.X + gap * (i - first + 0.5f), area.Bottom + half - _notes[i].Note.Step * half);
            if (i >= song) p.Circle(at, radius * 1.35f, UiTheme.Gold);
            Drawing.Button(p, _notes[i], at, radius, _song != null && i < song ? 0.35f : 1, s);
        }
    }

    // The eight buttons and their notes, the one that sounds lit.
    private void DrawKeys(UiPainter p, Rectangle area, float s)
    {
        float gap = area.Width / (float)Note.All.Length, radius = 17 * s;
        for (int i = 0; i < Note.All.Length; i++)
        {
            var note = Note.All[i];
            float x = area.X + gap * (i + 0.5f);
            bool on = (_before & note.Button) != 0 && Age > 0.1;
            if (on) p.Circle(new Vector2(x, area.Y), radius * 1.25f, UiTheme.Gold);
            Drawing.Button(p, note.Button, new Vector2(x, area.Y), radius, scale: s);
            p.TextCentered(Label(note), x, area.Y + 22 * s, on ? UiTheme.Gold : UiTheme.Dim, UiTextSize.Small, s / p.S);
        }
    }

    // the note, and on a keyboard the key that plays it (an arrow key is the arrow drawn)
    private string Label(Note note)
    {
        string name = new Played(note, Bend(_before)).Name;    // (as L or R bends it now)
        return Keys.ByKeyboard && !Game.Controls.ByTouch && Keys.Name(note.Button) is var key && key != note.Button.ToString() ? $"{name}  ({key})" : name;
    }
}
