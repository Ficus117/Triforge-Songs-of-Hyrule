using Triforge.Api;

namespace SongsOfHyrule;

/// <summary>
/// The time a mod makes pass (Living World, Immersive Time and Weather): it moves the engine's own <c>Game.Time</c>, and sets the
/// sunrise and the sunset there. That is how it is known to be in play, whatever its name: Triforge 1.0.4 has no list of the mods.
/// </summary>
internal static class PassingTime
{
    private const double UsualSunrise = 6, UsualSunset = 18;    // the engine's, with no such mod
    private const double Morning = 6, Evening = 20;             // where the songs end, whatever the season's sunrise and sunset
    private const int Shortest = 60, AnHour = 4;                // the frames it takes to scroll there: these, and so many for each hour

    private static bool s_seen;
    private static double s_from, s_to;    // minutes
    private static int s_time, s_length;    // frames; no length: the time doesn't scroll

    /// <summary>Such a mod is in play.</summary>
    public static bool IsHere
    {
        get
        {
            Update();
            return s_seen;
        }
    }

    /// <summary>A frame of the game later. Once seen, the mod stays so: time may stand still for a while (indoors, by an option).</summary>
    public static void Update() =>
        s_seen |= Game.Time.MinutesPerFrame > 0 || Game.Time.Sunrise != UsualSunrise || Game.Time.Sunset != UsualSunset;

    /// <summary>A frame of the game later: the time a song scrolls goes on, slow at both ends, while Link walks around.</summary>
    public static void Scroll()
    {
        if (s_length == 0 || !Game.World.IsPlaying) return;
        double way = ++s_time / (double)s_length;
        way = way * way * (3 - 2 * way);
        Game.Time.Minutes = Math.Max(Game.Time.Minutes, s_from + (s_to - s_from) * way);
        if (s_time == s_length) Forget();
    }

    /// <summary>Another game was loaded.</summary>
    public static void Forget() => s_length = 0;

    /// <summary>On the story's rainy night such a mod keeps the time itself.</summary>
    public static string WhyNot() => Game.Story.RuleHolds(StoryRule.Rain) ? "The storm drowns the song" : null;

    public static void ToMorning() => ScrollTo(Morning);

    public static void ToEvening() => ScrollTo(Evening);

    // On to the next time the clock shows this hour, never back.
    private static void ScrollTo(double hour)
    {
        double day = Game.Time.DayLength;
        s_from = Game.Time.Minutes;
        s_to = Math.Floor(s_from / day) * day + hour * 60;
        if (s_to <= s_from) s_to += day;
        s_time = 0;
        s_length = Shortest + (int)((s_to - s_from) / 60 * AnHour);
    }
}
