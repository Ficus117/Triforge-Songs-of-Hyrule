using Triforge.Api;

namespace SongsOfHyrule;

/// <summary>The flute plays songs, note by note, and each song Link knows has its own effect.</summary>
public sealed class SongsOfHyruleMod : Mod
{
    public override string Id => "SongsOfHyrule";
    public override string Name => "Songs of Hyrule";
    public override Version Version => new(1, 1, 0);
    public override string Author => "Ficus117";
    public override string Website => "https://github.com/Ficus117/Triforge-Songs-of-Hyrule";
    public override string Description =>
        "Play the flute yourself: eight buttons are eight notes, and a song you know has its own effect.\n" +
        "\n" +
        "- Use the flute once its bird is free: a small screen opens and the game waits while you play.\n" +
        "- Play a song you know, and Link plays it on his ocarina. Start skips to what it does.\n" +
        "- Song of Flight: calls the bird, as the flute did.\n" +
        "- Song of Healing: mends half your hearts in 10 seconds. The witch's assistant teaches it.\n" +
        "- Song of Fortitude: halves harm for 60 seconds. The blacksmiths teach it, once your sword is tempered.\n" +
        "- Swiftfoot Harmony: you walk as fast as a dash for 30 seconds. The runner teaches it, if you catch him.\n" +
        "- Fairy's Motif: opens the map: choose a fairy fountain you have found with the mod on, in the world you are in, and the fairies take you to its pond. The Great Fairy of the Pond of Happiness teaches it, after her last upgrade.\n" +
        "- Song of the Sun and Song of the Moon: move the time on to morning and to evening. They are here only with a mod that makes time pass: Living World, or Immersive Time and Weather. A wise man in the desert and something in the waters of the Dark World teach them.\n" +
        "- Hyrule's Refrain: undoes the last 10 seconds, or the time since you came into the room. You watch Link walk back. It rests during the shops' games of chance and skill and the race. Someone in the Dark World who loved the flute teaches it.\n" +
        "- The Songbook is a page of the item menu (L and R turn the pages). It keeps the notes of the songs you know.\n" +
        "\n" +
        "GOOD TO KNOW\n" +
        "- It needs Triforge 1.0.7 or newer.\n" +
        "- The new songs take magic, half as much with the half magic.\n" +
        "- L lowers a note and R raises it. With the Keybind Manager you can give them other buttons, such as the triggers; L and R still work.\n" +
        "- Before the bird is free, the flute works as in the original game.\n" +
        "- The notes on this mod's banner are a song too, for those who can't wait for the teachers.\n" +
        "- The ocarina in Link's hands and its notes are drawn by Beardmo.";

    private FluteSound _sound;
    private Flute _flute;
    private Performance _performance;
    private Teachers _teachers;
    private Runner _runner;
    private FluteBoy _fluteBoy;
    private readonly SongEffects _effects = new();
    private AroundLink _aroundLink;
    private Refrain _time;
    private readonly Fountains _fountains = new();
    private FairyRide _ride;

    public override void LoadServer(ModServer server) { }    // each player's own flute: nothing shared

    public override void OnSaving(ModFileData data) { }    // a song learned is in the game file at once (Song.Learn)

