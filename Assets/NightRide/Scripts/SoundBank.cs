using System.IO;
using UnityEngine;

namespace NightRide
{
    /// <summary>Resources/Audio의 녹음 음원. 출처는 Resources/Audio/CREDITS.txt에 있다.</summary>
    public sealed class SoundBank
    {
        // 반복 재생
        public readonly AudioClip Idle = Load("Idle"), Road = Load("Road"), Static = Load("Static"), Voice = Load("Voice"),
            Interference = Load("Interference"), Night = Load("Night"), Hum = Load("Hum"), Breath = Load("Breath"),
            Heart = Load("Heart"), Drone = Load("Drone");

        // 한 번 재생
        public readonly AudioClip Ignition = Load("Ignition"), Stall = Load("Stall"), Horn = Load("Horn"), Door = Load("Door"),
            Click = Load("Click"), Crank = Load("Crank"), Brake = Load("Brake"), Gravel = Load("Gravel"), Steps = Load("Steps"),
            Knock = Load("Knock"), Coin = Load("Coin"), Pump = Load("Pump"), Howl = Load("Howl"), Birds = Load("Birds"),
            Scream = Load("Scream"), Sting = Load("Sting"),
            Pass = Load("Pass"), OtherHorn = Load("OtherHorn"), Thump = Load("Thump"), Crawl = Load("Crawl");

        static AudioClip Load(string name)
        {
            var clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null) throw new FileNotFoundException("Resources/Audio/" + name + ".ogg가 없습니다.");
            return clip;
        }
    }
}
