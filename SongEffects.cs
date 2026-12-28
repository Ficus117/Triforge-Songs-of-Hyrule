using Triforge.Api;

namespace SongsOfHyrule;

/// <summary>
/// What the songs do to Link for a while. Their time runs only while he walks around: not in menus, texts or doorways. Playing
/// a song again starts its time again.
/// </summary>
internal sealed class SongEffects
{
    private const int Second = 60, HealingTime = 10 * Second, FortitudeTime = 60 * Second, SwiftfootTime = 30 * Second;
    private const float Swift = 4, SwiftSlowed = 3;    // the game's own dash: on the ground, and in grass or shallow water
    private const int WholeHeart = 8;

    private readonly Dictionary<Song, int> _left = new();    // frames
    private int _toHeal, _healed;
    private float? _walking, _slowed;    // the speeds before Swiftfoot (another mod may have its own)

    /// <summary>The songs at work at some moment, for Hyrule's Refrain (null: none).</summary>
    internal sealed record State(Dictionary<Song, int> Left, int ToHeal, int Healed);

    public State Now() => _left.Count == 0 ? null : new State(new(_left), _toHeal, _healed);

    /// <summary>As it was then.</summary>
    public void Restore(State then)
    {
        Forget();
        if (then == null) return;
        foreach (var (song, left) in then.Left)
        {
            Start(song);
            _left[song] = left;
        }
        (_toHeal, _healed) = (then.ToHeal, then.Healed);
    }

    public void Start(Song song)
    {
        if (song == Songs.Healing)
        {
            _toHeal = Game.Link.MaxHealth / 2;
            _healed = 0;
        }
        else if (song == Songs.Swiftfoot && !_left.ContainsKey(song))
        {
            var speeds = Game.Link.Speeds;
            (_walking, _slowed) = (speeds.Walking, speeds.Slowed);
            (speeds.Walking, speeds.Slowed) = (Swift, SwiftSlowed);
        }
        _left[song] = TimeOf(song);
    }

    /// <summary>A frame of the game later.</summary>
    public void Update()
    {
        if (_left.Count == 0) return;
        if (Game.Link.Health <= 0) { Forget(); return; }
        if (!Game.World.IsPlaying) return;
        foreach (var song in _left.Keys.ToArray())
        {
            int left = --_left[song];
            if (song == Songs.Healing) Heal(HealingTime - left);
            if (left == 0) End(song);
        }
    }

    /// <summary>Everything ends: Link died, or another game was loaded.</summary>
    public void Forget()
    {
        foreach (var song in _left.Keys.ToArray()) End(song);
    }

    /// <summary>Half of any harm, rounded up: a blow is always felt.</summary>
    public int Harm(int amount) => _left.ContainsKey(Songs.Fortitude) ? (amount + 1) / 2 : amount;

    /// <summary>The songs at work, and how much of their time is left (1 to 0).</summary>
    public IEnumerable<(Song Song, float Left)> Running => Songs.All.Where(_left.ContainsKey).Select(s => (s, _left[s] / (float)TimeOf(s)));

    private static int TimeOf(Song song) => song == Songs.Healing ? HealingTime : song == Songs.Fortitude ? FortitudeTime : SwiftfootTime;

    private void Heal(int time)
    {
        int due = _toHeal * time / HealingTime;
        if (due == _healed) return;
        if (Game.Link.Health < Game.Link.MaxHealth)
        {
            Game.Link.Heal(due - _healed);
            if (due / WholeHeart != _healed / WholeHeart) Game.Sound.PlayEffect(SoundEffect.HeartRefill);
        }
        _healed = due;
    }

    private void End(Song song)
    {
        _left.Remove(song);
        if (song != Songs.Swiftfoot) return;
        var speeds = Game.Link.Speeds;
        (speeds.Walking, speeds.Slowed) = (_walking, _slowed);
    }
}
