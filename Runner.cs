using Triforge.Api;

namespace SongsOfHyrule;

/// <summary>
/// Kakariko's runner. Once Agahnim is beaten he has left the village, and runs around the lumberjacks' house. He is as fast as
/// Link's dash and turns back when Link comes the other way, so that he can't be run down: only under the Magic Cape does he
/// lose sight of Link. Touched then, he teaches the Swiftfoot Harmony, and stays to talk.
/// </summary>
internal sealed class Runner(Action<Song> learned)
{
    private const AreaId Home = AreaId.Lumberjacks;

    // his way around the house, a rectangle (his top left, in the area's pixels), measured clockwise from its top left
    private const int Left = 288, Top = 144, Right = 408, Bottom = 272;
    private const int Width = Right - Left, Height = Bottom - Top, Around = 2 * (Width + Height);
    private static readonly int[] kCorners = { 0, Width, Width + Height, 2 * Width + Height };

    // the bushes in that way, trodden flat (tiles of the area)
    private static readonly (int X, int Y)[] kBushes =
    {
        (22, 9), (23, 9), (18, 10), (18, 11), (18, 12), (18, 13), (18, 14), (18, 15), (26, 11), (26, 12), (26, 13),
    };

    private const float Speed = 4;
    private const int Sees = 96, TurnsBack = 112, FarEnough = 200, Touch = 18, LooksFor = 28;

    private Person _runner;
    private IDisposable _talk;
    private bool _trodden, _runs, _caught, _read;
    private int _way, _look;

    /// <summary>He has left Kakariko (the game puts him there until Agahnim is beaten), and Link has a flute to learn on.</summary>
    public static bool IsOut => Flute.IsFound && Game.Story.Progress >= StoryProgress.AgahnimBeaten;

    /// <summary>A frame of the game later.</summary>
    public void Update()
    {
        bool isOut = IsOut;
        if (isOut != _trodden) Tread(isOut);
        if (!isOut || Game.World.IsIndoors || Game.World.OverworldArea != Home || Game.World.ModWorld != null)
        {
            Forget();
            return;
        }
        if (!Game.World.IsPlaying || Game.Cutscenes.IsRunning)
        {
            _read |= _caught;
            return;
        }
        if (_runner is not { Exists: true } && !Appear()) return;
        if (_caught)
        {
            if (!_read) return;
            _caught = _read = false;
            Settle();
            learned(Songs.Swiftfoot);
        }
        else if (!Songs.Swiftfoot.IsLearned)
        {
            if (Game.Link.IsCapeOn) LookAround(); else KeepAway();
        }
    }

    /// <summary>Link is elsewhere, or another game was loaded: he is found again when Link comes back.</summary>
    public void Forget()
    {
        _talk?.Dispose();
        (_talk, _runner) = (null, null);
        _runs = _caught = _read = false;
    }

    private static void Swap(bool trodden, int x, int y)
    {
        if (trodden) Game.World.Overworld.SetTile(Home, x, y, OverworldTile.Grass);
        else Game.World.Overworld.ResetTile(Home, x, y);
    }

    private void Tread(bool trodden)
    {
        _trodden = trodden;
        foreach (var (x, y) in kBushes) Swap(trodden, x, y);
    }

    private bool Appear()
    {
        Forget();
        // (a game loaded again brings him back by itself)
        _runner = Game.Actors.People.FirstOrDefault(p => p.Kind == PersonId.RunningMan && p.Look == null);
        if (_runner == null)
        {
            var (x, y) = PlaceAt((Nearest(Game.Link.X, Game.Link.Y + 8) + Around / 2) % Around);
            _runner = Game.Actors.Spawn(PersonId.RunningMan, x, y, Facing.Down);
        }
        if (_runner == null) return false;
        _runner.Speed = Speed;
        _runner.IsSolid = false;
        _talk = _runner.Talked.Subscribe(() =>
        {
            if (Songs.Swiftfoot.IsLearned) Game.Texts.Show("Nobody ever caught me but you! Play my tune, and run like the wind!");
        });
        if (Songs.Swiftfoot.IsLearned) Settle();
        return true;
    }

    private void Settle()
    {
        _runner.Stay();
        _runner.IsSolid = true;
        _runner.LooksAtLink = true;
        _runner.FaceLink();
    }

    // Link can't be seen: he stops and looks for him.
    private void LookAround()
    {
        if (_runner.IsWalking) _runner.Stay();
        _runs = false;
        if (++_look % LooksFor == 0) _runner.Face((Facing)Game.Random.Next(4));
        if (Math.Abs(Game.Link.X - _runner.X) >= Touch || Math.Abs(Game.Link.Y + 8 - _runner.Y) >= Touch) return;
        _runner.FaceLink();
        _caught = true;    // he teaches once his words are read
        Game.Texts.Show("Waaah! Where did you come from?! Nobody has ever caught me! All right, you win. Here is the tune that I run to!");
    }

    // Link is seen: he runs round the house, away from him.
    private void KeepAway()
    {
        int here = Nearest(_runner.X, _runner.Y), link = Nearest(Game.Link.X, Game.Link.Y + 8);
        int ahead = Turned(link - here), gap = Math.Min(ahead, Around - ahead);    // to Link: clockwise, and the shorter way
        double distance = Math.Sqrt(Math.Pow(Game.Link.X - _runner.X, 2) + Math.Pow(Game.Link.Y + 8 - _runner.Y, 2));
        bool turned = false;
        if (!_runs)
        {
            if (distance >= Sees) return;
            _runs = turned = true;
            _way = ahead < Around / 2 ? -1 : 1;
        }
        else if (distance >= Sees && gap >= FarEnough)
        {
            _runs = false;
            _runner.Stay();
            _runner.FaceLink();
            return;
        }
        else if ((_way > 0 ? ahead : Around - ahead) < TurnsBack)
        {
            _way = -_way;
            turned = true;
        }
        if (!turned && _runner.IsWalking) return;
        var (x, y) = PlaceAt(kCorners.OrderBy(c => c == here ? Around : Turned(_way * (c - here))).First());
        _runner.WalkTo(x, y);
    }

    private static int Turned(int way) => (way % Around + Around) % Around;

    // the nearest point of his way to a place in the world, and back
    private static int Nearest(int worldX, int worldY)
    {
        int x = Math.Clamp(worldX - OriginX - Left, 0, Width), y = Math.Clamp(worldY - OriginY - Top, 0, Height);
        int side = Math.Min(Math.Min(x, Width - x), Math.Min(y, Height - y));
        return side == y ? x : side == Width - x ? Width + y : side == Height - y ? Width + Height + Width - x : Turned(-y);
    }

    private static (int X, int Y) PlaceAt(int way)
    {
        var (x, y) = way < Width ? (way, 0) : way < Width + Height ? (Width, way - Width)
            : way < 2 * Width + Height ? (2 * Width + Height - way, Height) : (0, Around - way);
        return (OriginX + Left + x, OriginY + Top + y);
    }

    private static int OriginX => ((int)Home & 7) * 512;
    private static int OriginY => ((int)Home >> 3) * 512;
}
