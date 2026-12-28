using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace SongsOfHyrule;

/// <summary>The songs Link knows, a page of the item menu (L and R turn them) once the flute can play them.</summary>
internal sealed class SongbookPage : InventoryPage
{
    private const int MenuWaits = 4, MenuCloses = 5;    // the item menu's steps

    public override string Title => "Songbook";
    public override bool IsShown => Flute.HasBird;

    // Start closes the menu from here too. In Triforge 1.0.4 the page misses it: the engine lets the game see the press one frame
    // before the game reads it.
    public override void Update(Buttons pressed, Buttons held)
    {
        Keys.Follow(held);
        if ((held & Buttons.Start) == 0 || Game.Memory.overworld_map_state != MenuWaits) return;
        Game.Memory.overworld_map_state = MenuCloses;
        Game.Memory.sound_effect_2 = 18;    // the menu's own sound
    }

    public override void Draw(UiPainter p, Rectangle area) => Drawing.Songbook(p, area);
}
