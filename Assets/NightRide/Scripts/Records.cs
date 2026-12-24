using UnityEngine;

namespace NightRide
{
    /// <summary>밤이 끝나도 남는 기록.</summary>
    public static class Records
    {
        const string EndingsKey = "NightRide.Endings", HardKey = "NightRide.HardCleared", LeftKey = "NightRide.LeftBehind";

        /// <summary>타이틀 화면에 늘어놓는 순서.</summary>
        public static readonly Ending[] All = { Ending.EveryoneHome, Ending.Escaped, Ending.Followed, Ending.OutOfGas, Ending.Taken };

        public static bool Seen(Ending e) => (PlayerPrefs.GetInt(EndingsKey, 0) & Bit(e)) != 0;

        public static int SeenCount
        {
            get
            {
                int n = 0;
                foreach (Ending e in All) if (Seen(e)) n++;
                return n;
            }
        }

        /// <summary>어려운 밤은 진엔딩을 봐야 열린다.</summary>
        public static bool HardUnlocked => Seen(Ending.EveryoneHome);
        public static bool HardCleared => PlayerPrefs.GetInt(HardKey, 0) != 0;

        /// <summary>엔딩을 기록한다. 처음 본 것이면 true.</summary>
        public static bool Mark(Ending e, bool hard)
        {
            bool isNew = !Seen(e);
            PlayerPrefs.SetInt(EndingsKey, PlayerPrefs.GetInt(EndingsKey, 0) | Bit(e));
            if (hard && e == Ending.EveryoneHome) PlayerPrefs.SetInt(HardKey, 1);
            PlayerPrefs.Save();
            return isNew;
        }

        /// <summary>마지막으로 길에 두고 온 사람의 얼굴 번호. 없으면 -1.</summary>
        public static int LeftBehind
        {
            get => PlayerPrefs.GetInt(LeftKey, -1);
            set
            {
                PlayerPrefs.SetInt(LeftKey, value);
                PlayerPrefs.Save();
            }
        }

        static int Bit(Ending e) => 1 << (int)e;
    }
}