    public override void Load(ModContext context)
    {
        Songs.File = context.FileData;
        Pitch.Load(context);
        _sound = new FluteSound(context);
        _sound.Prepare();
        _performance = new Performance(_sound);
        Songs.Past = _time = new Refrain(_sound, _effects);
        Refrain.Prepare();
        _flute = new Flute(() => new FluteScreen(_sound, Played).Start());
        _teachers = new Teachers(Learned);
        _runner = new Runner(Learned);
        _fluteBoy = new FluteBoy(Learned);
        _aroundLink = new AroundLink(_effects);
        _ride = new FairyRide();
        Game.Events.Input.Read.Subscribe(input => { if (!Game.Replay.IsRewinding) _performance.Read(input); });    // (before the flute, which uses a button itself)
        Game.Events.Input.Read.Subscribe(_flute.Read);
        Game.Events.Input.Read.Subscribe(input => { if (!Game.Replay.IsRewinding) _ride.Read(input); });
        Game.Events.Input.Read.Subscribe(input => { if (!Game.Replay.IsRewinding) _fluteBoy.Read(input); });
        Game.Events.Player.ItemUsing.Subscribe(_flute.Using);
        Game.Events.Player.Damaging.Subscribe(_performance.Hurting);
        Game.Events.Player.Damaging.Subscribe(hit => hit.Amount = _effects.Harm(hit.Amount));
        Game.Events.Player.FallHurting.Subscribe(fall => fall.Amount = _effects.Harm(fall.Amount));
        Game.Events.Text.Showing.Subscribe(_teachers.Showing);
        Game.Events.Text.Closed.Subscribe(_teachers.Closed);
        Game.Events.World.DoorTaken.Subscribe(door => { if (!Game.Replay.IsRewinding) _fountains.Entered(door); });
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (Game.Replay.IsRewinding) { _performance.DrawBack(); return; }    // (what is shown was played already)
            bool performing = _performance.IsRunning;
            _performance.Update();
            if (!performing) _effects.Update();
            _teachers.Update();
            _runner.Update();
            _fluteBoy.Update();
            _fountains.Update();
            _ride.Update();
            PassingTime.Update();
            PassingTime.Scroll();
            _aroundLink.Draw();
            _time.Update(performing);
        });
        Game.Replay.Rewound.Subscribe(TimeTurnedBack);
        Game.Events.Game.StateLoaded.Subscribe(_ => { if (!Game.Replay.IsRewinding) Forget(); });
        Game.Events.Game.Reset.Subscribe(_ => Forget());
        Game.Items.Inventory.AddPage(new SongbookPage());
        Game.Ui.Hud.Add("SongsOfHyrule.Timers", "Song timers", p => SongTimers.Draw(p, _effects));
        Game.Ui.Hud.AddFixed(_ride.DrawDark);
    }

    // The flute screen closed: the song, if there was one and it can work here, is played by Link.
    private void Played(Song song)
    {
        _flute.Closed();
        if (song == null) return;
        if (song == Songs.Secret)
        {
            Songs.LearnAll();
            Fountains.Tell();
            _time.Forget();    // (or they could be unlearned)
            Game.Sound.PlayEffect(SoundEffect.Secret);
            return;
        }
        if (song == Songs.Flight)
        {
            _flute.CallBird();
            _performance.Start(song, _flute.Closed);
            return;
        }
        if (song.WhyNot != null) { Game.Sound.PlayEffect(SoundEffect.Error); return; }
        _performance.Start(song, () => Work(song));
    }

    // Link has played the song: it takes its magic and does its work.
    private void Work(Song song)
    {
        _flute.Closed();
        if (song == Songs.Refrain)
        {
            if (!_time.Go(song.MagicNow)) Game.Sound.PlayEffect(SoundEffect.Error);
            return;
        }
        if (song == Songs.Fairy) { _ride.Start(); return; }    // (its magic goes once the fountain is chosen)
        Game.Link.Magic -= song.MagicNow;
        if (song == Songs.Sun) PassingTime.ToMorning();
        else if (song == Songs.Moon) PassingTime.ToEvening();
        else _effects.Start(song);
    }

    // A teacher's song: Link knows it, and hears it once.
    private void Learned(Song song)
    {
        song.Learn();
        _time.Forget();    // (or it could be unlearned)
        new FluteScreen(_sound, _ => _flute.Closed(), song).Start();
    }

    // Hyrule's Refrain brought the game back: the songs go on as they were, the people start anew from where they are.
    private void TimeTurnedBack()
    {
        _performance.Forget();
        _flute.Forget();
        _teachers.Forget();
        _runner.Forget();
        _fluteBoy.Forget();
        _fountains.Forget();
        _ride.Forget();
        _aroundLink.Forget();
        _time.Arrived();
        _flute.Closed();    // (a button held on the way is not for the game)
    }

    private void Forget()
    {
        _time.Forget();
        _performance.Forget();
        _flute.Forget();
        _teachers.Forget();
        _runner.Forget();
        _fluteBoy.Forget();
        _fountains.Forget();
        _ride.Forget();
        _effects.Forget();
        _aroundLink.Forget();
        PassingTime.Forget();
    }
}
