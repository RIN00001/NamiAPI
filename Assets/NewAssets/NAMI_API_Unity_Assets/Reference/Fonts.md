# Fonts and text styles (from the Figma file)

Font family: **Pixelify Sans** (SIL Open Font License 1.1; download from https://fonts.google.com/specimen/Pixelify+Sans and ship `OFL.txt` with it).
Counts = number of text layers on the `▶ Prototype` page using that style + colour.

| Style | Font / weight | Size | Line height | Colours used (count) |
|---|---|---|---|---|
| NAMI/Display | Pixelify Sans Bold | 32 | 36 | neutral/white `#FFFFFF` (7) |
| NAMI/Title | Pixelify Sans Bold | 22 | 26 | white (96), neutral/black `#000000` (8), status/danger `#C0352B` (4), accent/cyan `#3EC1D3` (1) |
| NAMI/Heading | Pixelify Sans Bold | 16 | 20 | accent/cyan (86), white (85), accent/yellow `#F2D21B` (11), status/success `#3E9A4C` (10), black (8), accent/orange `#E07B24` (5), status/danger (3), neutral/mid `#808080` (3) |
| NAMI/Button | Pixelify Sans Bold | 16 | 20 | white (79), accent/cyan (16) |
| NAMI/Body | Pixelify Sans Regular | 14 | 18 | neutral/light `#D9D9D9` (63), white (7), black (4), cyan (1) |
| NAMI/Caption | Pixelify Sans Regular | 12 | 16 | white (188), light (122), mid (24), danger (22), black (13), success (13), cyan (4), grey `#414141` (4) |
| NAMI/Label | Pixelify Sans Medium | 12 | 14 | white (227 + 94 unstyled `#FFFFFF`), cyan (59 + 23 unstyled `#3EC1D3`), light (47), black (20 + 15), danger (9), grey (4), water `#3E7BD6` (3), mid (1) |

Letter spacing is 0 for every style.

## Text that does not use a NAMI style
* **Logo wordmark** "NAMI API": Pixelify Sans Bold 48 px, white (part of `Art/UI/Logo/ui_logo_nami_api.png`).
* One Pixelify Sans Bold 29.76 px white title (a scaled copy of the logo text on the splash).
* Pixelify Sans Medium 10 px, black (3) / white (1): tiny labels.
* **Android status bar**: Roboto Medium 12 px white (142 layers). This is the system font, so draw it with the device status bar or any sans font.
* 5 leftover **Inter Regular** layers (13 px white ×4, 14 px `#FFD94D` ×1) in the prototype. Probably stray; use Pixelify Sans Caption/Body instead.
