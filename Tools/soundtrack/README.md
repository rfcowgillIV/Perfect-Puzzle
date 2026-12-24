# Perfect Puzzle soundtrack demos

Ten original synthesized stereo WAV demos, in game order. Each is a short looping cue with a shared melodic identity and its own scene variation. These are listening and implementation starting points. They have not been installed or auditioned in Unity.

| Cue | Direction |
|---|---|
| 01 Title | Slow, curious celesta and soft sustained harmony |
| 02 Prologue | Warm piano and gentle plucks |
| 03 The Goal | Curious, steady investigation |
| 04 The Rules | Brisk marimba and patterned motion |
| 05 The Clues | Spacious, delicate bell tones |
| 06 Red Herrings | Chromatic piano and a little uncertainty |
| 07 The Difficulty Curve | Forward-moving marimba and sustained harmony |
| 08 The Aha | A brighter return of the main motif |
| 09 Home Ending | Warm, slower piano |
| 10 Epilogue | Quiet celesta resolution |

The WAVs are 24 kHz, 16-bit stereo. The included Python script uses the standard library and can regenerate them with `python3 compose_soundtrack.py /path/to/output`. Instrument names describe synthesized timbres.

## Unity integration

Keep the existing WAVs until the new cues are approved. Import the selected cues into a new audio folder and assign each scene's cue through AudioKit and the scene builders. The existing AudioManager persists between scenes and changes tracks when the next scene requests one. Test transitions, loop seams, loudness, dialogue intelligibility and playback on the target device. Consider a short crossfade between different tracks. Retain continuous playback when the same cue is requested.
