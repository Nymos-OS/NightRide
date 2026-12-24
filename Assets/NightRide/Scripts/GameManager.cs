using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NightRide
{
    /// <summary>빈 씬의 오브젝트 하나에 붙이면 나머지는 실행할 때 전부 생성된다.</summary>
    public sealed class GameManager : MonoBehaviour
    {
        [Header("밸런스")]
        [SerializeField] float driveTime = 13f;
        [SerializeField] float speed = 17f;
        [Tooltip("거울을 보지 않을 때 침대칸의 것이 끝까지 다가오는 데 걸리는 시간(초)")]
        [SerializeField] float creepTime = 6.5f;
        [Tooltip("사람이 기다려 주는 시간(초). 지나면 떠난다.")]
        [SerializeField] float patience = 60f;
        [Tooltip("창문을 연 채로 사람이 아닌 것을 상대할 수 있는 시간(초)")]
        [SerializeField] float openWindowLimit = 35f;
        [Tooltip("같은 밤을 다시 보고 싶을 때 지정. 0이면 매번 다르다.")]
        [SerializeField] int seed = 0;

        const float StopTime = 3.5f, EncounterChance = 0.65f;

        Kit kit;
        Car car;
        Road road;
        Shift shift;
        Camera cam;
        Look look;
        Light flashlight;
        Mixer mixer;
        SoundBank sounds;
        Person atWindow, inBack;
        Station station;
        Transform scene;                     // 도로 위에 잠깐 세우는 것들. 타이틀로 돌아가면 통째로 지운다.
        PauseMenu menu;
        readonly List<RoadEvent> events = new List<RoadEvent>();
        bool hard;

        float yaw, pitch, shake, creep, lean;
        [System.NonSerialized] HudState hud = new HudState();

        void Awake()
        {
            // 플레이 모드에 들어갈 때 씬을 다시 불러오지 않는 설정에서도 처음 상태로 시작한다.
            Ui.Reset();
            LoadLanguages();
            hud = new HudState();
            shift = null;
            yaw = pitch = shake = creep = lean = 0f;
            hard = false;
            Settings.Load();

            kit = new Kit();
            mixer = Mixer.Build(transform);
            sounds = mixer.Bank;
            road = Road.Build(kit);
            car = Car.Build(kit);

            cam = new GameObject("Player Camera").AddComponent<Camera>();
            cam.gameObject.AddComponent<AudioListener>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 130f;
            cam.cullingMask = ~(1 << Car.MirrorOnlyLayer);

            flashlight = Kit.AddLight(LightType.Spot, cam.transform, new Vector3(0.14f, -0.08f, 0), new Color(1f, 0.96f, 0.86f), 3f, 14f);
            flashlight.spotAngle = 38f;
            flashlight.innerSpotAngle = 12f;
            flashlight.shadows = LightShadows.Soft;
            flashlight.enabled = false;

            look = new Look(cam);
            menu = PauseMenu.Build(gameObject, mixer, () => hud.Screen, BackToTitle);
        }

        // 0번은 한국어 원문이고, 나머지는 Resources/Text의 번역 파일이다.
        const string LanguageKey = "NightRide.Language", Korean = "ko";
        TextAsset[] translations;
        string[] languageNames;
        int language;

        string LanguageCode => language == 0 ? Korean : translations[language - 1].name;

        void LoadLanguages()
        {
            translations = Resources.LoadAll<TextAsset>("Text");
            languageNames = new string[translations.Length + 1];
            languageNames[0] = "한국어";
            for (int i = 0; i < translations.Length; i++) languageNames[i + 1] = Lang.NameOf(translations[i].text);

            // 처음 켤 때는 컴퓨터 언어를 따르고, 한국어가 아니면 영어로 시작한다.
            string wanted = PlayerPrefs.GetString(LanguageKey, Application.systemLanguage == SystemLanguage.Korean ? Korean : "en");
            SetLanguage(System.Array.FindIndex(translations, t => t.name == wanted) + 1);
        }

        void SetLanguage(int index)
        {
            language = index;
            Lang.Use(index == 0 ? null : translations[index - 1].text);
        }

        void Start() => StartCoroutine(Run());

        void BackToTitle()
        {
            StopAllCoroutines();
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            while (true)
            {
                shift = null;
                ResetNight();
                yield return Intro();
                shift = new Shift(seed != 0 ? seed : System.Environment.TickCount, hard, Records.LeftBehind);
                events.Clear();
                foreach (RoadEvent e in System.Enum.GetValues(typeof(RoadEvent))) events.Insert(Random.Range(0, events.Count + 1), e);
                while (shift.Result == Ending.None)
                {
                    if (!shift.StartDrive()) break;
                    yield return Drive();
                    if (shift.Taken) break;
                    Stop stop = shift.Arrive();
                    yield return Arrive(stop);
                    if (stop == Stop.Guest) yield return Inspect();
                    else if (stop == Stop.Station) yield return Refuel();
                }
                yield return Finish(shift.Result);
            }
        }

        // 밤이 어디에서 끊겼든 처음 상태로 되돌린다.
        void ResetNight()
        {
            if (inBack != null) Destroy(inBack.gameObject);
            if (scene != null) Destroy(scene.gameObject);
            inBack = atWindow = null;
            station = null;
            scene = Kit.Group("Tonight", null, Vector3.zero);
            flashlight.enabled = false;
            car.Steady();
            car.SetDome(false);
            car.SetHeadlights(true);
            car.SetWindow(0f);
            mixer.ResetNight();
            shake = creep = lean = 0f;
        }

        IEnumerator Intro()
        {
            look.SetDawn(0f);
            // 어두운 도로를 천천히 달리는 장면을 배경으로 깐다.
            if (!Records.HardUnlocked) hard = false;
            hud = new HudState { Black = 0.55f, Languages = languageNames, Language = language, Hard = hard, HardUnlocked = Records.HardUnlocked, HardCleared = Records.HardCleared };
            foreach (Ending e in Records.All) hud.Endings.Add(new KeyValuePair<Ending, bool>(e, Records.Seen(e)));
            mixer.Speed = 0.4f;
            yield return null;
            PauseMenu.ShowCursor(true);
            yaw = pitch = 0f;
            while (!PlayerInput.Accept && !(PlayerInput.Click && hud.Pointed == TitleButton.Start))
            {
                // 메뉴가 열려 있는 동안에는 뒤의 버튼이 가려진다.
                TitleButton clicked = PlayerInput.Click && !menu.Open ? hud.Pointed : TitleButton.None;
                if (clicked == TitleButton.Settings)
                {
                    menu.Show();
                    mixer.PlayMenu(sounds.Click);
                }
                if (clicked == TitleButton.Night && hard != (hud.PointedIndex == 1))
                {
                    hud.Hard = hard = !hard;
                    mixer.Play(sounds.Click);
                }
                if (clicked == TitleButton.Language && hud.PointedIndex != language)
                {
                    SetLanguage(hud.PointedIndex);
                    PlayerPrefs.SetString(LanguageKey, LanguageCode);
                    PlayerPrefs.Save();
                    hud.Language = language;
                    mixer.Play(sounds.Click);
                }
                road.Advance(speed * 0.4f * Time.deltaTime);
                yield return null;
            }
            PauseMenu.ShowCursor(false);
            mixer.Play(sounds.Click);
            hud.Screen = HudScreen.Play;
            yield return Tween(1.2f, p => hud.Black = 0.55f * (1f - p));
        }

        // 실제로 전해지는 렙틸리언 목격담과 음모론을 제보 형식으로 옮겼다. 확인 방법은 말하지 않는다.
        static string Rumor(Tell tell)
        {
            string[] calls = Calls(tell);
            return Lang.T(calls[Random.Range(0, calls.Length)]);
        }

        static string[] Calls(Tell tell)
        {
            switch (tell)
            {
                case Tell.SidewaysBlink: return new[] { "'눈꺼풀이 위아래가 아니라 옆에서 닫혔어요. 분명히 봤습니다.'", "'눈 위로 뿌연 막이 옆으로 지나갔어요. 악어처럼요.'" };
                case Tell.SlitPupils: return new[] { "'빛이 닿으니까 동공이 세로로 쭉 갈라지더라고요. 뱀처럼요.'", "'차 불빛을 받더니 눈이 노랗게 변하면서 고양이 눈이 됐어요.'" };
                case Tell.ThreeFingers: return new[] { "'늪에서 제 차에 올라탄 놈은 손가락이 세 개였습니다.'", "'차 지붕에 긁힌 자국이 났는데, 전부 세 줄이었어요.'" };
                case Tell.NoBreath: return new[] { "'그것들은 피가 차갑습니다. 몸에 온기라는 게 없어요.'", "'그 추운 밤에 제 입김만 났어요. 그 사람은 아니었고요.'" };
                case Tell.MirrorShows: return new[] { "'사람 눈은 속여도 거울이랑 카메라는 못 속인답니다.'", "'사진을 현상했더니 제 옆에 사람이 아닌 게 찍혀 있었어요.'" };
                case Tell.SlipsWhenStartled: return new[] { "'깜짝 놀라면 가죽이 풀려요. 아주 잠깐, 살갗이 초록색이 됩니다.'", "'천둥이 치는 순간 얼굴이 바뀌었어요. 눈 깜짝할 새 돌아왔지만요.'" };
                case Tell.StoryBreaks: return new[] { "'말은 그럴듯한데 감정이 없어요. 오래 얘기하면 앞뒤가 틀어집니다.'", "'질문을 여러 개 해 보세요. 외운 이야기라서 금방 꼬입니다.'" };
                case Tell.WrongCar: return new[] { "'길에서 본 걸로 사연을 꾸며내요. 그런데 색을 자꾸 틀리더군요.'", "'그것들은 색을 우리처럼 못 봐요. 빨간색을 파란색이라고 하더라니까요.'" };
                case Tell.NeverBlinks: return new[] { "'한참을 쳐다보는데 눈을 한 번도 안 감더라고요.'", "'그 눈을 보고 있으면 몸이 굳어요. 절대 깜빡이질 않거든요.'" };
                case Tell.EyesGlow: return new[] { "'불을 끄니까 어둠 속에 빨간 눈 두 개가 떠 있었습니다.'", "'밝을 때는 멀쩡했어요. 캄캄해지니까 눈이 빛나더군요.'" };
                case Tell.LipsStill: return new[] { "'목소리가 들리는데 입은 다물고 있었어요. 머릿속에 대고 말한 겁니다.'", "'대답은 하는데 입술이 안 움직여요. 저는 그걸 나중에야 깨달았죠.'" };
                case Tell.RadioStatic: return new[] { "'그게 다가오니까 라디오가 지직거리고 계기판 불이 껌뻑였어요.'", "'옆에 서 있기만 해도 전기가 이상해집니다. 불빛부터 흔들려요.'" };
                case Tell.KnowsTooMuch: return new[] { "'말한 적도 없는데 제 사정을 다 알고 있었어요.'", "'생각을 읽습니다. 제가 막 떠올린 걸 먼저 말하더라고요.'" };
                default: return new[] { "" };
            }
        }

        // 첫 주유소로 가는 길에는 항상 이 제보가 나온다. 룸미러 규칙의 은근한 힌트다.
        const string MirrorStory = "'룸미러로 눈이 마주쳤는데, 그놈이 숨도 안 쉬고 가만히 있더라고요. 제가 앞을 볼 때까지요.'";

        const string HostStory = "'AM 780입니다. 조금 전까지 누가 제 자리에 앉아 있었네요. 태워 주신 기사님, 고맙습니다.'";

        static readonly string[] Interludes =
        {
            "'1934년에 로스앤젤레스 지하를 판 사람이 있어요. 도마뱀 인간의 도시를 찾겠다고요.'",
            "'67년 네브래스카의 그 경찰관 기억하십니까? 날개 달린 뱀 문장을 봤다던.'",
            "'제보자분, 듣고 계십니까? ...끊어졌네요. 다음 전화 받겠습니다.'",
            "'헨더슨에서는 창밖에 금색 눈이 서 있었답니다. 여기서 멀지 않죠.'",
            "'이 번호로 자꾸 숨소리만 내는 분, 이제 그만 전화하세요.'",
            "'오늘 밤 기온이 영하로 떨어집니다. 갓길에 서 계신 분들, 조심하십시오.'",
            "'어떤 분이 물으셨어요. 왜 하필 히치하이커냐고요. 차가 따뜻하니까요.'",
            "'방금 95번 도로에서 전화가 왔습니다. 태운 사람이 사라졌답니다.'"
        };

        /// <summary>이번 구간에서 벌어질 일을 고른다. 첫 구간과 두고 온 사람이 다시 나오는 구간에는 없다.</summary>
        Encounter PickEncounter(bool ghostAhead, bool shoulderTaken)
        {
            if (shift.Index == 0 || ghostAhead || Random.value > EncounterChance) return null;
            int i = events.FindIndex(e => !shoulderTaken || !Encounter.NeedsShoulder(e));
            if (i < 0) return null;
            RoadEvent picked = events[i];
            events.RemoveAt(i);
            Face face = shift.TurnedAway != null && picked == RoadEvent.SamePerson ? shift.TurnedAway.Face : shift.Stranger;
            return new Encounter(picked, kit, car, mixer, scene, face);
        }

        IEnumerator Drive()
        {
            Hitchhiker guest = shift.Passenger;
            bool monster = guest != null && !guest.IsHuman;
            // 라디오는 특징만 말한다. 고장 난 차와 두고 온 사람은 길에서 직접 봐야 한다.
            Hitchhiker left = shift.TakeAbandoned();
            int brokenCar = shift.Next == Stop.Guest ? shift.Current.RoadsideCar : -1;
            Transform carAhead = null, ghost = null;
            string broadcast, heard = null;
            if (shift.Next == Stop.Guest)
            {
                broadcast = Rumor(shift.Broadcasts[shift.Index]);
                heard = broadcast;
            }
            else broadcast = Lang.T(shift.Index <= 3 ? MirrorStory : shift.HostReturned ? HostStory : Interludes[Random.Range(0, Interludes.Length)]);
            Encounter encounter = PickEncounter(left != null, brokenCar >= 0);
            creep = 0f;
            bool ghostSeen = false;
            float creakAt = -1f;

            for (float t = 0f; t < driveTime; t += Time.deltaTime)
            {
                float ramp = Mathf.Clamp01(t / 2.5f);
                float moved = speed * ramp * Time.deltaTime;
                road.Advance(moved);
                if (brokenCar >= 0 && carAhead == null && t > 3.5f) carAhead = Road.BrokenCar(kit, scene, brokenCar, 75f);
                if (left != null && ghost == null && t > 6.5f)
                {
                    // 분명히 뒤에 두고 왔는데, 앞에 서 있다.
                    Person p = Person.Build(kit, scene, left.Face, Tell.None, Person.Pose.Stand);
                    p.Shine(true);
                    ghost = p.transform;
                    ghost.position = new Vector3(2.7f, p.Height - 0.115f, 75f);
                }
                if (carAhead != null) carAhead.position += Vector3.back * moved;
                if (ghost != null)
                {
                    ghost.position += Vector3.back * moved;
                    if (!ghostSeen && ghost.position.z < 45f)
                    {
                        ghostSeen = true;
                        mixer.Play(sounds.Sting, 0.7f);
                    }
                }
                mixer.Speed = ramp;
                encounter?.Step(t, moved);
                shake = 0.0025f * ramp + (encounter?.Shake ?? 0f);

                hud.Radio = t < 1.5f || t > 8f ? "" : broadcast;
                hud.RadioTime = t - 1.5f;
                if (encounter != null && encounter.Radio != "")
                {
                    hud.Radio = encounter.Radio;
                    hud.RadioTime = encounter.RadioTime;
                }
                mixer.Interference = encounter?.Interference ?? 0f;
                hud.Line = encounter?.Line ?? "";
                if (heard != null && t > 5f)
                {
                    hud.Notes.Add(heard);
                    heard = null;
                }
                mixer.OnAir = hud.Radio != "";

                if (monster)
                {
                    creep = Mathf.Clamp01(creep + (WatchingMirror ? -0.05f : 1f / (creepTime * Haste)) * Time.deltaTime);
                    PlaceBackPassenger();
                    mixer.Dread = Mathf.Max(0.01f, creep);
                    // 규칙은 말해 주지 않는다. 룸미러를 보는 동안 숨소리가 끊기는 것으로 알아채게 한다.
                    mixer.HoldsBreath = WatchingMirror;
                    if (creakAt < 0f && creep > 0.12f) creakAt = t;
                    if (hud.Line == "" && creakAt >= 0f && t < creakAt + 2.5f) hud.Line = Lang.T("(뒤에서 시트가 삐걱거린다.)");
                    if (creep >= 1f) break;
                }
                yield return null;
            }
            mixer.Dread = 0f;
            mixer.HoldsBreath = false;
            mixer.OnAir = false;
            mixer.Interference = 0f;
            encounter?.End();
            hud.Radio = hud.Line = "";
            if (carAhead != null) Destroy(carAhead.gameObject);
            if (ghost != null) Destroy(ghost.gameObject);
            if (creep >= 1f) yield return Caught();
        }

        // 어려운 밤에는 모든 제한 시간이 짧아진다.
        float Haste => hard ? 0.77f : 1f;

        bool WatchingMirror => Vector3.Angle(cam.transform.forward, Car.Mirror - Car.Eye) < 15f;

        void PlaceBackPassenger()
        {
            // 침대칸에서 앞좌석 사이로 몸을 내민다. 머리도 조금씩 기운다.
            Vector3 near = new Vector3(0.05f, 2.12f, -0.42f);
            inBack.transform.localPosition = Vector3.Lerp(Car.BackSeat, near, creep * creep);
            inBack.transform.localRotation = Quaternion.Euler(0, 180f, 35f * creep);
            inBack.Shine(creep > 0.35f);
        }

        IEnumerator Arrive(Stop stop)
        {
            // 다음 히치하이커가 전조등 안으로 들어오며 차가 멈춘다.
            const float distance = 30f;
            Transform spot = Kit.Group("StopPoint", scene, new Vector3(0, 0, distance));
            if (stop == Stop.Station)
            {
                road.ClearRightSide(distance - 8f, distance + 14f);
                station = Station.Build(kit, spot, shift.Index > 3);
            }
            if (stop == Stop.Guest)
            {
                Hitchhiker h = shift.Current;
                atWindow = Person.Build(kit, spot, h.Face, h.Tell, Person.Pose.Thumb);
                atWindow.Subtle = hard;
                atWindow.transform.localPosition = new Vector3(2.7f, atWindow.Height - 0.115f, 1.2f);
            }
            float before = 0f;
            if (stop != Stop.StateLine) mixer.PlayOutside(sounds.Gravel, 0.9f);
            mixer.AtStation = stop == Stop.Station;
            yield return Tween(StopTime, p =>
            {
                float d = distance * (1f - (1f - p) * (1f - p));
                road.Advance(d - before);
                before = d;
                spot.localPosition = new Vector3(0, 0, distance - d);
                mixer.Speed = 1f - p;
                shake = 0.0025f * (1f - p);
            });

            mixer.Play(sounds.Brake, 0.8f);
            if (stop == Stop.StateLine) Destroy(spot.gameObject);
            if (shift.Passenger != null) yield return LetOut();
        }

        IEnumerator LetOut()
        {
            bool human = shift.Passenger.IsHuman;
            string thanks = shift.Passenger.Thanks;
            if (shift.Passenger.Special == Special.Hunter)
                thanks = shift.ReptiliansAhead == 0 ? Lang.T("이 앞은 깨끗하오. 오늘은 더 없소.") : Lang.T("이 앞에 사람 아닌 게 {0} 더 서 있소.", shift.ReptiliansAhead);
            int change = shift.DropOff();
            mixer.PlayAtDoor(sounds.Door);
            Destroy(inBack.gameObject);
            if (human) mixer.Play(sounds.Coin);
            hud.Line = human ? Lang.T("\"{0}\" 기름값으로 ${1}를 받았다.", thanks, change)
                : change < 0 ? Lang.T("침대칸이 비어 있다. 젖은 비늘 몇 장이 남아 있고, ${0}가 사라졌다.", -change)
                : Lang.T("침대칸이 비어 있다. 젖은 비늘 몇 장만 남아 있다.");
            yield return new WaitForSeconds(thanks.Length > 12 ? 4.5f : 3f);
            hud.Line = "";
        }

        IEnumerator Refuel()
        {
            hud.Refueling = true;
            mixer.Running = false;           // 주유하는 동안 시동을 끈다. 형광등 소리와 바람만 남는다.
            yield return null;
            while (!PlayerInput.Accept)
            {
                if (PlayerInput.Pump)
                {
                    if (shift.BuyFuel())
                    {
                        mixer.Play(sounds.Pump, 0.8f);
                        if (station.HideWatcher()) mixer.Play(sounds.Sting, 0.5f);
                        hud.Line = "";
                    }
                    else hud.Line = shift.Fuel >= Shift.Tank ? Lang.T("연료통이 가득 찼다.") : Lang.T("돈이 모자란다.");
                }
                yield return null;
            }
            hud.Refueling = false;
            mixer.AtStation = false;
            mixer.Play(sounds.Ignition, 0.7f);
            mixer.Running = true;
            hud.Line = "";
            Transform spot = station.transform.parent;
            yield return LeaveBehind(spot, 40f, 3f);
        }

        // 멈춰 있던 지점을 뒤로 흘려보내며 출발한다.
        IEnumerator LeaveBehind(Transform spot, float distance, float seconds)
        {
            float before = 0f;
            yield return Tween(seconds, p =>
            {
                float d = distance * p * p;
                road.Advance(d - before);
                before = d;
                spot.localPosition = new Vector3(0, 0, -d);
                mixer.Speed = p;
            });
            Destroy(spot.gameObject);
        }

        IEnumerator Inspect()
        {
            Hitchhiker h = shift.Current;
            Vector3 from = atWindow.transform.position;
            Quaternion turned = Quaternion.Euler(0, 90f, 0);
            // 문 앞까지 걸어와 높은 창문을 올려다본다.
            Vector3 outside = Car.OutsideFace(atWindow.Height);
            atWindow.Take(Person.Pose.Stand);
            mixer.PlayOutside(sounds.Steps);
            yield return Tween(1.6f, p =>
            {
                atWindow.transform.position = Vector3.Lerp(from, outside, Mathf.SmoothStep(0, 1, p));
                atWindow.transform.rotation = Quaternion.Slerp(Quaternion.identity, turned, p * 1.5f);
                if (p > 0.6f) atWindow.Take(Person.Pose.Look);
            });
            hud.Line = Lang.T("(문짝을 두드리고 올려다본다.)");
            if (atWindow.Breathes) Breath.Attach(kit, atWindow.transform, hard ? 0.5f : 1f);
            mixer.PlayAtDoor(sounds.Knock);
            hud.Inspecting = true;
            hud.Honked = false;
            System.Array.Clear(hud.Asked, 0, hud.Asked.Length);

            float waited = 0f, openFor = 0f, window = 0f, openedAt = 0f;
            float limit = openWindowLimit * Haste, stays = patience * Haste;
            int honks = 0;
            bool warned = false, leaves = false;
            bool? accept = null;
            while (accept == null)
            {
                yield return null;
                waited += Time.deltaTime;

                if (PlayerInput.Flashlight)
                {
                    hud.LightOn = flashlight.enabled = !flashlight.enabled;
                    mixer.Play(sounds.Click);
                }
                Vector3 toFace = atWindow.transform.position - cam.transform.position;
                atWindow.SetLit(flashlight.enabled && Vector3.Angle(cam.transform.forward, toFace) < 11f);
                if (h.Tell == Tell.EyesGlow) atWindow.Shine(!flashlight.enabled, Person.RedShine);
                if (h.Tell == Tell.RadioStatic)
                    mixer.Interference = car.Flicker(hard ? 0.5f : 1f);

                if (PlayerInput.Window)
                {
                    hud.WindowOpen = !hud.WindowOpen;
                    mixer.PlayAtDoor(sounds.Crank);
                    mixer.WindowOpen = hud.WindowOpen;
                    openedAt = waited;
                    atWindow.Take(hud.WindowOpen ? Person.Pose.Wave : Person.Pose.Look);
                    hud.Line = hud.WindowOpen ? "\"" + h.Greeting + "\"" : "";
                    atWindow.Talk(hud.WindowOpen ? 1.4f : 0f);
                }
                window = Mathf.MoveTowards(window, hud.WindowOpen ? 1f : 0f, Time.deltaTime / 0.6f);
                car.SetWindow(window);
                // 어려운 밤에는 손을 금방 내린다.
                if (hard && hud.WindowOpen && waited > openedAt + 2.2f) atWindow.Take(Person.Pose.Look);

                int q = PlayerInput.Question;
                if (q >= 0 && hud.WindowOpen) hud.Asked[q] = true;
                if (q >= 0 && hud.WindowOpen) atWindow.Talk(Mathf.Min(4f, h.Answers[q].Length * 0.075f));
                if (q >= 0) hud.Line = hud.WindowOpen ? "\"" + h.Answers[q] + "\"" : Lang.T("(유리 너머로 입만 움직인다. 들리지 않는다.)");

                if (PlayerInput.Horn)
                {
                    mixer.Play(sounds.Horn, 0.8f);
                    atWindow.Flinch();
                    hud.Honked = true;
                    if (++honks >= 2) leaves = true;
                    else if (hud.WindowOpen) hud.Line = Lang.T("\"깜짝이야! 왜 그래요?\"");
                }

                if (h.IsHuman)
                {
                    if (!warned && waited > stays * 0.7f) { warned = true; hud.Line = Lang.T("(한숨을 쉬며 도로 쪽을 돌아본다.)"); }
                    if (waited > stays) leaves = true;
                }
                else if (hud.WindowOpen)
                {
                    // 창문이 열려 있는 동안 조금씩 다가오며 발판을 딛고 올라온다.
                    openFor += Time.deltaTime;
                    atWindow.transform.position += new Vector3(-0.55f, 0.25f, 0f) * (Time.deltaTime / limit);
                    mixer.BreathOutside = openFor / limit;
                    if (openFor > limit)
                    {
                        EndInspection();
                        shift.BreakIn();
                        inBack = atWindow;
                        atWindow = null;
                        Transform place = inBack.transform.parent;
                        yield return Caught();
                        Destroy(place.gameObject);
                        yield break;
                    }
                }

                if (!hud.WindowOpen) mixer.BreathOutside = 0f;
                if (PlayerInput.Accept) accept = true;
                else if (PlayerInput.Refuse || leaves) accept = false;
            }
            EndInspection();
            if (leaves)
            {
                hud.Line = Lang.T("(고개를 젓고 어둠 속으로 걸어간다.)");
                mixer.PlayOutside(sounds.Steps, 0.8f);
                yield return new WaitForSeconds(1.5f);
                hud.Line = "";
            }

            if (accept.Value)
            {
                if (h.IsHuman && h.Special == Special.LeftBehind) Records.LeftBehind = -1;
                shift.Accept();
                Transform stop = atWindow.transform.parent;
                inBack = atWindow;
                inBack.transform.SetParent(car.transform, true);
                Destroy(stop.gameObject);
                atWindow = null;
                inBack.Take(Person.Pose.Seat, true);
                creep = 0f;
                PlaceBackPassenger();
                mixer.PlayAtDoor(sounds.Door);
                yield return new WaitForSeconds(0.8f);
            }
            else
            {
                if (h.IsHuman) Records.LeftBehind = h.Face.Who;
                shift.Refuse();
                Transform stop = atWindow.transform.parent;
                atWindow = null;
                yield return LeaveBehind(stop, 14f, 2f);
            }
        }

        void EndInspection()
        {
            hud.Inspecting = hud.WindowOpen = hud.LightOn = false;
            hud.Line = "";
            flashlight.enabled = false;
            atWindow.SetLit(false);
            atWindow.Shine(false);
            atWindow.Talk(0f);
            car.Steady();
            mixer.Interference = mixer.BreathOutside = 0f;
            mixer.WindowOpen = false;
            car.SetWindow(0f);
            Breath.Detach(atWindow.transform);
        }

        IEnumerator Caught()
        {
            hud.Radio = "";
            mixer.Hush();
            yield return new WaitForSeconds(1.1f);
            mixer.Play(sounds.Scream);
            // 사람 얼굴을 벗고 달려든다.
            Destroy(inBack.gameObject);
            inBack = Person.Build(kit, cam.transform, shift.Missed[shift.Missed.Count - 1].Face, Tell.None, Person.Pose.Grab, true);
            inBack.transform.localPosition = new Vector3(0, -0.02f, 0.8f);
            car.SetDome(true);
            yield return Tween(0.8f, p =>
            {
                inBack.OpenMouth(Mathf.Clamp01(p * 3f));
                inBack.transform.localPosition = new Vector3(Mathf.Sin(p * 50f) * 0.02f, -0.02f, Mathf.Lerp(0.8f, 0.3f, p));
                shake = 0.03f;
            });
            hud.Black = 1f;
            shake = 0f;
            car.SetDome(false);
            Destroy(inBack.gameObject);
            shift.Take();
            yield return new WaitForSeconds(1.5f);
        }

        IEnumerator Finish(Ending ending)
        {
            mixer.OnAir = mixer.AtStation = false;
            if (inBack != null) Destroy(inBack.gameObject);
            if (ending == Ending.Escaped) yield return DriveToDawn(5f, 1f, null);
            else if (ending == Ending.EveryoneHome) yield return PassTheRescued();
            else if (ending == Ending.Followed) yield return NotAlone();
            else
            {
                mixer.Running = false;
                mixer.Speed = 0f;
                if (ending == Ending.OutOfGas) mixer.Play(sounds.Stall);
            }
            if (hud.Black < 1f) yield return Tween(1.5f, p => hud.Black = p);
            mixer.Running = false;
            mixer.Speed = 0f;
            shake = 0f;
            ShowEnding(ending);
            yield return null;
            while (!PlayerInput.Accept) yield return null;
        }

        // 주 경계를 지나 달리는 동안 하늘이 밝아진다. step은 (지난 시간, 이번 프레임에 움직인 거리)를 받는다.
        IEnumerator DriveToDawn(float seconds, float dawn, System.Action<float, float> step)
        {
            mixer.Play(sounds.Birds, 0.8f * dawn);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float ramp = Mathf.Clamp01(t / 2.5f);
                float moved = speed * 0.55f * ramp * Time.deltaTime;
                road.Advance(moved);
                mixer.Speed = 0.6f * ramp;
                shake = 0.0015f * ramp;
                look.SetDawn(dawn * Mathf.SmoothStep(0f, 1f, t / Mathf.Min(seconds, 6f)));
                step?.Invoke(t, moved);
                yield return null;
            }
        }

        // 진엔딩. 태워 준 사람들이 갓길에 나와 손을 흔든다.
        IEnumerator PassTheRescued()
        {
            Transform row = Kit.Group("Rescued", scene, Vector3.zero);
            float z = 48f;
            foreach (Hitchhiker h in shift.Guests)
            {
                if (!h.IsHuman) continue;
                Person p = Person.Build(kit, row, h.Face, Tell.None, Person.Pose.Wave);
                p.transform.localPosition = new Vector3(2.9f, p.Height - 0.115f, z);
                z += 6f;
            }
            yield return DriveToDawn(12f, 1f, (t, moved) =>
            {
                row.position += Vector3.back * moved;
                hud.Radio = t < 1.5f || t > 9.5f ? "" : Lang.T("'좋은 아침입니다. 어젯밤 95번 도로에서는 실종 신고가 한 건도 없었습니다.'");
                hud.RadioTime = t - 1.5f;
                mixer.OnAir = hud.Radio != "";
            });
            hud.Radio = "";
            mixer.OnAir = false;
            yield return Tween(1.5f, p => hud.Black = p);
            Destroy(row.gameObject);
        }

        // 찝찝한 엔딩. 내린 줄 알았던 것이 침대칸에 그대로 앉아 있다.
        IEnumerator NotAlone()
        {
            const float appears = 6f;
            float watched = 0f;
            creep = 0f;
            yield return DriveToDawn(appears, 0.3f, (t, moved) =>
            {
                hud.Radio = t < 1f ? "" : Lang.T("'방금 주 경계를 넘은 트럭 기사님, 듣고 계십니까? 뒤를 보지 마십시오.'");
                hud.RadioTime = t - 1f;
                mixer.OnAir = hud.Radio != "";
                if (t > appears - 1.5f) mixer.Interference = car.Flicker();
            });
            hud.Radio = "";
            mixer.OnAir = false;
            mixer.Interference = 0f;
            car.Steady();

            inBack = Person.Build(kit, car.transform, shift.Missed[shift.Missed.Count - 1].Face, Tell.None, Person.Pose.Seat, true);
            PlaceBackPassenger();
            hud.Line = Lang.T("(침대칸에서 숨소리가 들린다.)");
            for (float t = 0f; t < 9f && watched < 1.4f; t += Time.deltaTime)
            {
                road.Advance(speed * 0.55f * Time.deltaTime);
                creep = Mathf.Lerp(0.36f, 0.7f, t / 9f);
                PlaceBackPassenger();
                mixer.Dread = creep;
                if (WatchingMirror) watched += Time.deltaTime;
                yield return null;
            }
            hud.Black = 1f;
            hud.Line = "";
            mixer.Dread = 0f;
            mixer.Hush();
            mixer.Play(sounds.Sting);
            creep = 0f;
            Destroy(inBack.gameObject);
            yield return new WaitForSeconds(2f);
        }

        void ShowEnding(Ending ending)
        {
            hud.Radio = hud.Line = "";
            hud.Screen = HudScreen.End;
            hud.Won = ending == Ending.Escaped || ending == Ending.EveryoneHome;
            hud.EndTitle = Hud.NameOf(ending);
            bool unlocked = Records.HardUnlocked;
            hud.EndNews = Records.Mark(ending, hard) ? Lang.T("새로운 엔딩 {0}/{1}", Records.SeenCount, Records.All.Length) : "";
            if (!unlocked && Records.HardUnlocked) hud.EndNews += Lang.T(". 타이틀에서 어려운 밤을 고를 수 있습니다.");
            hud.Evidence.Clear();
            var missed = shift.Missed;
            if (ending == Ending.EveryoneHome)
            {
                hud.EndLead = Lang.T("길 위의 사람은 한 명도 남지 않았습니다. 그것들은 하나도 타지 못했습니다.");
                hud.EndFooter = Lang.T("태워 준 사람 {0}명, 남은 돈 ${1}", shift.Guests.FindAll(h => h.IsHuman).Count, shift.Money);
            }
            else if (ending == Ending.Followed)
            {
                hud.EndLead = Lang.T("주 경계는 넘었습니다. 하지만 당신이 태워 준 것은 아직 내리지 않았습니다.");
                foreach (Hitchhiker h in missed) hud.Evidence.Add(Evidence(h));
            }
            else if (ending == Ending.Escaped)
            {
                hud.EndLead = Lang.T("해가 뜹니다. 이 도로를 벗어날 수 있습니다.");
                hud.EndFooter = Lang.T("사람 {0}명을 길에 두고 왔습니다. 남은 돈 ${1}", shift.HumansLeft, shift.Money);
            }
            else if (ending == Ending.Taken)
            {
                hud.EndLead = shift.BrokeIn ? Lang.T("창문을 너무 오래 열어 두었습니다. 그것은 렙틸리언이었습니다.")
                    : Lang.T("룸미러에서 눈을 뗀 사이 다가왔습니다. 그 승객은 렙틸리언이었습니다.");
                hud.Evidence.Add(Evidence(missed[missed.Count - 1]));
            }
            else
            {
                hud.EndLead = Lang.T("엔진이 꺼졌습니다. 이제 당신이 갓길에 서서 엄지를 듭니다.");
                foreach (Hitchhiker h in missed) hud.Evidence.Add(Evidence(h));
                if (shift.HumansLeft > 0) hud.EndFooter = Lang.T("진짜 사람은 {0}명 태우지 못했습니다.", shift.HumansLeft);
            }
        }

        static string Evidence(Hitchhiker h)
        {
            switch (h.Tell)
            {
                case Tell.SidewaysBlink: return Lang.T("눈꺼풀이 위아래가 아니라 옆에서 닫혔습니다.");
                case Tell.SlitPupils: return Lang.T("손전등을 얼굴에 비추면 동공이 세로로 갈라졌습니다.");
                case Tell.ThreeFingers: return Lang.T("들어 보인 손의 손가락이 세 개였습니다.");
                case Tell.NoBreath: return Lang.T("추운 밤인데도 입김이 나지 않았습니다.");
                case Tell.MirrorShows: return Lang.T("거울에는 초록색 본모습이 비쳤습니다.");
                case Tell.SlipsWhenStartled: return Lang.T("경적에 놀란 순간 초록색 본모습이 드러났습니다.");
                case Tell.StoryBreaks: return Lang.T("\"{0}\" 이 말은 다른 대답과 맞지 않았습니다.", h.Lie);
                case Tell.NeverBlinks: return Lang.T("눈을 한 번도 깜빡이지 않았습니다.");
                case Tell.EyesGlow: return Lang.T("손전등을 끄면 눈이 붉게 빛났습니다.");
                case Tell.LipsStill: return Lang.T("대답하는 동안 입이 움직이지 않았습니다.");
                case Tell.RadioStatic: return Lang.T("다가오자 라디오가 지직거리고 계기판 불빛이 흔들렸습니다.");
                case Tell.KnowsTooMuch: return Lang.T("\"{0}\" 말해 준 적 없는 것을 알고 있었습니다.", h.Lie);
                case Tell.WrongCar: return Lang.T("{0} 차라고 했지만, 오는 길에 본 차는 {1}색이었습니다.", h.SaidCar, Lang.T(Shift.CarColors[h.RoadsideCar]));
                default: return "";
            }
        }

        static IEnumerator Tween(float seconds, System.Action<float> step)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                step(t / seconds);
                yield return null;
            }
            step(1f);
        }

        void LateUpdate()
        {
            // 타이틀에서는 마우스로 버튼을 고르므로 시선을 움직이지 않는다.
            Vector2 turn = hud.Screen == HudScreen.Title ? Vector2.zero : PlayerInput.Look * (Settings.Turn * cam.fieldOfView / 65f);
            yaw = Mathf.Clamp(yaw + turn.x, -60f, 110f);
            pitch = Mathf.Clamp(pitch - turn.y, -35f, 40f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, PlayerInput.Zoom ? (hud.Inspecting ? 9f : 26f) : 65f, 1f - Mathf.Exp(-9f * Time.deltaTime));
            // 창밖 사람을 볼 때는 조수석 쪽으로 몸을 기울여 내려다본다.
            float wanted = hud.Inspecting ? Mathf.InverseLerp(25f, 60f, yaw) : 0f;
            lean = Mathf.MoveTowards(lean, wanted, 2.5f * Time.deltaTime);
            Vector3 eye = Vector3.Lerp(Car.Eye, Car.LeanEye, Mathf.SmoothStep(0f, 1f, lean));
            cam.transform.position = car.transform.TransformPoint(eye) + (menu.Open ? Vector3.zero : Random.insideUnitSphere * shake);
            cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (shift != null)
            {
                hud.Minutes = shift.Index * 40;
                hud.Money = shift.Money;
                hud.FuelPrice = shift.FuelPrice;
                hud.Fuel = shift.Fuel;
                hud.FuelNeeded = shift.FuelNeeded;
                hud.NotesOpen = PlayerInput.Notes;
            }
            Hud.Draw(hud, menu.Open);
            menu.Draw();
        }
    }
}
