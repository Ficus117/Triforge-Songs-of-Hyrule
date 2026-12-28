using Triforge.Api;

namespace SongsOfHyrule;

/// <summary>
/// The flute in Link's hands. Once the bird is free, using it opens the flute screen instead of calling the bird at once.
/// Before that it stays the game's: the weathervane and the flute boy need it as it was.
/// </summary>
internal sealed class Flute(Action open)
{
    private const int Found = 2, BirdFree = 3;    // the game's own steps: 1 the shovel, 2 the flute, 3 the bird is free
    private const int MenuPlace = 13;  // the flute's place in the item menu
    private const int InHand = 8;      // its number once on a button (ItemUsingArgs.Item gives this number too, not an ItemId, in Triforge 1.0.4)

    // the engine's option to put items on X, L and R too (not in Triforge.Api): the option's bit, and each button's item
    private const int OptionsAt = 0x64c, SwitchItems = 2;
    private static readonly (Buttons Button, int ItemAt)[] kMore = { (Buttons.X, 0x656), (Buttons.L, 0x657), (Buttons.R, 0x658) };

    private Buttons _button;     // the one the flute was used with
    private Buttons _waiting;    // still held from the flute screen: not for the game until let go
    private int _step;           // the game's own flute being played: 1 no button, 2 its button pressed

    /// <summary>Link has found the flute, its bird free or not.</summary>
    public static bool IsFound => Game.Items[ItemId.Flute].Level >= Found;

    public static bool HasBird => Game.Items[ItemId.Flute].Level == BirdFree;

    /// <summary>The buttons, before each frame of the game.</summary>
    public void Read(InputArgs input)
    {
        _waiting &= input.Held;
        input.Held &= ~_waiting;
        if (_step == 1)
        {
            input.Held &= ~_button;
            _step = 2;
            return;
        }
        if (_step == 2)
        {
            _waiting |= input.Held & _button;
            input.Held |= _button;
            _step = 3;
            return;
        }
        _step = 0;
        if ((Game.Memory.Byte(OptionsAt) & SwitchItems) == 0 || (input.Held & Buttons.Y) != 0) return;
        foreach (var (button, itemAt) in kMore)
            if ((input.Pressed & button) != 0 && Game.Memory.Byte(itemAt) == MenuPlace && Playable)
            {
                Open(button);
                input.Held &= ~button;
                return;
            }
    }

    /// <summary>Y is about to use an item.</summary>
    public void Using(ItemUsingArgs use)
    {
        if (Game.Memory.current_item_y != InHand || _step != 0 || !Playable) return;
        use.Cancel = true;
        Open(Buttons.Y);
    }

    /// <summary>The flute screen closed: what is still held is not for the game.</summary>
    public void Closed() => _waiting = Game.Controls.Held;

    /// <summary>The game's own flute: its tune, and the bird where the bird comes.</summary>
    public void CallBird() => _step = 1;

    /// <summary>The game was left or loaded again.</summary>
    public void Forget()
    {
        _step = 0;
        _waiting = 0;
    }

    private void Open(Buttons button)
    {
        _button = button;
        open();
    }

    // Link can use an item now, as the game itself looks at it; the archery and digging games have their own.
    private static bool Playable
    {
        get
        {
            var m = Game.Memory;
            return HasBird && Game.World.IsPlaying && !Game.Cutscenes.IsRunning
                && m.link_player_handler_state == 0 && m.link_auxiliary_state == 0 && m.link_incapacitated_timer == 0
                && m.link_is_bunny_mirror == 0 && m.is_archer_or_shovel_game == 0 && m.link_item_in_hand == 0 && m.link_position_mode == 0
                && (m.button_mask_b_y & 0x40) == 0 && !Game.Actors.Ancillas.Any(a => a.Id == AncillaId.Duck);
        }
    }
}
