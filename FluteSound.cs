using Triforge.Api;

namespace SongsOfHyrule;

/// <summary>The flute's voice: one note at a time, for as long as its button is held.</summary>
internal sealed class FluteSound(ModContext context)
{
    private const double Shortest = 0.28, Release = 0.12;

    private SoundLoop _note, _passage;
    private double _age;

    /// <summary>Reads the notes' files ahead: the first one played is on time.</summary>
    public void Prepare()
    {
        for (int i = 0; i < 15; i++) Game.Sound.PlayEffectFile(context, FileOf(i), 0, 0);
    }

    public void Play(Played note)
    {
        _note?.Stop(0.04);
        _note = Game.Sound.PlayLoop(context, FileOf(note.Pitch), 0.8f, once: true);
        _age = 0;
    }

    /// <summary>A picture's time later; <paramref name="held"/>: the note's button is still down.</summary>
    public void Update(double seconds, bool held)
    {
        _age += seconds;
        if (!held && _age >= Shortest) Stop();
    }

    public void Stop()
    {
        _note?.Stop(Release);
        _note = null;
    }

    /// <summary>The song's passage, once through.</summary>
    public void PlayPassage(Song song)
    {
        Stop();
        _passage = Game.Sound.PlayLoop(context, $"Content/songs/{song.Key.ToLowerInvariant()}.ogg", 0.8f, once: true);
    }

    /// <summary>Time turns back: Hyrule's Refrain's passage, the wrong way round.</summary>
    public void PlayTimeBack() => _passage = Game.Sound.PlayLoop(context, "Content/songs/time-back.ogg", 0.8f, once: true);

    public void StopPassage() => _passage?.Stop(0.3);

    private static string FileOf(int pitch) => $"Content/notes/{pitch:00}.ogg";
}
