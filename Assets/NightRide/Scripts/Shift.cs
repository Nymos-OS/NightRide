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
        ThreeFingers,       // 창문을 내리면 손을 들어 보인다
        NoBreath,           // 추운 밤이라 사람은 입김이 난다
        MirrorShows,        // 거울에는 본모습이 비친다
        SlipsWhenStartled,  // 경적에 놀라면 잠깐 위장이 풀린다
        StoryBreaks,        // 대답끼리 모순된다
        WrongCar,           // 오는 길에 본 고장 난 차와 말이 다르다
        NeverBlinks,        // 눈을 한 번도 깜빡이지 않는다
        EyesGlow,           // 손전등을 끄면 눈이 어둠 속에서 붉게 빛난다
        LipsStill,          // 말을 하는데 입이 움직이지 않는다
        RadioStatic,        // 가까이 있으면 라디오와 계기판 불빛이 흔들린다
        KnowsTooMuch        // 말한 적 없는 것을 안다
    }

    /// <summary>누구의 모습인지. Person.Cast의 순서다.</summary>
    public struct Face
    {
        public int Who;
    }

    /// <summary>가끔 섞여 나오는 특별한 손님. 렙틸리언이 그 모습을 하고 나올 수도 있다.</summary>
    public enum Special
    {
        None,
        Hunter,             // 렙틸리언을 쫓는 사람. 내리면서 앞에 몇이나 남았는지 알려 준다
        Host,               // 심야 라디오 진행자. 지금 방송하는 목소리는 자기가 아니라고 한다
        LeftBehind          // 지난번 밤에 두고 온 사람
    }

    public sealed class Hitchhiker
    {
        public Special Special;
        public string Greeting = Lang.T("저기요, 좀 태워 주시겠어요?");   // 창문을 내리면 하는 말
        public string Thanks = Lang.T("감사합니다.");                      // 사람이 내리면서 하는 말
        public Tell Tell;
        public Face Face;
        public string[] Answers;             // Shift.Questions와 같은 순서
        public string Lie;                   // StoryBreaks는 앞뒤가 안 맞는 대답, KnowsTooMuch는 알 리 없는 말
        public string SaidCar;               // 고장 났다고 말한 차의 색
        public int RoadsideCar = -1;         // 만나기 전에 지나치는 고장 난 차의 색. 없으면 -1
        public bool IsHuman => Tell == Tell.None;
    }

    public enum Ending
    {
        None,
        Escaped,            // 탈출했지만 두고 온 사람이 있다
        EveryoneHome,       // 사람은 모두 태우고 렙틸리언은 하나도 태우지 않았다
        Followed,           // 탈출했지만 렙틸리언을 태운 적이 있다
        OutOfGas,
        Taken
    }
    public enum Stop { Guest, Station, StateLine }

    /// <summary>하룻밤의 손님 구성과 돈 계산. Unity에 의존하지 않는다.</summary>
    public sealed class Shift
    {
        public const int Fare = 20, Tank = 5, StartFuel = 4;

        /// <summary>기름 한 칸 값. 어려운 밤에는 두 번째 주유소까지 한 명도 놓치면 안 된다.</summary>
        public static int PriceOf(bool hard) => hard ? 7 : 5;

        // 한 구간을 달릴 때마다 연료 한 칸을 쓴다.
        static readonly Stop[] Route =
        {
            Stop.Guest, Stop.Guest, Stop.Guest, Stop.Station,
            Stop.Guest, Stop.Guest, Stop.Guest, Stop.Station,
            Stop.Guest, Stop.Guest, Stop.StateLine
        };
        // 주유소 사이 구간별 사람 수. 밤마다 하나를 고른다. 첫 손님은 항상 사람이고 나머지는 구간 안에서 섞는다.
        // 두 번째 주유소까지 사람이 셋이라, 한 명은 놓쳐도 되고 둘을 놓치면 기름이 떨어진다.
        static readonly int[][] Mixes =
        {
            new[] { 2, 1, 1 }, new[] { 2, 1, 2 }, new[] { 2, 1, 0 }, new[] { 3, 0, 1 }
        };
        static readonly int[] LegGuests = { 3, 3, 2 };

        public static readonly string[] Questions = { "어디서 왔어요?", "어디까지 가요?", "이 시간에 왜 여기 있어요?", "일행은 없어요?" };
        public static readonly string[] CarColors = { "빨간", "파란", "노란", "하얀", "초록" };
        static readonly string[] Places = { "솔트 크리크", "데드 호스 모텔", "윌로 스프링스", "올드 마인 로드", "트레일러 파크", "수몰된 마을 입구",
            "빅토리 댐", "카우보이 식당", "공동묘지 옆 정류장", "폐쇄된 비행장", "레드 메사", "세인트 메리 병원", "소금 공장", "13번 국도 갈림길" };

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
                Company = "동료들은 버스 타고 먼저 갔죠.", LieAt = 2, Lie = "그냥 서 있었어요. 광산은 20년 전에 닫았잖아요." },
            new Story { HasCar = true, From = "오는 길에 {0} 차 있었죠? 제 차인데 타이어가 터졌어요.", Why = "예비 타이어가 없어서 도움을 구하러 나왔어요.",
                Company = "혼자예요. 차에 남은 사람도 없어요.", LieAt = 2, Lie = "버스에서 막 내렸어요. 저는 차가 없거든요." },
            new Story { HasCar = true, From = "저쪽에 세워 둔 {0} 차요. 기름이 떨어졌어요.", Why = "주유소까지 걸어가려고 했는데 너무 머네요.",
                Company = "강아지가 있었는데 문을 열자마자 도망갔어요.", LieAt = 3, Lie = "혼자 기차 타고 왔어요. 운전은 안 하고요." },
            new Story { From = "교회 모임에서요. 끝나고 걸어가는 길이에요.", Why = "태워 주기로 한 목사님이 먼저 가 버리셨어요.",
                Company = "교회 사람들은 다 집에 갔어요.", LieAt = 2, Lie = "길을 잃었어요. 교회는 평생 가 본 적이 없고요." },
            new Story { From = "기지에서요. 사흘 휴가를 받았어요.", Why = "군용 버스가 여기까지만 오더라고요.",
                Company = "부대 동기들은 반대쪽으로 갔어요.", LieAt = 3, Lie = "혼자예요. 군대는 근처에도 안 가 봤어요." },
            new Story { From = "로데오 대회에서요. 말에서 떨어져서 졌어요.", Why = "상금을 못 탔으니 버스비도 없죠.",
                Company = "팀은 저만 두고 다음 도시로 떠났어요.", LieAt = 2, Lie = "우승하고 상금으로 놀러 가는 길이에요." },
            new Story { From = "라스베이거스에서요. 도박으로 거의 다 잃었어요.", Why = "차까지 잡혔거든요. 차비만 겨우 남았어요.",
                Company = "친구는 아직 카지노에 있어요.", LieAt = 3, Lie = "혼자예요. 도박은 한 번도 해 본 적 없고요." },
            new Story { From = "병원에서요. 간호사인데 이제 퇴근해요.", Why = "제 차가 정비소에 있어서 걸어가던 중이에요.",
                Company = "다른 간호사들은 아침까지 근무예요.", LieAt = 3, Lie = "같이 일하는 사람은 없어요. 저는 직업이 없거든요." },
            new Story { From = "캠핑장에서요. 텐트가 바람에 날아갔어요.", Why = "밤새 밖에서 떨 수는 없잖아요.",
                Company = "같이 온 형은 텐트를 찾으러 갔어요.", LieAt = 2, Lie = "산책 나왔어요. 캠핑은 싫어해서 해 본 적이 없어요." },
            new Story { From = "사막에서 화석을 캤어요. 대학 조사단이에요.", Why = "지프가 저만 빼놓고 철수해 버렸어요.",
                Company = "조사단은 다섯 명인데 다 가 버렸죠.", LieAt = 3, Lie = "조사단이라니요? 저 혼자 놀러 온 건데요." },
            new Story { From = "동생 결혼식에서요. 너무 늦게까지 있었네요.", Why = "데려다준다던 사촌이 취해서 뻗었어요.",
                Company = "가족들은 다 예식장에 남았어요.", LieAt = 3, Lie = "저는 외동이에요. 친척도 한 명 없고요." },
            new Story { From = "언덕 위에서요. 망원경으로 별을 보고 있었어요.", Why = "발목을 삐어서 집까지 못 걷겠어요.",
                Company = "별은 원래 혼자 보는 거예요.", LieAt = 2, Lie = "종일 지하실에 있다가 나왔어요. 밤하늘은 무서워서 안 봐요." },
            new Story { From = "교도소에서요. 오늘 형기를 마치고 나왔어요.", Why = "마중 오기로 한 사람이 안 왔어요.",
                Company = "혼자예요. 다들 저를 피하니까요.", LieAt = 2, Lie = "경찰을 피해 숨어 있었어요. 저는 한 번도 안 잡혔거든요." }
        };

        // 플레이어가 한 번도 말하지 않은 것. 원래 대답 뒤에 붙는다.
        static readonly string[] Secrets =
        {
            "주 경계까지 가는 거죠? 말 안 해도 알아요.", "방금 저를 두고 갈까 생각했죠?", "기름값이 모자라서 사람을 태우는 거잖아요.",
            "라디오에서 저희 조심하라고 했죠?", "혼자 운전한 지 오래됐네요. 외롭죠?"
        };

        // 특별 손님의 대답. 순서는 Questions와 같다.
        static readonly string[] HunterAnswers = { "놈들을 따라왔소. 사흘째 이 도로만 돌고 있지.", "놈들이 내리는 데까지. 없으면 주 경계까지.",
            "그쪽은 사람 맞소? 눈 좀 크게 떠 보시오.", "동료가 하나 있었지. 놈이 그 얼굴을 하고 떠나기 전까지는." };
        static readonly string[] HostAnswers = { "방송국에서요. AM 780 아시죠? 제가 그 진행자예요.", "송신탑요. 거기까지만 부탁해요.",
            "지금 라디오에 나오는 사람이 제가 아니거든요. 확인하러 가요.", "혼자예요. 방송국에 아무도 없었어요. 불만 켜져 있고." };
        static readonly string[] LeftBehindAnswers = { "여기서요. 어젯밤에도 여기 서 있었어요.", "어디든요. 이번에는 태워 주실 거죠?",
            "어제 어떤 트럭이 저를 보고도 그냥 갔거든요. 딱 이런 트럭이었어요.", "혼자예요. 어젯밤부터 계속." };

        readonly Random rng;
        readonly List<Story> stories = new List<Story>();
        const int Faces = 10;                // Person.Cast의 인원
        readonly List<int> faces = new List<int>();
        public readonly List<Hitchhiker> Guests = new List<Hitchhiker>();
        /// <summary>각 손님을 만나기 직전 라디오에서 다루는 특징. 누가 그런지는 말하지 않는다.</summary>
        public readonly List<Tell> Broadcasts = new List<Tell>();
        public readonly bool Hard;
        public int FuelPrice => PriceOf(Hard);
        /// <summary>오늘 밤 손님으로 나오지 않는 얼굴.</summary>
        public Face Stranger => new Face { Who = faces[0] };
        /// <summary>마지막으로 돌려보낸 렙틸리언. 없으면 null.</summary>
        public Hitchhiker TurnedAway { get; private set; }
        /// <summary>라디오 진행자를 무사히 태워다 주었다.</summary>
        public bool HostReturned { get; private set; }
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

        /// <summary>leftBehind는 지난번 밤에 두고 온 사람의 얼굴 번호. 없으면 -1.</summary>
        public Shift(int seed, bool hard = false, int leftBehind = -1)
        {
            rng = new Random(seed);
            Hard = hard;
            Special special = leftBehind >= 0 && rng.Next(100) < 60 ? Special.LeftBehind
                : rng.Next(100) >= 35 ? Special.None
                : rng.Next(2) == 0 ? Special.Hunter : Special.Host;
            var tells = new List<Tell>();
            foreach (Tell t in Enum.GetValues(typeof(Tell))) if (t != Tell.None) tells.Add(t);
            if (special == Special.LeftBehind) tells.Remove(Tell.KnowsTooMuch);
            Shuffle(tells);

            int[] mix = Mixes[rng.Next(Mixes.Length)];
            for (int leg = 0; leg < mix.Length; leg++)
            {
                var humans = new List<bool>();
                for (int i = 0; i < LegGuests[leg]; i++) humans.Add(i < mix[leg]);
                // 보통 밤의 첫 손님은 항상 사람이다.
                bool gentle = leg == 0 && !hard;
                if (gentle) humans.RemoveAt(0);
                Shuffle(humans);
                if (gentle) humans.Insert(0, true);
                foreach (bool human in humans)
                {
                    Tell tell = human ? Tell.None : tells[0];
                    if (!human) tells.RemoveAt(0);
                    Guests.Add(Create(tell));
                }
            }
            if (special != Special.None) Dress(special, leftBehind);
            ScheduleBroadcasts(special);
        }

        // 손님 하나를 골라 특별 손님으로 바꾼다. 사람인지 아닌지와 단서는 그대로 둔다.
        void Dress(Special special, int leftBehind)
        {
            // 대답이 단서인 손님은 대답을 바꿀 수 없다.
            List<Hitchhiker> free = Guests.FindAll(g => g != Guests[0] && g.RoadsideCar < 0
                && g.Tell != Tell.StoryBreaks && g.Tell != Tell.KnowsTooMuch);
            if (free.Count == 0) return;
            Hitchhiker h = free[rng.Next(free.Count)];
            h.Special = special;
            string[] answers = special == Special.Hunter ? HunterAnswers : special == Special.Host ? HostAnswers : LeftBehindAnswers;
            for (int i = 0; i < answers.Length; i++) h.Answers[i] = Lang.T(answers[i]);
            if (special == Special.Hunter) h.Greeting = Lang.T("먼저 그쪽 얼굴부터 봅시다.");
            if (special == Special.Host)
            {
                h.Greeting = Lang.T("제 목소리, 어디서 들어 보셨죠?");
                h.Thanks = Lang.T("고마워요. 다음에 나오는 목소리는 진짜 저예요.");
            }
            if (special != Special.LeftBehind) return;
            h.Greeting = Lang.T("또 만났네요.");
            h.Thanks = Lang.T("이번에는 안 두고 가셨네요.");
            // 그 얼굴을 쓰던 손님이나 남은 얼굴과 맞바꾼다.
            Hitchhiker same = Guests.Find(g => g.Face.Who == leftBehind);
            if (same != null) same.Face = h.Face;
            else if (faces.Remove(leftBehind)) faces.Add(h.Face.Who);
            h.Face = new Face { Who = leftBehind };
        }

        // 손님 수만큼 서로 다른 특징이 방송된다. 오늘 밤 나올 특징은 그 손님을 만나기 전에(늦어도 직전에) 나오고, 나머지는 허탕이다.
        void ScheduleBroadcasts(Special special)
        {
            var free = new List<int>();
            for (int i = 0; i < Guests.Count; i++) { free.Add(i); Broadcasts.Add(Tell.None); }
            var unused = new List<Tell>();
            foreach (Tell t in Enum.GetValues(typeof(Tell))) if (t != Tell.None) unused.Add(t);
            // 두고 온 사람은 트럭을 알아본다. 그런 밤에 '사정을 다 안다'는 제보가 나오면 억울하게 의심받는다.
            if (special == Special.LeftBehind) unused.Remove(Tell.KnowsTooMuch);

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
            Story story = stories[0];
            if (tell == Tell.WrongCar && !story.HasCar)
                story = stories.Find(s => s.HasCar) ?? Stories[0];
            stories.Remove(story);

            var h = new Hitchhiker { Tell = tell, Face = RandomFace() };
            int said = rng.Next(CarColors.Length);
            if (story.HasCar)
            {
                h.RoadsideCar = said;
                // 밤에 헷갈리는 짝(파랑과 초록, 노랑과 하양)은 거짓말에 쓰지 않는다.
                if (tell == Tell.WrongCar)
                    while (h.RoadsideCar == said || h.RoadsideCar + said == 5) h.RoadsideCar = rng.Next(CarColors.Length);
            }

            h.Answers = new[]
            {
                Lang.T(story.From, Lang.T(CarColors[said])),
                Lang.T("{0}요. 거기까지만 부탁해요.", Lang.T(Places[rng.Next(Places.Length)])),
                Lang.T(story.Why), Lang.T(story.Company)
            };
            if (story.HasCar) h.SaidCar = Lang.T(CarColors[said]);
            if (tell == Tell.StoryBreaks) h.Lie = h.Answers[story.LieAt] = Lang.T(story.Lie);
            if (tell == Tell.KnowsTooMuch)
            {
                h.Lie = Lang.T(Secrets[rng.Next(Secrets.Length)]);
                h.Answers[rng.Next(h.Answers.Length)] += " " + h.Lie;
            }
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
            else TurnedAway = Current;
            Index++;
        }

        /// <summary>승객이 내린다. 사람은 요금을 내고, 아닌 것은 돈을 가져간다.</summary>
        public int DropOff()
        {
            if (Passenger == null) return 0;
            int before = Money;
            if (Passenger.IsHuman && Passenger.Special == Special.Host) HostReturned = true;
            Money = Math.Max(0, Money + (Passenger.IsHuman ? Fare : -Fare));
            Passenger = null;
            return Money - before;
        }

        /// <summary>아직 만나지 않은 렙틸리언의 수.</summary>
        public int ReptiliansAhead
        {
            get
            {
                int n = 0;
                for (int i = Index; i < Guests.Count; i++) if (!Guests[i].IsHuman) n++;
                return n;
            }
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
            : !Arrived || Passenger != null ? Ending.None
            : Missed.Count > 0 ? Ending.Followed
            : HumansLeft == 0 ? Ending.EveryoneHome : Ending.Escaped;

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
