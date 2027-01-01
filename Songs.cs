using Triforge.Api;

namespace SongsOfHyrule;

/// <summary>
/// A button of the flute and its note: one octave of G major, the key of the game's own flute tune.
/// </summary>
/// <param name="Button">The button.</param>
/// <param name="Semitone">Its height above the low D.</param>
/// <param name="Step">Its place on the staff, from the low D up.</param>
internal sealed record Note(Buttons Button, int Semitone, int Step)
{
    public static readonly Note[] All =
    {
        new(Buttons.Down, 0, 0), new(Buttons.Left, 2, 1), new(Buttons.Right, 4, 2), new(Buttons.Up, 5, 3),
        new(Buttons.B, 7, 4), new(Buttons.Y, 9, 5), new(Buttons.A, 10, 6), new(Buttons.X, 12, 7),
    };

    public static Note Of(Buttons button) => Array.Find(All, n => n.Button == button);
}

/// <summary>A song: the six notes that call it, what it costs, and what the songbook says of it.</summary>
internal sealed class Song
{
    private const int FullMagic = 128;

    public string Name { get; init; }
    public string Effect { get; init; }
    public Played[] Notes { get; init; }

    /// <summary>Its name in the game file, once a teacher taught it (null: the bird's own song needs no teacher).</summary>
    public string Key { get; init; }

    /// <summary>The magic it takes, of a full bar of 128 and without the half magic (0: free).</summary>
    public int Magic { get; init; }

    /// <summary>How long its passage lasts, in seconds (Content/songs, tools/make_passages.py); 0: the game's own flute plays it.</summary>
    public double Passage { get; init; }

    /// <summary>The frames from one beat of its passage to the next.</summary>
    public int Beat { get; init; }

    /// <summary>It moves the sun: without a mod that makes time pass it is not in the game at all.</summary>
    public bool NeedsTime { get; init; }

    public bool IsInGame => !NeedsTime || PassingTime.IsHere;

    /// <summary>Link knows it: only then does it answer, and show in the songbook.</summary>
    public bool IsKnown => IsInGame && Flute.HasBird && (Key == null || IsLearned);

    /// <summary>What keeps it from working where Link is now, in words for the player (null: nothing).</summary>
    public Func<string> Obstacle { get; init; } = () => null;

    /// <summary>A teacher taught it, in this game file.</summary>
    public bool IsLearned => Songs.File.Get<bool>("Learned." + Key);

    public void Learn() => Songs.File.Set("Learned." + Key, true);

    /// <summary>The magic it takes now: half as much with the half magic.</summary>
    public int MagicNow => Magic >> Game.Link.MagicUse;

    /// <summary>Why it would do nothing if played now (null: it works).</summary>
    public string WhyNot => Obstacle() ?? (Game.Link.Magic < MagicNow ? "Not enough magic" : null);

    public string Cost => Magic == 0 ? "Free" : $"1/{FullMagic / MagicNow} magic";
}

internal static class Songs
{
    /// <summary>The notes in every song.</summary>
    public const int Length = 6;

    /// <summary>The songs in the game: the songbook keeps a line for each, so that nothing moves as they are learned.</summary>
    public static int Count => All.Count(s => s.IsInGame);

    public static readonly Song Flight = new()
    {
        Name = "Song of Flight",
        Effect = "Calls the bird",
        Notes = Of(Buttons.Down, Buttons.Up, Buttons.B, Buttons.X, Buttons.B, Buttons.Y),
    };

    public static readonly Song Healing = new()
    {
        Name = "Song of Healing",
        Effect = "Mends half your hearts",
        Key = "Healing",
        Magic = 64,
        Passage = 6.67,
        Beat = 50,
        Notes = Of(Buttons.A, Buttons.Y, Buttons.Up, Buttons.B, Buttons.Up, Buttons.Left),
    };

    public static readonly Song Fortitude = new()
    {
        Name = "Song of Fortitude",
        Effect = "Halves harm for 60 seconds",
        Key = "Fortitude",
        Magic = 64,
        Passage = 4.44,
        Beat = 33,
        Notes = Of(Buttons.Down, Buttons.Down, Buttons.Up, Buttons.Up, Buttons.B, Buttons.Y),
    };

