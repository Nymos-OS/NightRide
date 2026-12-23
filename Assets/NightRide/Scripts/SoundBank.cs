using System;
using UnityEngine;

namespace NightRide
{
    /// <summary>임시 효과음을 코드로 합성한다. 녹음 음원이 생기면 필드만 교체하면 된다.</summary>
    public sealed class SoundBank
    {
        const int Rate = 44100;
        public readonly AudioClip Engine, Static, Breath, Door, Click, Coin, Pump, Horn, Crank, Knock, Scream;

        public SoundBank()
        {
            var rng = new System.Random(7);
            Func<float> noise = () => (float)(rng.NextDouble() * 2 - 1);

            // 정수 주파수라 2초 단위로 이음매 없이 반복된다.
            float low = 0f;
            Engine = Make("Engine", 2f, t =>
            {
                low += (noise() - low) * 0.03f;
                return 0.20f * Sin(42, t) + 0.10f * Sin(84, t) + 0.05f * Sin(126, t) + 0.7f * low;
            });
            Static = Make("Static", 2f, t => noise() * (0.10f + 0.05f * Sin(3, t)) + 0.03f * Sin(1000, t));
            float air = 0f;
            Breath = Make("Breath", 4f, t =>
            {
                air += (noise() - air) * 0.25f;
                float cycle = Mathf.Max(0f, Sin(0.5f, t));
                return air * cycle * cycle * 0.9f;
            });
            float rumble = 0f;
            Door = Make("Door", 0.6f, t =>
            {
                rumble += (noise() - rumble) * 0.15f;
                return Mathf.Exp(-9f * t) * (1.6f * rumble + 0.6f * Sin(75, t));
            });
            Click = Make("Click", 0.08f, t => 0.6f * Mathf.Exp(-70f * t) * (noise() + Sin(320, t)));
            Pump = Make("Pump", 0.9f, t => Mathf.Min(1f, 10f * (0.9f - t)) * (0.05f * noise() + 0.12f * Sin(95, t)) * (0.7f + 0.3f * Sin(9, t)));
            Horn = Make("Horn", 0.7f, t => 0.4f * Mathf.Min(1f, 20f * Mathf.Min(t, 0.7f - t)) * (Sin(370, t) + 0.8f * Sin(466, t) + 0.3f * Sin(740, t)));
            Knock = Make("Knock", 0.6f, t => { float k = t % 0.2f; return 0.6f * Mathf.Exp(-45f * k) * (Sin(190, t) + 0.3f * noise()); });
            Crank = Make("Crank", 0.7f, t => 0.25f * noise() * Mathf.Max(0f, Sin(7, t)) + 0.05f * Sin(140, t));
            Coin = Make("Coin", 0.5f, t => 0.25f * Mathf.Exp(-8f * t) * (Sin(1320, t) + Sin(1980, t)));
            Scream = Make("Scream", 1.1f, t => 0.9f * Mathf.Clamp(
                0.5f * noise() + 0.5f * Sin(700 + 160 * Mathf.Sin(t * 60f), t) + 0.4f * Sin(1130, t), -1f, 1f) * Mathf.Min(1f, t * 12f));
        }

        static float Sin(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);

        static AudioClip Make(string name, float seconds, Func<float, float> wave)
        {
            var data = new float[Mathf.RoundToInt(seconds * Rate)];
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(wave(i / (float)Rate), -1f, 1f);
            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
