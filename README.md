# Songs of Hyrule

A mod for [Triforge](https://github.com/Lejiww/Triforge). Play the flute yourself: eight buttons are eight notes, and a song you
know has its own effect.

It has eight songs, the characters who teach them, and a Songbook that keeps their notes. It needs Triforge 1.0.7 or newer.

![The Song of Flight being played](Package/screenshots/01-song-of-flight.png)

## Install

Get it from the Browse page of the Triforge launcher and tick it in your profile. The package is also here:
[`SongsOfHyrule-1.1.0.tfmod`](download/SongsOfHyrule-1.1.0.tfmod). It is made for the modding API of Triforge 1.0.7 (14.19).

## Play

- Use the flute once its bird is free. A small screen opens, and the game waits while you play.
- The directions and the four letter buttons are the notes D to D of G major. L lowers a note and R raises it. With the
  [Keybind Manager](https://github.com/Ficus117/TriforgeKeybinder) you can give them other keys and buttons, such as a controller's
  triggers; the flute and the songbook then show those, and L and R still work.
- Play a song you know, and the flute screen and the songbook close: Link plays the song on his ocarina, then it takes its magic and does
  its work. Meanwhile he stands still, the enemies too, and nothing hurts him. Start skips to what the song does.
- Too little magic: nothing happens, and nothing is taken.
- Select shows the songbook, and Start puts the flute away. On a phone, the menu button puts it away.
- The songbook is also a page of the item menu: L and R turn the pages.

Before the bird is free, the flute works as in the original game.

![Link playing a song](Package/screenshots/06-link-plays.png)

| Song | Notes | What it does | Magic |
| --- | --- | --- | --- |
| Song of Flight | Down, Up, B, X, B, Y | Calls the bird, as the flute did | Free |
| Song of Healing | A, Y, Up, B, Up, Left | Mends half your hearts in 10 seconds | 1/2 |
| Song of Fortitude | Down, Down, Up, Up, B, Y | Halves harm for 60 seconds | 1/2 |
| Swiftfoot Harmony | Up, B, Up, Y, Up, X | You walk as fast as a dash for 30 seconds | 1/8 |
| Fairy's Motif | X, Y, Up, A, B, Right | Takes you to a fairy fountain you choose on the map | 1/2 |
| Song of the Sun | Down, Right, B, Up, Y, X | Scrolls the time on to morning | 1/8 |
| Song of the Moon | X, Y, B, Right, Left, Down | Scrolls the time on to evening | 1/8 |
| Hyrule's Refrain | B, Down, R + Left, B, Down, R + Left | Undoes the last 10 seconds | 1/4 |

Hyrule's Refrain goes back 10 seconds, or to when you came into the room (through a doorway too), whichever is less. You watch Link
walk back. Hearts, items, enemies and the time left of the other songs go back too; only the song's magic is spent. Menus and texts
don't count in the 10 seconds, and what it undid can't be undone further. It rests in the chest games, the archery and digging games
and the race.

Fairy's Motif works outdoors, and opens the map with the fountains you have found in the world you are in. Left and Right go from one
to the next, A takes you there and B stays; the magic is spent only once you go. Fairies wind up around you, and you arrive beside the
fountain's pond. A fountain counts once you have seen its fairies with this mod. You leave by the fountain's own door.

![Choosing a fairy fountain](Package/screenshots/05-fairy-fountains.png)

The notes on the banner are a song too, for those who can't wait for the teachers. It asks before it does anything.

The Sun and the Moon are in the game only with a mod that makes time pass: Living World, or Beardmo's
Immersive Time and Weather (not released yet). The half magic halves the cost. Playing a song again starts its time again. A small bar under the item box shows the time left,
and Link shows the song itself: red sparks wind up around him (Healing), yellow images stay behind him as he moves (Swiftfoot), and he
has a blue outline with a shimmer (Fortitude).

## Learn the songs

Finding them is part of the game, so stop here if you don't want to know.

- **Healing:** the witch's assistant in the magic shop, for 500 rupees, once you have found the flute.
- **Fortitude:** the blacksmiths, for 500 rupees, once they have tempered your sword.
- **Swiftfoot:** the runner, for nothing. He has left Kakariko once Agahnim is beaten and you have the flute, and runs around the
  lumberjacks' house. You can't run him down. Kakariko's bottle seller knows more.
- **Fairy's Motif:** the Great Fairy at the Pond of Happiness, for 500 rupees, once she has given you every bomb and arrow upgrade.
  If you already have them all, throw rupees in until she comes: she gives them back.
- **Sun:** Aginah, in his desert cave, for nothing, once you have found the flute.
- **Moon:** the great catfish of the Dark World, for nothing. He gives Quake first: wake him again after that.
  He throws nothing at you that time.
- **Refrain:** the flute boy in the Dark World, for nothing. Play him his flute, and once he is a tree, talk to the tree. If he became one
  long ago, that works too.

![Three songs at work on Link](Package/screenshots/04-songs-at-work.png)

![The runner at the lumberjacks' house](Package/screenshots/03-runner.png)

## Build

On Windows with the .NET 9 SDK: `dotnet build` (it asks where Triforge is), then `dotnet publish -p:PublishProfile=Triforge` makes
the `.tfmod`. The notes in `Content/notes` are made by `tools/make_notes.py`, and the songs in
`Content/songs` by `tools/make_passages.py`. The icon and the banner are drawn by `tools/make_art.py`.

## Credits

The ocarina in Link's hands, the notes that rise from it and how they move: [Beardmo](CREDITS.txt).

## License

MIT, see [LICENSE](LICENSE). The build files come from Triforge's mod template, by Lejiww
([THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)).

Fan-made, and not linked to Nintendo in any way. No ROM and no file of the game is here.
