using System;
using System.Collections.Generic;

namespace NightRide
{
    /// <summary>사람인 척하는 렙틸리언이 흘리는 단서. 한 명당 하나만 가진다.</summary>
    public enum Tell
    {
        None,
        SidewaysBlink,      // 눈꺼풀이 옆에서 닫힌다
        SlitPupils,         // 손전등을 비추면 동공이 세로로 갈라진다
        ThreeFingers,       // 창문을 내리면 손을 얹는다
        NoBreath,           // 창문을 닫아 두면 사람은 유리에 김이 서린다
        MirrorShows,        // 거울에는 본모습이 비친다
        SlipsWhenStartled,  // 경적에 놀라면 잠깐 위장이 풀린다
        StoryBreaks,        // 대답끼리 모순된다
        WrongCar            // 오는 길에 본 고장 난 차와 말이 다르다
    }

    /// <summary>누구의 모습인지. Person.Cast의 순서다.</summary>
    public struct Face
    {
        public int Who;
    }

    public sealed class Hitchhiker
    {
        public Tell Tell;
        public Face Face;
        public string[] Answers;             // Shift.Questions와 같은 순서
        public string Lie;                   // StoryBreaks일 때 앞뒤가 안 맞는 대답
        public string SaidCar;               // 고장 났다고 말한 차의 색
        public int RoadsideCar = -1;         // 만나기 전에 지나치는 고장 난 차의 색. 없으면 -1
        public bool IsHuman => Tell == Tell.None;
    }

    public enum Ending { None, Escaped, OutOfGas, Taken }
    public enum Stop { Guest, Station, StateLine }

    /// <summary>하룻밤의 손님 구성과 돈 계산. Unity에 의존하지 않는다.</summary>
    public sealed class Shift
    {
        public const int Fare = 20, FuelPrice = 5, Tank = 5, StartFuel = 4;

        // 한 구간을 달릴 때마다 연료 한 칸을 쓴다.
        static readonly Stop[] Route =
        {
            Stop.Guest, Stop.Guest, Stop.Guest, Stop.Station,
            Stop.Guest, Stop.Guest, Stop.Guest, Stop.Station,
            Stop.Guest, Stop.Guest, Stop.StateLine
        };
        // 주유소 사이 구간별 손님 구성(true가 사람). 첫 손님은 항상 사람이고 나머지는 구간 안에서 섞는다.
        static readonly bool[][] Mix =
        {
            new[] { true, true, false }, new[] { true, false, false }, new[] { true, false }
        };

        public static readonly string[] Questions = { "어디서 왔어요?", "어디까지 가요?", "이 시간에 왜 여기 있어요?", "일행은 없어요?" };
        public static readonly string[] CarColors = { "빨간", "파란", "노란" };
        static readonly string[] Places = { "솔트 크리크", "데드 호스 모텔", "윌로 스프링스", "올드 마인 로드", "트레일러 파크", "수몰된 마을 입구" };

        sealed class Story
        {
            public string From, Why, Company, Lie;
            public int LieAt;                // Lie가 대신 들어갈 질문 번호
            public bool HasCar;
        }

