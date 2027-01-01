using Triforge.Api;

namespace SongsOfHyrule;

/// <summary>
/// Link plays a song: he turns to the player, raises an ocarina and plays it while the song sounds, a note rising from it on each
/// beat; then the song does its work. He stands still meanwhile, the enemies too, and nothing hurts him. Start skips it.
/// The pictures of the ocarina and the notes, and how they move, are by Beardmo (CREDITS.txt).
/// </summary>
internal sealed class Performance(FluteSound sound)
{
    // frames
    private const int Raises = 8, Raised = 16;       // the ocarina shows, and is at his lips: the song begins
    private const int Lowering = 8, After = 6;       // on its way down, and before he moves again
    private const int TuneOfGame = 128, BeatOfGame = 26;    // the game's own flute, for the bird
    private const int Rewinds = 3;                   // time turned back is shown so many times as fast as it was played

    private Song _song;
    private Action _done;
    private int _age, _lowers, _beat, _backFrom;
    private bool _skip, _musicWasOff;

    /// <summary>He is playing: the songs at work wait, and it is no time played for Hyrule's Refrain.</summary>
    public bool IsRunning => _song != null;

    /// <summary>He begins; <paramref name="done"/>: the song has been played, or was skipped.</summary>
    public void Start(Song song, Action done)
    {
        Forget();
        (_song, _done) = (song, done);
        bool own = song.Passage > 0;
        _lowers = Raised + (own ? (int)(song.Passage * 60) : TuneOfGame);
        _beat = own ? song.Beat : BeatOfGame;
        _musicWasOff = Game.Sound.MusicOff;
        if (own) Game.Sound.MusicOff = true;
        Game.Actors.AreHeld = true;
    }

    /// <summary>The buttons, before each frame of the game: none is for the game.</summary>
    public void Read(InputArgs input)
    {
        if (_song == null) return;
        _skip |= _age > 0 && (input.Pressed & Buttons.Start) != 0;
        input.Held = 0;
    }

    /// <summary>Nothing hurts him: the player could not help it.</summary>
    public void Hurting(DamageArgs hit)
    {
        if (_song != null) hit.Cancel = true;
    }

    /// <summary>A frame of the game later.</summary>
    public void Update()
    {
        _backFrom = 0;
        if (_song == null) return;
        // the floor gave way under him, or the bird has him
        if (!Game.World.IsPlaying || Game.Memory.link_player_handler_state != 0 || _song.Passage == 0 && Game.Memory.link_visibility_status != 0) { Stop(); return; }
        Game.Link.Facing = Facing.Down;
        if (_age == Raised && _song.Passage > 0) sound.PlayPassage(_song);
        if (_skip || _song.Passage == 0 && BirdIsNear)
        {
            sound.StopPassage();
            _skip = false;
            _lowers = Math.Min(_lowers, _age);
        }
        Draw(_age);
        if (++_age < _lowers + Lowering + After) return;
        var (song, done) = (_song, _done);
        int age = _age;
        End();
        if (song == Songs.Refrain) _backFrom = age;
        done?.Invoke();
    }

    /// <summary>Time turns back, and first he plays his song backwards.</summary>
    public void DrawBack()
    {
        _backFrom -= Rewinds;
        if (_backFrom > 0) Draw(_backFrom);
    }

    /// <summary>The game was left or loaded again.</summary>
    public void Forget()
    {
        _backFrom = 0;
        if (_song != null) Stop();
    }

    // He can't go on: the song does nothing.
    private void Stop()
    {
        sound.StopPassage();
        End();
    }

    private void End()
    {
        Game.Sound.MusicOff = _musicWasOff;
        Game.Actors.AreHeld = false;
        (_song, _done) = (null, null);
        _age = 0;
        _skip = false;
    }

    private static bool BirdIsNear =>
        Game.Actors.Ancillas.Any(a => a.Id == AncillaId.Duck && Math.Abs(a.X - Game.Link.X) < 40);

