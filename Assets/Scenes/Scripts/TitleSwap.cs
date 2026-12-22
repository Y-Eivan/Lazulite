using System;
using UnityEngine;

// What happens after the press on the title screen, as plain numbers (like TitleIntro). First the press:
// a white flicker and PRESS ANY KEY blinking. Then the swap, in steps: one title piece flies out and the
// main menu's pieces for that step fly in behind it. TitleMenuSwap says which pieces and moves them.
public static class TitleSwap
{
    public const int Steps = 4;
    public const int MostPieces = 5; // the menu's five buttons; the longest step

    [Serializable]
    public class Timings
    {
        [Tooltip("Seconds of flickering after the press, before anything moves.")]
        [Min(0f)] public float press = 0.5f;
        [Tooltip("How many times PRESS ANY KEY blinks in that time.")]
        [Min(0)] public int blinks = 5;
        [Range(0f, 1f)] public float flashStrength = 0.6f;
        [Tooltip("Seconds a title piece takes to fly out.")]
        [Min(0f)] public float leave = 0.35f;
        [Tooltip("Seconds a menu piece takes to fly in.")]
        [Min(0f)] public float enter = 0.45f;
        [Tooltip("Seconds between one title piece leaving and the next.")]
        [Min(0f)] public float gap = 0.18f;
        [Tooltip("Seconds between menu pieces that replace the same title piece (the buttons, for example).")]
        [Min(0f)] public float stagger = 0.07f;
    }

    // Pops to white the moment you press, gone by halfway.
    public static float PressFlash(float t, Timings k)
    {
        float left = 1f - Ramp(t, 0f, k.press / 2f);
        return k.flashStrength * left * left;
    }

    // Off, on, off, on... and on again when the pieces start to move.
    public static float PressPrompt(float t, Timings k)
    {
        if (t >= k.press || k.blinks <= 0) return 1f;
        return (int)(t / k.press * k.blinks * 2f) % 2 == 0 ? 0f : 1f;
    }

    // From here on t counts from the start of the swap.

    // How far a step's title piece has gone: 0 = in place, 1 = off the screen. Speeds up as it leaves.
    public static float Out(int step, float t, Timings k)
    {
        float x = Ramp(t, step * k.gap, k.leave);
        return x * x * x;
    }

    // How far in a menu piece is: 0 = off the screen, 1 = in place. Starts when the title piece it replaces is
    // halfway through leaving, and slows down as it lands.
    public static float In(int step, int piece, float t, Timings k)
    {
        float left = 1f - Ramp(t, step * k.gap + k.leave / 2f + piece * k.stagger, k.enter);
        return 1f - left * left * left;
    }

    public static float Duration(Timings k) =>
        (Steps - 1) * k.gap + Math.Max(k.leave, k.leave / 2f + (MostPieces - 1) * k.stagger + k.enter);

    // 0 before start, 1 after start + length, a straight line between.
    static float Ramp(float t, float start, float length) =>
        t < start ? 0f : length <= 0f ? 1f : Math.Min(1f, (t - start) / length);
}