        // Lie는 같은 이야기의 다른 대답과 반드시 모순되어야 한다.
        static readonly Story[] Stories =
        {
            new Story { HasCar = true, From = "저 뒤에 {0} 차 보셨죠? 엔진이 나가서 걸어왔어요.", Why = "전화 있는 데까지 가야 견인차를 부르죠.",
                Company = "혼자 운전하던 중이었어요.", LieAt = 2, Lie = "산책 중이었어요. 저는 운전을 배운 적이 없거든요." },
            new Story { From = "농장에서요. 어머니 전화를 받고 바로 나왔어요.", Why = "어머니가 위독하시대요. 오늘 밤을 못 넘길지도 몰라요.",
                Company = "혼자예요. 남은 가족은 어머니뿐이고요.", LieAt = 3, Lie = "혼자예요. 어머니는 제가 어릴 때 돌아가셨고요." },
            new Story { From = "트럭을 얻어 타고 오다가 여기서 내렸어요.", Why = "기사가 자꾸 이상한 소리를 해서요. 더는 못 타겠더라고요.",
                Company = "처음부터 저 혼자 탔어요.", LieAt = 2, Lie = "계속 걷고 있었어요. 오늘은 차를 한 대도 못 봤네요." },
            new Story { From = "모텔에서요. 애인이랑 싸우고 나왔어요.", Why = "머리 좀 식히려다가 너무 멀리 왔네요.",
                Company = "애인은 아직 모텔에 있을 거예요.", LieAt = 3, Lie = "애인이라니요? 저는 평생 혼자였는데요." },
            new Story { From = "광산에서요. 방금 교대가 끝났어요.", Why = "통근 버스를 놓쳤어요. 매번 이래요.",
                Company = "동료들은 버스 타고 먼저 갔죠.", LieAt = 2, Lie = "그냥 서 있었어요. 광산은 20년 전에 닫았잖아요." }
        };

        readonly Random rng;
        readonly List<Story> stories = new List<Story>();
        const int Faces = 10;                // Person.Cast의 인원
        readonly List<int> faces = new List<int>();
        public readonly List<Hitchhiker> Guests = new List<Hitchhiker>();
        /// <summary>각 손님을 만나기 직전 라디오에서 다루는 특징. 누가 그런지는 말하지 않는다.</summary>
        public readonly List<Tell> Broadcasts = new List<Tell>();
        public int Index { get; private set; }
        public int Money { get; private set; }
        public bool Taken { get; private set; }
        public Hitchhiker Passenger { get; private set; }
        Hitchhiker abandoned;
        /// <summary>알아보지 못한 렙틸리언. 만난 순서대로.</summary>
        public readonly List<Hitchhiker> Missed = new List<Hitchhiker>();
        public int HumansLeft { get; private set; }
        /// <summary>태우지 않았는데 열린 창문으로 들어왔다.</summary>
        public bool BrokeIn { get; private set; }
        public int Fuel { get; private set; } = StartFuel;
        public bool Stranded { get; private set; }
        bool enRoute;
        int step;                            // 지나온 정차 지점 수
        public Stop Next => Route[step];
        public bool Arrived => step >= Route.Length;
        public Hitchhiker Current => Guests[Index];

        /// <summary>다음 주유소(또는 주 경계)까지 필요한 연료.</summary>
        public int FuelNeeded
        {
            get
            {
                int n = 0;
                for (int i = step; i < Route.Length; i++)
                {
                    n++;
                    if (Route[i] != Stop.Guest) break;
                }
                return enRoute ? n - 1 : n;      // 달리는 중인 구간의 연료는 이미 썼다
            }
        }

        /// <summary>연료 한 칸을 쓰고 출발한다. 비어 있으면 그 자리에 멈춘다.</summary>
        public bool StartDrive()
        {
            if (Fuel == 0) { Stranded = true; return false; }
            Fuel--;
            enRoute = true;
            return true;
        }

        public Stop Arrive()
        {
            enRoute = false;
            return Route[step++];
        }

        public bool BuyFuel()
        {
            if (Money < FuelPrice || Fuel >= Tank) return false;
            Money -= FuelPrice;
            Fuel++;
            return true;
        }

        public Shift(int seed)
        {
            rng = new Random(seed);
            var tells = new List<Tell>();
            foreach (Tell t in Enum.GetValues(typeof(Tell))) if (t != Tell.None) tells.Add(t);
            Shuffle(tells);

            for (int leg = 0; leg < Mix.Length; leg++)
            {
                var humans = new List<bool>(Mix[leg]);
                if (leg == 0) humans.RemoveAt(0);
                Shuffle(humans);
                if (leg == 0) humans.Insert(0, true);
                foreach (bool human in humans)
                {
                    Tell tell = human ? Tell.None : tells[0];
                    if (!human) tells.RemoveAt(0);
                    Guests.Add(Create(tell));
                }
            }
            ScheduleBroadcasts();
        }

