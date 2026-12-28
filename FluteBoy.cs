using Triforge.Api;

namespace SongsOfHyrule;

/// <summary>
/// The flute boy, once he has heard his flute and become a tree in the Dark World. The game has no more words for him: Link
/// talks to the tree with A, and it teaches Hyrule's Refrain.
/// </summary>
internal sealed class FluteBoy(Action<Song> learned)
{
    private const int IsTree = 5;    // the game's own step, on every later visit too

    // the tree stands on a stump two tiles wide and high, 8 pixels above its own place; Link against it is 24 pixels away
    private const int Above = 8, Near = 26, Aside = 16;

    private const int Walks = 0, WalksAsBunny = 23;    // what Link does, the game's numbers

    private bool _heard, _read;    // he was asked, and his words were read

    /// <summary>The buttons, before each frame of the game: A at the tree is for the tree.</summary>
    public void Read(InputArgs input)
    {
        if ((input.Pressed & Buttons.A) == 0 || !IsAtTree) return;
        input.Held &= ~Buttons.A;
        if (Songs.Refrain.IsLearned)
        {
            Game.Texts.Show("[...] [...] [...] The leaves rustle, as if humming a tune.");
            return;
        }
        _heard = true;
        Game.Texts.Show("[...] [...] [...] That sound[...]\nFor a moment, I was back in\nmy grove.\nTake this melody. May it bring\na moment back to you, too.");
    }

    /// <summary>A frame of the game later.</summary>
    public void Update()
    {
        if (!_heard) return;
        if (!Game.World.IsPlaying) { _read = true; return; }
        if (!_read) return;
        Forget();
        learned(Songs.Refrain);
    }

    public void Forget() => _heard = _read = false;

    private static bool IsAtTree
    {
        get
        {
            var m = Game.Memory;
            if (!Game.World.IsPlaying || Game.Cutscenes.IsRunning || Game.World.IsIndoors || Game.World.ModWorld != null) return false;
            if (m.link_player_handler_state is not (Walks or WalksAsBunny) || m.link_auxiliary_state != 0 || m.link_item_in_hand != 0 || m.flag_is_link_immobilized != 0) return false;
            var tree = Game.Actors.Sprites.FirstOrDefault(s => s.GameType == SpriteId.FluteKid && s.IsActive && Game.World.OverworldArea == AreaId.DarkHauntedGrove
                && m.sprite_ai_state[s.Slot] == IsTree);
            if (tree == null) return false;
            int x = tree.X - Game.Link.X, y = tree.Y - Above - Game.Link.Y;
            return Game.Link.Facing switch
            {
                Facing.Up => Math.Abs(x) <= Aside && y < 0 && y >= -Near,
                Facing.Down => Math.Abs(x) <= Aside && y > 0 && y <= Near,
                Facing.Left => Math.Abs(y) <= Aside && x < 0 && x >= -Near,
                _ => Math.Abs(y) <= Aside && x > 0 && x <= Near,
            };
        }
    }
}
