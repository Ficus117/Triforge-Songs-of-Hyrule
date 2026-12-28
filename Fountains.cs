using Triforge.Api;

namespace SongsOfHyrule;

/// <summary>
/// The fairy fountains Link has found, and the way there: he has found one once he has seen its fairies, not at its door. The game keeps the place outside a cave's door while he is in it;
/// that is kept for each fountain, in the game file: from it he sees them on the map, and with it he comes out of the fountain's own
/// door after the song took him in.
/// </summary>
internal sealed class Fountains
{
    private const int OutsideAt = 0xC140, OutsideSize = 0x32;    // the place outside the door, in the game's memory
    private const int AreaAt = 0, YAt = 8, XAt = 10;             // its area, and where Link stands there
    private const int DarkWorld = 0x40, FirstSpecialArea = 0x80;
    private const string Key = "Fountains";

    // the caves where fairies fly about or a big one heals (many doors share one)
    private static readonly EntranceId[] s_caves =
        { EntranceId.FairyCave1, EntranceId.FairyCave2, EntranceId.FairyCave3, EntranceId.FairyCave4, EntranceId.FairyCave5 };

    // where Link stands beside the pond of each: a tile of its room, and half a tile to the right
    private static readonly (int X, int Y, Facing Pond)[] s_ponds =
        { (7, 25, Facing.Up), (23, 12, Facing.Up), (8, 8, Facing.Left), (23, 25, Facing.Up), (7, 25, Facing.Up) };
    private const int HalfTile = 8;

    /// <summary>A fountain Link has found: its door in the game's table, its cave, and the place outside.</summary>
    internal sealed record Fountain(int Door, EntranceId Cave, byte[] Outside)
    {
        internal bool IsDark => (Word(AreaAt) & DarkWorld) != 0;
        internal int X => Word(XAt);
        internal int Y => Word(YAt);

        private int Word(int at) => Outside[at] | Outside[at + 1] << 8;
    }

    private const int SpritesAt = 0x27;    // the graphics of the area's sprites: other ones as the story goes on

    // one in each world, near the southern shore, with the place outside as the game keeps it: they are known without going there
    private static readonly (int Door, string Outside)[] s_told =
    {
        (93, "2E001600000AAA0C460A280D2E0016006D0A2F0D000A1E0B000C000D2009000C000B000E002020230000000000000600FAFF"),
        (108, "6E001600000AAA0C460A280D6E0016006D0A2F0D000A1E0B000C000D2009000C000B000E002130180000000000000600FAFF"),
    };

    private int? _door;         // the fountain's door just taken

    /// <summary>Why the song can't take Link anywhere now, or null.</summary>
    public static string WhyNot() =>
        Game.World.IsIndoors ? "The fairies only hear you outdoors"
        : Game.World.ModWorld != null || (int)Game.World.OverworldArea >= FirstSpecialArea ? "The fairies can't hear you here"
        : !InThisWorld().Any() ? $"You know no fairy fountain in {(IsDark ? "the Dark World" : "the Light World")} yet"
        : null;

    /// <summary>Link knows a fountain in each world, as the secret song tells him.</summary>
    public static void Tell()
    {
        var known = Known();
        known.AddRange(s_told.Where(t => known.All(f => f.Door != t.Door))
            .Select(t => new Fountain(t.Door, Game.World.Entrances.DoorEntrance(t.Door), Convert.FromHexString(t.Outside))).ToArray());
        Songs.File.Set(Key, known);
    }

    /// <summary>The fountains Link can be taken to from here, from west to east.</summary>
    public static IReadOnlyList<Fountain> Here() => InThisWorld().OrderBy(f => f.X).ThenBy(f => f.Y).ToList();

    /// <summary>The one of these that is closest to Link.</summary>
    public static int ClosestOf(IReadOnlyList<Fountain> fountains) =>
        Enumerable.Range(0, fountains.Count).MinBy(i => Math.Pow(fountains[i].X - Game.Link.X, 2) + Math.Pow(fountains[i].Y - Game.Link.Y, 2));

    /// <summary>Takes Link into this fountain's cave, beside its pond.</summary>
    public static void Enter(Fountain fountain)
    {
        var (x, y, _) = s_ponds[Array.IndexOf(s_caves, fountain.Cave)];
        Game.World.Rooms.Enter(Game.World.Entrances[fountain.Cave].Room, x, y);
    }

    /// <summary>He is there: he looks at the pond, and the fountain's own door leads out.</summary>
    public static void Arrived(Fountain fountain)
    {
        var m = Game.Memory;
        fountain.Outside.CopyTo(m.g_ram, OutsideAt);
        m.g_ram[OutsideAt + SpritesAt] = m.Get_overworld_sprite_gfx(fountain.Outside[AreaAt]);
        Game.Link.X += HalfTile;
        Game.Link.Facing = s_ponds[Array.IndexOf(s_caves, fountain.Cave)].Pond;
    }

    /// <summary>Link went in through a door.</summary>
    public void Entered(DoorArgs door)
    {
        _door = Array.IndexOf(s_caves, Game.World.Entrances.DoorEntrance(door.Door)) >= 0 && Game.World.ModWorld == null ? door.Door : null;
    }

    /// <summary>A frame of the game later.</summary>
    public void Update()
    {
        if (!Game.World.IsPlaying) return;
        if (!Game.World.IsIndoors)
        {
            _door = null;
            return;
        }
        if (_door is not int door || !SeesFairies) return;
        _door = null;
        var known = Known().Where(f => f.Door != door).ToList();
        known.Add(new Fountain(door, Game.World.Entrances.DoorEntrance(door), Game.Memory.g_ram[OutsideAt..(OutsideAt + OutsideSize)]));
        Songs.File.Set(Key, known);
    }

    public void Forget() => _door = null;

    private static bool IsDark => ((int)Game.World.OverworldArea & DarkWorld) != 0;

    // one is in the same quarter of the room, which is a screen
    private static bool SeesFairies => Game.Actors.Sprites.Any(a => a.Type is SpriteType { Id: SpriteId.Fairy or SpriteId.BigFairy }
        && a.X >> 8 == Game.Link.X >> 8 && a.Y >> 8 == Game.Link.Y >> 8);

    private static List<Fountain> Known() => Songs.File.Get<List<Fountain>>(Key) ?? new();

    private static IEnumerable<Fountain> InThisWorld() => Known().Where(f => f.IsDark == IsDark);
}
