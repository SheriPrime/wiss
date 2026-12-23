# Birthday finale

From the project root, use Python with Pillow, NumPy, ffmpeg and ffprobe.

    python -B Tools/GenerateBirthdayFinaleAssets.py
    python -B Tools/ValidateBirthdayFinaleAssets.py

The generator calls FinaleInteriors.py for the kitchen and porch illustrations. It writes PNG sprites here and stereo 48 kHz Vorbis files to Assets/_Project/Audio/BirthdayFinale. The manifest records SHA-256 digests, frame counts and dimensions. Validation checks decoded peaks against −12 dBFS, palette, alpha steps and source-size exceptions. Full uses the original cupboard's 18 × 24 canvas. The 48 × 48 cat expressions and 128 × 80 cow blink reuse the original sheets and colors. Walk frames come from BirthdayMorning, VillagePoses and Milk Moon. The hen portrait uses the same HenRest and Hat sprites as the on-stage hen. The villager faces the cake from the south chair, opposite the cat. Fireflies come from Milk Moon.

The composition is 352 × 192 with 37 pixels reserved for captions. Supper and Evening share a seed so floor seams, brickwork, the window view and lighting fixtures match across both sets. Both use the wood, plaster, foliage and twilight colors from Home and Honeywick. Sprite width and foot placement are specified in frame pixels. Character speaking, blinking and offering poses use the source sprites as registration guides.

The birthday cue uses two instrumental statements of the familiar Happy Birthday melody. Conversation appears in speech bubbles. Dialogue sounds are short character reactions.

## Editing in Unity

Use Tools → Wissgame → Play Birthday Finale to preview from any saved scene. Play Mode uses a separate temporary path with saving disabled and ends automatically. Tab or P pauses playback and shows accessibility options. Space or Enter advances a line. Holding Esc for one second preserves the photo, title and decorated room.

Edit Assets/_Project/Data/BirthdayFinale/Party.asset to adjust duration, lines, gift cards, music or timed sounds. Each beat selects its choreography in FinaleStage. The camera stays fixed throughout. In home the StageMarkers approaches are walkable world coordinates. The frame array sets each illustrated anchor in pixel coordinates from the top left. The letterbox fits the full composition even at narrow aspect ratios. Tools → Wissgame → Check Birthday Finale validates the open home scene. Author Birthday Finale regenerates the defaults, including marker positions and the shot list. Preserve any manual adjustments before running it.

## Regression checks

Run Tools → Wissgame → Run Regression Checks. For a save-integrated Play Mode run, invoke PlayCheckBirthdayFinale.Launch(false) from the editor. Once home is playing, call PlayCheckBirthdayFinale.Collect(), let the sequence finish and call PlayCheckBirthdayFinale.Verify() in menu. To exercise early advance, short Esc, held Esc and the ending instead, call PlayCheckBirthdayFinale.CheckSkip() in place of Collect(). The editor session key Wiss.FinaleCheck changes from Running to Passed after menu appears. Both checks use isolated temporary saves.