    public static readonly Song Swiftfoot = new()
    {
        Name = "Swiftfoot Harmony",
        Effect = "Quick feet for 30 seconds",
        Key = "Swiftfoot",
        Magic = 16,
        Passage = 3.48,
        Beat = 26,
        Notes = Of(Buttons.Up, Buttons.B, Buttons.Up, Buttons.Y, Buttons.Up, Buttons.X),
    };

    public static readonly Song Fairy = new()
    {
        Name = "Fairy's Motif",
        Effect = "To a fairy fountain you choose",
        Key = "Fairy",
        Magic = 64,
        Passage = 5.22,
        Beat = 39,
        Obstacle = Fountains.WhyNot,
        Notes = Of(Buttons.X, Buttons.Y, Buttons.Up, Buttons.A, Buttons.B, Buttons.Right),
    };

    public static readonly Song Sun = new()
    {
        Name = "Song of the Sun",
        Effect = "On to morning",
        Key = "Sun",
        Magic = 16,
        Passage = 5.0,
        Beat = 38,
        NeedsTime = true,
        Obstacle = PassingTime.WhyNot,
        Notes = Of(Buttons.Down, Buttons.Right, Buttons.B, Buttons.Up, Buttons.Y, Buttons.X),
    };

    public static readonly Song Moon = new()
    {
        Name = "Song of the Moon",
        Effect = "On to evening",
        Key = "Moon",
        Magic = 16,
        Passage = 6.67,
        Beat = 50,
        NeedsTime = true,
        Obstacle = PassingTime.WhyNot,
        Notes = Of(Buttons.X, Buttons.Y, Buttons.B, Buttons.Right, Buttons.Left, Buttons.Down),
    };

    public static readonly Song Refrain = new()
    {
        Name = "Hyrule's Refrain",
        Effect = "Undoes the last 10 seconds",
        Key = "Time",    // (its first name was Song of Time: game files and Content/songs keep it)
        Magic = 32,
        Passage = 6.0,
        Beat = 45,
        Obstacle = () => Past.WhyNot(),
        Notes = Of(Buttons.B, Buttons.Down, Buttons.R | Buttons.Left, Buttons.B, Buttons.Down, Buttons.R | Buttons.Left),
    };

    public static readonly Song[] All = { Flight, Healing, Fortitude, Swiftfoot, Fairy, Sun, Moon, Refrain };

    /// <summary>In no songbook, and only the mod's banner shows it: it teaches all the others, once the player agrees.</summary>
    public static readonly Song Secret = new()
    {
        Name = "You learned every song!",
        Notes = Of(Buttons.Up, Buttons.Up, Buttons.Down, Buttons.Down, Buttons.Left, Buttons.Right),
    };

    /// <summary>Link learns every song (the Sun's and the Moon's too, for when a mod makes time pass).</summary>
    public static void LearnAll()
    {
        foreach (var song in All)
            if (song.Key != null) song.Learn();
    }

    /// <summary>The mod's part of the game file, where the songs learned are kept.</summary>
    public static ModFileData File { get; set; }

    /// <summary>What Hyrule's Refrain can undo.</summary>
    public static Refrain Past { get; set; }

    /// <summary>The known song these notes end with, or null. They count as they sound: F is E raised, or F# lowered.</summary>
    public static Song Heard(IReadOnlyList<Played> notes)
    {
        if (notes.Count < Length) return null;
        var last = notes.Skip(notes.Count - Length);
        return Array.Find(All.Append(Secret).ToArray(), s => s.IsKnown && s.Notes.Select(n => n.Pitch).SequenceEqual(last.Select(n => n.Pitch)));
    }

    // The notes of these buttons, one with R raised.
    private static Played[] Of(params Buttons[] buttons) =>
        Array.ConvertAll(buttons, b => new Played(Note.Of(b & ~Buttons.R), (b & Buttons.R) != 0 ? 1 : 0));
}

/// <summary>A note as it was played: lowered (-1), raised (1) or as it is (0).</summary>
internal readonly record struct Played(Note Note, int Bend)
{
    private static readonly string[] Names = { "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B", "C", "C#", "D", "D#" };

    /// <summary>Its place among the flute's fifteen sounds, from the lowered low D up.</summary>
    public int Pitch => Note.Semitone + Bend + 1;

    public string Name => Names[Pitch];
}