    // ---- the pictures

    private const int Canvas = 64, Half = Canvas / 2;
    private const int NoteLasts = 58;

    private static readonly string[] s_ocarina =
    {
        "...KKKK...",
        "HKKLBBBKKH",
        "HKLBKBKBKH",
        "HHKBBBBKHH",
        "..KKKKKK..",
    };
    private static readonly string[] s_note =
    {
        "..KKK..",
        "..KNKK.",
        "..KNNK.",
        "..KNKNK",
        ".KKN.K.",
        "KNNN...",
        "KNNN...",
        ".KK....",
    };
    private static readonly string[] s_twoNotes =
    {
        ".KKKKKK",
        ".KNNNNK",
        ".KN..NK",
        ".KN..NK",
        "KKNKKNK",
        "NNNKNNK",
        "NNNKNNK",
        "KKK.KK.",
    };

    // 0xAABBGGRR
    private static uint ColorOf(char c) => c switch
    {
        'K' => 0xFF1E0F16,    // the outline
        'B' => 0xFFD87038,    // the ocarina
        'L' => 0xFFF7C68E,    // its gleam
        'H' => 0xFF77A8EF,    // his hands
        _ => 0xFFFFFFFF,      // a note
    };

    private static ModImage s_image;    // the ocarina never changes: made once

    private void Draw(int age)
    {
        int x = Game.Link.X, y = Game.Link.Y - Game.Link.Z, foot = Game.Link.Y + 27;    // in front of him, behind what stands below him
        int priority = Math.Max(2, Game.Memory.oam_priority_value >> 12 & 3);
        if (age >= Raises && age < _lowers + Lowering)
        {
            bool playing = age >= Raised && age < _lowers;
            int low = !playing ? 2 : (age - Raised) / _beat % 2;    // on its way up or down; then it sways with the beat
            s_image ??= Made(px => Put(px, s_ocarina, 0, 0, 0));
            Game.Graphics.DrawWorldStanding(s_image, 0, x + 3 - Half, y + 12 + low - Half, foot, priority);
        }
        DrawNotes(age, x + 8, y + 4, foot, priority);
    }

    // A note on each beat, right and left by turns, every third a double one: it rises, drifts aside and thins out.
    private void DrawNotes(int age, int x, int y, int foot, int priority)
    {
        uint[] px = null;
        for (int from = Raised, i = 0; from <= _lowers - 10; from += _beat, i++)
        {
            int old = age - from;
            if (old is < 0 or >= NoteLasts) continue;
            px ??= new uint[Canvas * Canvas];
            int side = i % 2 == 0 ? 1 : -1;
            float t = old / (float)NoteLasts;
            int left = (int)MathF.Round(side * (14 + 8 * t) + 2 * MathF.Sin(old * 0.14f + i)) - 3;
            int top = (int)MathF.Round(2 - 26 * t) - 4;
            Put(px, i % 3 == 1 ? s_twoNotes : s_note, left, top, t);
        }
        if (px != null) Game.Graphics.DrawWorldStanding(new ModImage(Canvas, Canvas, px), 0, x - Half, y - Half, foot + 13, priority);
    }

    private static ModImage Made(Action<uint[]> draw)
    {
        var px = new uint[Canvas * Canvas];
        draw(px);
        return new ModImage(Canvas, Canvas, px);
    }

    // left, top: from the canvas' middle. Near its end (1) the picture loses pixels.
    private static void Put(uint[] px, string[] rows, int left, int top, float end)
    {
        for (int v = 0; v < rows.Length; v++)
            for (int u = 0; u < rows[v].Length; u++)
            {
                if (rows[v][u] == '.' || end >= 0.72f && (u + v & 1) != 0 || end >= 0.88f && (u & 1) != 0) continue;
                int x = left + u + Half, y = top + v + Half;
                if ((uint)x < Canvas && (uint)y < Canvas) px[y * Canvas + x] = ColorOf(rows[v][u]);
            }
    }
}
