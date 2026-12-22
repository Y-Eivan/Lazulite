using System;
using UnityEngine;

// The title scene's intro as plain numbers: give it the seconds since the start and it says how visible
// each piece is and where the word is on its way. TitleScreenController puts that on screen.
//
//   black > logo > LAZELITE below it (music) > logo out, word to the middle > word whips left > boom > title
public static class TitleIntro
{
    [Serializable]
    public class Timings
    {
        [Tooltip("Seconds of black before the logo.")]
        [Min(0f)] public float black = 0.6f;
        [Min(0f)] public float logoIn = 0.9f;
        [Tooltip("Pause between the logo and the word.")]
        [Min(0f)] public float wordDelay = 0.2f;
        [Tooltip("The word's fade-in. The music starts when it ends.")]
        [Min(0f)] public float wordIn = 0.6f;
        [Tooltip("How long logo and word stay up together.")]
        [Min(0f)] public float hold = 1.2f;
        [Min(0f)] public float logoOut = 0.6f;
        [Tooltip("The word moving up to the middle of the screen, once the logo is gone.")]
        [Min(0f)] public float wordRise = 0.4f;
        [Tooltip("The breath before the word shoots off.")]
        [Min(0f)] public float preWhip = 0.15f;
        [Tooltip("The word's dash to the left.")]
        [Min(0f)] public float whip = 0.35f;
        [Tooltip("White flickers during the dash. 2 plus the boom is 3 flashes in a second, the most that's " +
            "considered safe for photosensitive players.")]
        [Range(0, 5)] public int flickers = 2;
        [Range(0f, 1f)] public float flickerStrength = 0.6f;
        [Tooltip("How long the screen stays fully white at the boom.")]
        [Min(0f)] public float boomHold = 0.08f;
        [Tooltip("The white fading off the title screen.")]
        [Min(0f)] public float flashOut = 0.6f;
        [Min(0f)] public float promptDelay = 0.3f;
        [Tooltip("Seconds for PRESS ANY KEY to fade out and back in.")]
        [Min(0f)] public float promptPeriod = 2.4f;
        [Tooltip("How visible PRESS ANY KEY is at its dimmest.")]
        [Range(0f, 1f)] public float promptMin = 0.1f;
    }

    public struct Frame
    {
        public float logoAlpha;
        public float wordAlpha;
        public float wordRise;   // 0 = below the logo, 1 = middle of the screen
        public float wordWhip;   // 0 = middle of the screen, 1 = its place in the title art
        public float flashAlpha;
        public float shake;      // 1 at the boom, down to 0
        public float promptAlpha;
        public bool titleShown;
        public bool musicCue;
        public bool ready;       // on the title screen: a press opens the main menu
    }

    // The word has loaded in: the music starts.
    public static float MusicCueTime(Timings k) => k.black + k.logoIn + k.wordDelay + k.wordIn;

    // The word lands in its place, the screen goes white and the title art is behind it.
    public static float BoomTime(Timings k) => MusicCueTime(k) + k.hold + k.logoOut + k.wordRise + k.preWhip + k.whip;

    // The white is gone and PRESS ANY KEY starts to show: from here a press opens the main menu. The intro can't
    // be skipped, so before this a press does nothing. (No earlier also keeps the press's own flicker over a second away from the ones in the intro.)
    public static float ReadyTime(Timings k) => BoomTime(k) + k.boomHold + k.flashOut + k.promptDelay;

    public static Frame Evaluate(float t, Timings k)
    {
        float cue = MusicCueTime(k), boom = BoomTime(k), ready = ReadyTime(k);
        float logoOut = Smooth(Ramp(t, cue + k.hold, k.logoOut));
        float whip = Ramp(t, boom - k.whip, k.whip);

        return new Frame
        {
            logoAlpha = Smooth(Ramp(t, k.black, k.logoIn)) * (1f - logoOut),
            wordAlpha = Smooth(Ramp(t, cue - k.wordIn, k.wordIn)),
            wordRise = Smooth(Ramp(t, cue + k.hold + k.logoOut, k.wordRise)),
            wordWhip = whip * whip * whip, // slow off the mark, fastest as it lands
            flashAlpha = t >= boom ? 1f - Smooth(Ramp(t, boom + k.boomHold, k.flashOut)) : Flicker(whip, k),
            shake = t >= boom ? Squared(1f - Ramp(t, boom, k.boomHold + k.flashOut)) : 0f,
            promptAlpha = Prompt(t - ready, k),
            titleShown = t >= boom,
            musicCue = t >= cue,
            ready = t >= ready,
        };
    }

    // Short white pulses that are back to nothing when the word lands, so the boom is its own flash.
    static float Flicker(float whip, Timings k)
    {
        if (whip <= 0f || k.flickers <= 0) return 0f;
        return k.flickerStrength * Squared((float)Math.Sin(Math.PI * k.flickers * whip));
    }

    // Fades in from nothing the first time, then swings between full and promptMin.
    static float Prompt(float t, Timings k)
    {
        if (t < 0f) return 0f;
        if (k.promptPeriod <= 0f) return 1f;
        float wave = 0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * (t / k.promptPeriod % 1f));
        return t < k.promptPeriod / 2f ? wave : k.promptMin + (1f - k.promptMin) * wave;
    }

    // 0 before start, 1 after start + length, a straight line between.
    static float Ramp(float t, float start, float length) =>
        t < start ? 0f : length <= 0f ? 1f : Math.Min(1f, (t - start) / length);

    static float Smooth(float x) => x * x * (3f - 2f * x);

    static float Squared(float x) => x * x;
}
