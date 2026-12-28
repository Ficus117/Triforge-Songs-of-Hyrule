using Triforge.Api;

namespace SongsOfHyrule;

/// <summary>
/// The game's own people who teach a song: once their usual words are read, they offer it for rupees. They say it again
/// each time Link speaks to them, until he has learned it. Aginah and the great catfish teach theirs for nothing. The bottle seller tells of the runner.
/// </summary>
internal sealed class Teachers(Action<Song> learned)
{
    private const int Price = 500, TemperedSword = 3, GoldenSword = 4, LastUpgrade = 7;

    // what the great catfish says once Quake is given (named after the sleeping tree in Triforge 1.0.4)
    private const MessageId CatfishHasNoMore = MessageId.SleepingTreeNoMoreGifts;

    // the great catfish, his words read: from here to there on his timer he throws a bomb or a fireball
    private const int CatfishSpeaks = 96, CatfishHasThrown = 79;

    private Action _next;    // what is said once Link walks around again
    private bool _atOnce;    // or before that: whoever speaks is about to leave

    /// <summary>A text of the game is about to show: the catfish has something else to say when he has a song to give.</summary>
    public void Showing(MessageShowingArgs text)
    {
        if (text.Message.IsGame && text.Message.Id == CatfishHasNoMore && CatfishTeaches)
            text.Text = "You again?! I have no more presents for you[...] only a song! Take my song of the night, and let me sleep!";
    }

    /// <summary>A text of the game was read.</summary>
    public void Closed(MessageClosedArgs text)
    {
        if (!text.Message.IsGame || !Flute.IsFound) return;
        switch (text.Message.Id)    // the last thing each of them says
        {
            case MessageId.PotionShopBringBottle or MessageId.PotionShopExplains when !Songs.Healing.IsLearned:
                _next = () => Offer(Songs.Healing, "Oh, a flute! I know a tune that mends wounds. Learn the Song of Healing for 500 rupees?");
                break;
            case MessageId.SmithyCantImprove or MessageId.SmithyDropByAgain when !Songs.Fortitude.IsLearned && Game.Memory.link_sword_type is TemperedSword or GoldenSword:
                _next = () => Offer(Songs.Fortitude, "A flute? Our anvil song makes us tough as steel! Learn the Song of Fortitude for 500 rupees?");
                break;
            case MessageId.PondMoreBombs or MessageId.PondMoreArrows or MessageId.PondNoMoreWishes
                when !Songs.Fairy.IsLearned && Game.Link.BombUpgrades >= LastUpgrade && Game.Link.ArrowUpgrades >= LastUpgrade:
                _next = () => Offer(Songs.Fairy, "One gift remains, a tune of the fairies. Will you offer 500 rupees to learn it?");
                _atOnce = true;    // (she fades away next)
                break;
            case MessageId.AginahIntroduction or MessageId.AginahThreePendants or MessageId.AginahBookOfMudora or MessageId.AginahTrueHero or MessageId.AginahDesertTrial
                when Songs.Sun.IsInGame && !Songs.Sun.IsLearned:
                _next = () => Give(Songs.Sun, "That flute... The desert folk had a song to call the morning. Listen!");
                break;
            case CatfishHasNoMore when CatfishTeaches:
                KeepCatfishCalm();
                _next = () => learned(Songs.Moon);
                break;
            case MessageId.BottleVendorBroke or MessageId.BottleVendorSoldOut when Runner.IsOut && !Songs.Swiftfoot.IsLearned:
                _next = () => Game.Texts.Show("Looking for the runner? He moved out by the lumberjacks' house. That fellow bolts the moment he sees anyone. You'd have to be invisible to get near him!");
                break;
        }
    }

    /// <summary>A frame of the game later.</summary>
    public void Update()
    {
        if (_next == null || !Game.World.IsPlaying || (Game.Memory.flag_is_link_immobilized != 0 && !_atOnce)) return;
        var next = _next;
        Forget();
        next();
    }

    public void Forget() => (_next, _atOnce) = (null, false);

    private static bool CatfishTeaches =>
        Flute.IsFound && Songs.Moon.IsInGame && !Songs.Moon.IsLearned && !Game.World.IsIndoors && Game.World.OverworldArea == AreaId.CatfishPond;

    // Not this time: he goes back to sleep without throwing anything.
    private static void KeepCatfishCalm()
    {
        foreach (var catfish in Game.Actors.Sprites.Where(s => s.GameType == SpriteId.Catfish))
            if (Game.Memory.sprite_delay_main[catfish.Slot] is > CatfishHasThrown and <= CatfishSpeaks)
                Game.Memory.sprite_delay_main[catfish.Slot] = CatfishHasThrown;
    }

    private void Give(Song song, string words)
    {
        Game.Texts.Show(words);
        _next = () => learned(song);
    }

    private void Offer(Song song, string question) => Game.Texts.Ask(question, new[] { "Teach me", "Not now" }, answer =>
    {
        if (answer != 0) return;
        if (Game.Link.Rupees < Price)
        {
            Game.Texts.Show("You don't have enough rupees. Come back when you have 500!");
            return;
        }
        Game.Link.Rupees -= Price;
        learned(song);
    });
}
