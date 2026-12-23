# Sound credits: Colours (gc26_2048_classic)

All sound effects in this folder were **generated from scratch** for this game by
[`Docs~/generate_sfx.py`](../Docs~/generate_sfx.py): sine tones, filtered noise and envelopes (rustling paper, knocking wood).
No recordings, samples or third-party sounds are used, so there is nothing to license or attribute.

| File | Sound | Used for |
| --- | --- | --- |
| `gc26_2048_classic_Slide.wav` | Quick brush of paper | A move without merges |
| `gc26_2048_classic_Merge.wav` | Soft wooden knock with a crinkle; pitch rises with the tile value | A move with merges |
| `gc26_2048_classic_Invalid.wav` | Dull knock on thick wood | A move that changes nothing |
| `gc26_2048_classic_Win.wav` | Page turn and three rising wooden knocks | The first 2048 tile |
| `gc26_2048_classic_Lose.wav` | Slow paper slide and two falling knocks | No more moves |
| `gc26_2048_classic_Click.wav` | Fingertip tick on card | Buttons |

These are the **Basic Theme** sounds. The **Synthwave**, **Darksynth** and **Nu Disco** themes have no sounds for now.

To change a sound, edit the script and run it from the game folder: `python Docs~/generate_sfx.py`.