        // 특징 여덟 가지가 한 번씩 방송된다. 오늘 밤 나올 특징은 그 손님을 만나기 전에(늦어도 직전에) 나온다.
        void ScheduleBroadcasts()
        {
            var free = new List<int>();
            for (int i = 0; i < Guests.Count; i++) { free.Add(i); Broadcasts.Add(Tell.None); }
            var unused = new List<Tell>();
            foreach (Tell t in Enum.GetValues(typeof(Tell))) if (t != Tell.None) unused.Add(t);

            for (int i = 0; i < Guests.Count; i++)
            {
                Tell t = Guests[i].Tell;
                if (t == Tell.None) continue;
                int choices = 0;
                while (choices < free.Count && free[choices] <= i) choices++;
                int pick = rng.Next(choices);
                Broadcasts[free[pick]] = t;
                free.RemoveAt(pick);
                unused.Remove(t);
            }
            Shuffle(unused);
            for (int i = 0; i < free.Count; i++) Broadcasts[free[i]] = unused[i];
        }

        Hitchhiker Create(Tell tell)
        {
            // 한 바퀴 돌 때까지 같은 사연이 다시 나오지 않는다. WrongCar는 차 사연이어야 성립한다.
            if (stories.Count == 0) { stories.AddRange(Stories); Shuffle(stories); }
            Story story = tell == Tell.WrongCar ? Stories[0] : stories[0];
            stories.Remove(story);

            var h = new Hitchhiker { Tell = tell, Face = RandomFace() };
            int said = rng.Next(CarColors.Length);
            if (story.HasCar)
                h.RoadsideCar = tell == Tell.WrongCar ? (said + rng.Next(1, CarColors.Length)) % CarColors.Length : said;

            h.Answers = new[]
            {
                string.Format(story.From, CarColors[said]),
                Places[rng.Next(Places.Length)] + "요. 거기까지만 부탁해요.",
                story.Why, story.Company
            };
            if (story.HasCar) h.SaidCar = CarColors[said];
            if (tell == Tell.StoryBreaks) h.Lie = h.Answers[story.LieAt] = story.Lie;
            return h;
        }

        // 하룻밤에 같은 얼굴이 두 번 나오지 않게 한 바퀴를 다 쓴 뒤에 다시 섞는다.
        Face RandomFace()
        {
            if (faces.Count == 0) { for (int i = 0; i < Faces; i++) faces.Add(i); Shuffle(faces); }
            int who = faces[0];
            faces.RemoveAt(0);
            return new Face { Who = who };
        }

        public void Accept()
        {
            Passenger = Current;
            if (!Current.IsHuman) Missed.Add(Current);
            Index++;
        }

        public void BreakIn()
        {
            BrokeIn = true;
            Missed.Add(Current);
        }

        public void Refuse()
        {
            abandoned = Current.IsHuman ? Current : null;
            if (Current.IsHuman) HumansLeft++;
            Index++;
        }

        /// <summary>승객이 내린다. 사람은 요금을 내고, 아닌 것은 돈을 가져간다.</summary>
        public int DropOff()
        {
            if (Passenger == null) return 0;
            int before = Money;
            Money = Math.Max(0, Money + (Passenger.IsHuman ? Fare : -Fare));
            Passenger = null;
            return Money - before;
        }

        /// <summary>두고 온 사람. 다음 구간에서 한 번 더 마주친다.</summary>
        public Hitchhiker TakeAbandoned()
        {
            Hitchhiker h = abandoned;
            abandoned = null;
            return h;
        }

        public void Take() => Taken = true;

        public Ending Result => Taken ? Ending.Taken
            : Stranded ? Ending.OutOfGas
            : Arrived && Passenger == null ? Ending.Escaped : Ending.None;

        void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T tmp = list[i]; list[i] = list[j]; list[j] = tmp;
            }
        }
    }
}
