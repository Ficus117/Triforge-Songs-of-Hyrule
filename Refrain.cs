using Triforge.Api;

namespace SongsOfHyrule;

/// <summary>
/// Hyrule's Refrain: the last ten seconds are undone, or those since Link came into the room (through a doorway inside a big
/// room too), and the player watches him walk back. Outdoors, the next area is no limit. Only the time played counts, not the
/// menus and texts. Time played again after the song can't be undone twice: the song never goes back beyond where it led.
/// </summary>
internal sealed class Refrain(FluteSound sound, SongEffects effects)
{
    private const int Second = 60, Longest = 10 * Second, Shortest = Second;
    private const int Kept = 2 * Longest;    // the frames kept, menus and texts among them
    private const int Between = 6;           // the engine goes to a moment up to this many frames short of the one asked

    // the game's modules
    private const int Dungeon = 0x07, Overworld = 0x09, SpecialOverworld = 0x0b, MenuOrText = 0x0e;
    private const int BirdMap = 0x0a;    // (of MenuOrText)

    // what a dungeon does when Link leaves a part of it: doorways, stairs, falling to the floor below, warps, the mirror
    private static readonly int[] s_ways = { 1, 2, 6, 7, 8, 14, 15, 16, 17, 18, 19, 21, 25 };
    // and outdoors: the mirror, both ways, and the whirlpools
    private static readonly int[] s_warps = { 35, 44, 46 };

    /// <summary>A frame of the game: Link walked around, he was free to act, and what the songs did to him.</summary>
    private readonly record struct Moment(bool Played, bool Free, SongEffects.State Effects);

    private readonly List<Moment> _past = new();    // since the last thing that can't be undone, the oldest first
    private (bool, int, object) _place;
    private SongEffects.State _back;                // the songs at work where the game goes back to
    private int _cost;

    /// <summary>Asks the engine to keep what the song needs.</summary>
    public static void Prepare() => Game.Replay.KeptForRewind = Math.Max(Game.Replay.KeptForRewind, Kept);

    /// <summary>A frame of the game later.</summary>
    /// <param name="waits">Link plays a song: no time played.</param>
    public void Update(bool waits)
    {
        var m = Game.Memory;
        var place = (Game.World.IsIndoors, Game.World.IsIndoors ? m.dungeon_room_index : 0, (object)Game.World.ModWorld);
        if (place != _place || LeavesPlace || Forbidden)
        {
            _place = place;
            _past.Clear();
            return;
        }
        if (_past.Count == Kept) _past.RemoveAt(0);
        bool played = !waits && Game.World.IsPlaying && !Game.Cutscenes.IsRunning;
        _past.Add(new Moment(played, played && m.link_player_handler_state == 0 && m.link_auxiliary_state == 0, effects.Now()));
    }

    /// <summary>Why time can't be turned back now, or null.</summary>
    public string WhyNot() => Forbidden || Game.Replay.CanRewind == 0 ? "Time won't turn back here" : Frames == 0 ? "Too little time has passed" : null;

    /// <summary>Goes back; the song's magic is taken once there (the magic goes back too). False: it can't.</summary>
    public bool Go(int cost)
    {
        int frames = Game.Replay.Rewind(Frames);
        if (frames == 0) return false;
        _back = _past[_past.Count - 1 - frames].Effects;
        _cost = cost;
        sound.PlayTimeBack();
        return true;
    }

    /// <summary>The game is back, and the player has it.</summary>
    public void Arrived()
    {
        sound.StopPassage();
        effects.Restore(_back);
        Game.Link.Magic = Math.Max(0, Game.Link.Magic - _cost);
        _cost = 0;
        _past.Clear();
    }

    /// <summary>Nothing before now can be undone: a song was learned, or another game was loaded.</summary>
    public void Forget() => _past.Clear();

    // How far to go back: every moment the engine may choose there finds Link free to act.
    private int Frames
    {
        get
        {
            int played = 0, free = 0, best = 0;
            for (int back = 1; back < _past.Count && played < Longest; back++)
            {
                var moment = _past[^(back + 1)];
                if (moment.Played) played++;
                free = moment.Free ? free + 1 : 0;
                if (free >= Between && played >= Shortest) best = back;
            }
            return Math.Min(best, Game.Replay.CanRewind);
        }
    }

    private static bool LeavesPlace
    {
        get
        {
            int step = Game.Memory.submodule_index;
            return (int)Game.World.Module switch
            {
                Dungeon => Array.IndexOf(s_ways, step) >= 0,
                Overworld or SpecialOverworld => Array.IndexOf(s_warps, step) >= 0,
                MenuOrText => step == BirdMap,
                _ => true,
            };
        }
    }

    // The games played for rupees, and Kakariko's race.
    private static bool Forbidden =>
        Game.Memory.is_archer_or_shovel_game != 0
        || Game.World.Room is RoomId.ChestGame1 or RoomId.ChestGame2 or RoomId.OutcastsChestGameAndHouse or RoomId.ArcheryGame
        || Game.World is { IsIndoors: false, ModWorld: null, OverworldArea: AreaId.KakarikoRace or AreaId.DiggingGame };
}
