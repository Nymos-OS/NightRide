using System.Collections;
using UnityEngine;

namespace NightRide
{
    /// <summary>빈 씬의 오브젝트 하나에 붙이면 나머지는 실행할 때 전부 생성된다.</summary>
    public sealed class GameManager : MonoBehaviour
    {
        [Header("밸런스")]
        [SerializeField] float driveTime = 13f;
        [SerializeField] float speed = 17f;
        [Tooltip("거울을 보지 않을 때 뒷좌석의 것이 끝까지 다가오는 데 걸리는 시간(초)")]
        [SerializeField] float creepTime = 6.5f;
        [Tooltip("사람이 기다려 주는 시간(초). 지나면 떠난다.")]
        [SerializeField] float patience = 60f;
        [Tooltip("창문을 연 채로 사람이 아닌 것을 상대할 수 있는 시간(초)")]
        [SerializeField] float openWindowLimit = 35f;
        [Tooltip("같은 밤을 다시 보고 싶을 때 지정. 0이면 매번 다르다.")]
        [SerializeField] int seed = 0;

        const float StopTime = 3.5f;

        Kit kit;
        SoundBank sounds;
        Car car;
        Road road;
        Shift shift;
        Camera cam;
        Light flashlight;
        AudioSource engine, radio, breath, sfx;
        Person atWindow, inBack;
        Station station;

        float yaw, pitch, shake, black = 1f, creep;
        bool inspecting, refueling, windowOpen;
        string title = "", body = "", subtitle = "", radioLine = "", notes = "";
        // 스크립트를 다시 컴파일하면 유니티가 private GUIStyle을 빈 값으로 되살려 글자가 안 보이게 된다.
        [System.NonSerialized] GUIStyle big, text, sub;

        void Awake()
        {
            // 플레이 모드에 들어갈 때 씬을 다시 불러오지 않는 설정에서도 처음 상태로 시작한다.
            big = text = sub = null;
            shift = null;
            black = 1f;
            yaw = pitch = shake = creep = 0f;
            inspecting = refueling = windowOpen = false;
            title = body = subtitle = radioLine = notes = "";

            kit = new Kit();
            sounds = new SoundBank();
            road = Road.Build(kit);
            car = Car.Build(kit);

            cam = new GameObject("Player Camera").AddComponent<Camera>();
            cam.gameObject.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 90f;
            cam.cullingMask = ~(1 << Car.MirrorOnlyLayer);

            flashlight = Kit.AddLight(LightType.Spot, cam.transform, new Vector3(0.12f, -0.1f, 0), new Color(1f, 0.97f, 0.88f), 3f, 9f);
            flashlight.spotAngle = 30f;
            flashlight.enabled = false;
            engine = Source(sounds.Engine, 0f);
            radio = Source(sounds.Static, 0f);
            breath = Source(sounds.Breath, 0f);
            sfx = Source(null, 1f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.028f;
            SetSky(0f);
        }

        void SetSky(float dawn)
        {
            Color sky = Color.Lerp(new Color(0.012f, 0.015f, 0.025f), new Color(0.55f, 0.42f, 0.38f), dawn);
            cam.backgroundColor = RenderSettings.fogColor = sky;
            RenderSettings.ambientLight = Color.Lerp(new Color(0.045f, 0.05f, 0.07f), new Color(0.6f, 0.5f, 0.45f), dawn);
        }

        AudioSource Source(AudioClip clip, float volume)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.volume = volume;
            s.loop = clip != null;
            s.playOnAwake = false;
            if (clip != null) s.Play();
            return s;
        }

        IEnumerator Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            while (true)
            {
                yield return Intro();
                notes = "";
                shift = new Shift(seed != 0 ? seed : System.Environment.TickCount);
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

        IEnumerator Intro()
        {
            SetSky(0f);
            title = "마지막 주유소";
            body = "1989년, 네바다. 지갑은 비었고, 남은 기름으로는 다음 주유소까지가 전부입니다.\n히치하이커를 태워 기름값을 벌고, 주유소에서 채우며 주 경계까지 가십시오.\n한 명에 $" + Shift.Fare + ", 기름 한 칸에 $" + Shift.FuelPrice + "입니다.\n\n"
                + "사막에는 사람 가죽을 쓴 것들도 차를 세웁니다. 심야 라디오가 하는 말을 믿을지는 당신 몫입니다.\n실수로 태웠다면, 룸미러에서 눈을 떼지 마십시오.\n\n[Space] 출발";
            yield return null;
            while (!PlayerInput.Accept) yield return null;
            title = body = "";
            yield return Tween(1.2f, p => black = 1f - p);
        }

        // 실제로 전해지는 렙틸리언 목격담과 음모론을 제보 형식으로 옮겼다. 확인 방법은 말하지 않는다.
        static string Rumor(Tell tell)
        {
            switch (tell)
            {
                case Tell.SidewaysBlink: return "'눈꺼풀이 위아래가 아니라 옆에서 닫혔어요. 분명히 봤습니다.'";
                case Tell.SlitPupils: return "'빛이 닿으니까 동공이 세로로 쭉 갈라지더라고요. 뱀처럼요.'";
                case Tell.ThreeFingers: return "'늪에서 제 차에 올라탄 놈은 손가락이 세 개였습니다.'";
                case Tell.NoBreath: return "'그것들은 피가 차갑습니다. 몸에 온기라는 게 없어요.'";
                case Tell.MirrorShows: return "'사람 눈은 속여도 거울이랑 카메라는 못 속인답니다.'";
                case Tell.SlipsWhenStartled: return "'깜짝 놀라면 가죽이 풀려요. 아주 잠깐, 살갗이 초록색이 됩니다.'";
                case Tell.StoryBreaks: return "'말은 그럴듯한데 감정이 없어요. 오래 얘기하면 앞뒤가 틀어집니다.'";
                case Tell.WrongCar: return "'길에서 본 걸로 사연을 꾸며내요. 그런데 색을 자꾸 틀리더군요.'";
                default: return "";
            }
        }

        static readonly string[] Interludes =
        {
            "'1934년에 로스앤젤레스 지하를 판 사람이 있어요. 도마뱀 인간의 도시를 찾겠다고요.'",
            "'67년 네브래스카의 그 경찰관 기억하십니까? 날개 달린 뱀 문장을 봤다던.'",
            "'제보자분, 듣고 계십니까? ...끊어졌네요. 다음 전화 받겠습니다.'",
            "'헨더슨에서는 창밖에 금색 눈이 서 있었답니다. 여기서 멀지 않죠.'"
        };

        IEnumerator Drive()
        {
            Hitchhiker guest = shift.Passenger;
            bool monster = guest != null && !guest.IsHuman;
            // 라디오는 특징만 말한다. 고장 난 차와 두고 온 사람은 길에서 직접 봐야 한다.
            Hitchhiker left = shift.TakeAbandoned();
            int brokenCar = shift.Next == Stop.Guest ? shift.Current.RoadsideCar : -1;
            Transform carAhead = null, ghost = null;
            string broadcast;
            if (shift.Next == Stop.Guest)
            {
                broadcast = Rumor(shift.Broadcasts[shift.Index]);
                notes += "\n· " + broadcast;
            }
            else broadcast = Interludes[Random.Range(0, Interludes.Length)];
            creep = 0f;

            for (float t = 0f; t < driveTime; t += Time.deltaTime)
            {
                float ramp = Mathf.Clamp01(t / 2.5f);
                float moved = speed * ramp * Time.deltaTime;
                road.Advance(moved);
                if (brokenCar >= 0 && carAhead == null && t > 3.5f) carAhead = Road.BrokenCar(kit, brokenCar, 75f);
                if (left != null && ghost == null && t > 6.5f)
                {
                    // 분명히 뒤에 두고 왔는데, 앞에 서 있다.
                    Person p = Person.Build(kit, null, left.Face, Tell.None);
                    p.Shine(true);
                    ghost = p.transform;
                    ghost.position = new Vector3(2.5f, 1.65f, 75f);
                }
                if (carAhead != null) carAhead.position += Vector3.back * moved;
                if (ghost != null) ghost.position += Vector3.back * moved;
                engine.volume = 0.3f + 0.4f * ramp;
                shake = 0.0025f * ramp;

                radioLine = t < 1.5f || t > 7.5f ? "" : broadcast;
                radio.volume = radioLine != "" ? 0.35f : 0.08f;

                if (monster)
                {
                    creep = Mathf.Clamp01(creep + (WatchingMirror ? -0.05f : 1f / creepTime) * Time.deltaTime);
                    PlaceBackPassenger();
                    breath.volume = 0.15f + 0.85f * creep;
                    if (creep >= 1f) break;
                }
                yield return null;
            }
            breath.volume = 0f;
            radioLine = "";
            if (carAhead != null) Destroy(carAhead.gameObject);
            if (ghost != null) Destroy(ghost.gameObject);
            if (creep >= 1f) yield return Caught();
        }

        bool WatchingMirror => Vector3.Angle(cam.transform.forward, Car.Mirror - Car.Eye) < 15f;

        void PlaceBackPassenger()
        {
            // 뒷좌석에서 앞좌석 사이로 몸을 내민다. 머리도 조금씩 기운다.
            Vector3 near = new Vector3(0.02f, 1.24f, -0.3f);
            inBack.transform.localPosition = Vector3.Lerp(Car.BackSeat, near, creep * creep);
            inBack.transform.localRotation = Quaternion.Euler(0, 180f, 35f * creep);
            inBack.Shine(creep > 0.35f);
        }

        IEnumerator Arrive(Stop stop)
        {
            // 다음 히치하이커가 전조등 안으로 들어오며 차가 멈춘다.
            const float distance = 30f;
            Transform spot = Kit.Group("StopPoint", null, new Vector3(0, 0, distance));
            if (stop == Stop.Station)
            {
                road.ClearRightSide(distance - 8f, distance + 14f);
                station = Station.Build(kit, spot, shift.Index > 3);
            }
            if (stop == Stop.Guest)
            {
                Hitchhiker h = shift.Current;
                atWindow = Person.Build(kit, spot, h.Face, h.Tell);
                atWindow.transform.localPosition = Car.WindowFace + new Vector3(1.0f, 0.4f, 0f);
            }
            float before = 0f;
            yield return Tween(StopTime, p =>
            {
                float d = distance * (1f - (1f - p) * (1f - p));
                road.Advance(d - before);
                before = d;
                spot.localPosition = new Vector3(0, 0, distance - d);
                engine.volume = Mathf.Lerp(0.7f, 0.25f, p);
                shake = 0.0025f * (1f - p);
            });

            if (stop == Stop.StateLine) Destroy(spot.gameObject);
            if (shift.Passenger != null) yield return LetOut();
        }

        IEnumerator LetOut()
        {
            bool human = shift.Passenger.IsHuman;
            int change = shift.DropOff();
            sfx.PlayOneShot(sounds.Door);
            Destroy(inBack.gameObject);
            if (human) sfx.PlayOneShot(sounds.Coin);
            subtitle = human ? "\"감사합니다.\" 기름값으로 $" + change + "를 받았다."
                : change < 0 ? "뒷좌석이 비어 있다. 젖은 비늘 몇 장이 남아 있고, $" + -change + "가 사라졌다."
                : "뒷좌석이 비어 있다. 젖은 비늘 몇 장만 남아 있다.";
            yield return new WaitForSeconds(3f);
            subtitle = "";
        }

        IEnumerator Refuel()
        {
            refueling = true;
            yield return null;
            while (!PlayerInput.Accept)
            {
                if (PlayerInput.Pump)
                {
                    if (shift.BuyFuel())
                    {
                        sfx.PlayOneShot(sounds.Pump);
                        station.HideWatcher();
                        subtitle = "";
                    }
                    else subtitle = shift.Fuel >= Shift.Tank ? "연료통이 가득 찼다." : "돈이 모자란다.";
                }
                yield return null;
            }
            refueling = false;
            subtitle = "";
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
                engine.volume = 0.25f + 0.45f * p;
            });
            Destroy(spot.gameObject);
        }

        IEnumerator Inspect()
        {
            Hitchhiker h = shift.Current;
            Vector3 from = atWindow.transform.position;
            Quaternion turned = Quaternion.Euler(0, 90f, 0);
            yield return Tween(1.2f, p =>
            {
                atWindow.transform.position = Vector3.Lerp(from, Car.WindowFace, Mathf.SmoothStep(0, 1, p));
                atWindow.transform.rotation = Quaternion.Slerp(Quaternion.identity, turned, p);
            });
            subtitle = "(창문을 두드린다.)";
            sfx.PlayOneShot(sounds.Knock);
            inspecting = true;

            float waited = 0f, openFor = 0f, window = 0f;
            int honks = 0;
            bool warned = false, leaves = false;
            bool? accept = null;
            while (accept == null)
            {
                yield return null;
                waited += Time.deltaTime;

                if (PlayerInput.Flashlight)
                {
                    flashlight.enabled = !flashlight.enabled;
                    sfx.PlayOneShot(sounds.Click);
                }
                Vector3 toFace = atWindow.transform.position - cam.transform.position;
                atWindow.SetLit(flashlight.enabled && Vector3.Angle(cam.transform.forward, toFace) < 11f);

                if (PlayerInput.Window)
                {
                    windowOpen = !windowOpen;
                    sfx.PlayOneShot(sounds.Crank);
                    if (windowOpen) atWindow.PutHandsOnSill(kit, car.transform, Car.Sill, h.Face);
                    else atWindow.HideHands();
                    subtitle = windowOpen ? "\"저기요, 좀 태워 주시겠어요?\"" : "";
                }
                window = Mathf.MoveTowards(window, windowOpen ? 1f : 0f, Time.deltaTime / 0.6f);
                car.SetWindow(window);
                float puff = Mathf.Max(0f, Mathf.Sin(waited * 2f));
                car.SetFog(atWindow.Breathes && window == 0f ? puff : 0f);

                int q = PlayerInput.Question;
                if (q >= 0) subtitle = windowOpen ? "\"" + h.Answers[q] + "\"" : "(유리 너머로 입만 움직인다. 들리지 않는다.)";

                if (PlayerInput.Horn)
                {
                    sfx.PlayOneShot(sounds.Horn);
                    atWindow.Flinch();
                    if (++honks >= 2) leaves = true;
                    else if (windowOpen) subtitle = "\"깜짝이야! 왜 그래요?\"";
                }

                if (h.IsHuman)
                {
                    if (!warned && waited > patience * 0.7f) { warned = true; subtitle = "(한숨을 쉬며 도로 쪽을 돌아본다.)"; }
                    if (waited > patience) leaves = true;
                }
                else if (windowOpen)
                {
                    // 창문이 열려 있는 동안 조금씩 안으로 들어온다.
                    openFor += Time.deltaTime;
                    atWindow.transform.position += Vector3.left * (0.22f / openWindowLimit) * Time.deltaTime;
                    breath.volume = 0.5f * openFor / openWindowLimit;
                    if (openFor > openWindowLimit)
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

                if (PlayerInput.Accept) accept = true;
                else if (PlayerInput.Refuse || leaves) accept = false;
            }
            EndInspection();
            if (leaves)
            {
                subtitle = "(고개를 젓고 어둠 속으로 걸어간다.)";
                yield return new WaitForSeconds(1.5f);
                subtitle = "";
            }

            if (accept.Value)
            {
                shift.Accept();
                Transform stop = atWindow.transform.parent;
                inBack = atWindow;
                inBack.transform.SetParent(car.transform, true);
                Destroy(stop.gameObject);
                atWindow = null;
                creep = 0f;
                PlaceBackPassenger();
                sfx.PlayOneShot(sounds.Door);
                yield return new WaitForSeconds(0.8f);
            }
            else
            {
                shift.Refuse();
                Transform stop = atWindow.transform.parent;
                atWindow = null;
                yield return LeaveBehind(stop, 14f, 2f);
            }
        }

        void EndInspection()
        {
            inspecting = windowOpen = false;
            subtitle = "";
            flashlight.enabled = false;
            atWindow.HideHands();
            atWindow.SetLit(false);
            car.SetWindow(0f);
            car.SetFog(0f);
            breath.volume = 0f;
        }

        IEnumerator Caught()
        {
            radioLine = "";
            breath.volume = radio.volume = engine.volume = 0f;
            yield return new WaitForSeconds(1.1f);
            sfx.PlayOneShot(sounds.Scream);
            // 사람 얼굴을 벗고 달려든다.
            Destroy(inBack.gameObject);
            inBack = Person.Build(kit, cam.transform, Person.Reptile, Tell.None);
            inBack.transform.localPosition = new Vector3(0, -0.02f, 0.8f);
            car.SetDome(true);
            yield return Tween(0.8f, p =>
            {
                inBack.transform.localPosition = new Vector3(Mathf.Sin(p * 50f) * 0.02f, -0.02f, Mathf.Lerp(0.8f, 0.3f, p));
                shake = 0.03f;
            });
            black = 1f;
            shake = 0f;
            car.SetDome(false);
            Destroy(inBack.gameObject);
            shift.Take();
            yield return new WaitForSeconds(1.5f);
        }

        IEnumerator Finish(Ending ending)
        {
            engine.volume = radio.volume = 0f;
            shake = 0f;
            if (inBack != null) Destroy(inBack.gameObject);
            if (ending == Ending.Escaped) yield return Tween(4f, SetSky);
            if (ending != Ending.Taken) yield return Tween(1.5f, p => black = p);
            title = ending == Ending.Escaped ? "주 경계를 넘었다" : ending == Ending.OutOfGas ? "기름이 떨어졌다" : "뒷좌석";
            body = (ending == Ending.Escaped ? "해가 뜹니다. 이 도로를 벗어날 수 있습니다.\n남은 돈: $" + shift.Money : GameOverReason(ending))
                + "\n\n[Space] 다시 운전하기";
            yield return null;
            while (!PlayerInput.Accept) yield return null;
        }

        string GameOverReason(Ending ending)
        {
            var missed = shift.Missed;
            if (ending == Ending.Taken)
            {
                Hitchhiker killer = missed[missed.Count - 1];
                return (shift.BrokeIn ? "창문을 너무 오래 열어 두었습니다. 그것은 렙틸리언이었습니다."
                        : "룸미러에서 눈을 뗀 사이 다가왔습니다. 그 승객은 렙틸리언이었습니다.")
                    + "\n\n놓친 단서\n" + Evidence(killer);
            }
            string text = "엔진이 꺼졌습니다. 이제 당신이 갓길에 서서 엄지를 듭니다.";
            if (missed.Count > 0) text += "\n\n렙틸리언을 " + missed.Count + "번 태워 돈을 빼앗겼습니다. 놓친 단서";
            foreach (Hitchhiker h in missed) text += "\n· " + Evidence(h);
            if (shift.HumansLeft > 0) text += "\n\n진짜 사람은 " + shift.HumansLeft + "명 태우지 못했습니다.";
            return text;
        }

        static string Evidence(Hitchhiker h)
        {
            switch (h.Tell)
            {
                case Tell.SidewaysBlink: return "눈꺼풀이 위아래가 아니라 옆에서 닫혔습니다.";
                case Tell.SlitPupils: return "손전등을 얼굴에 비추면 동공이 세로로 갈라졌습니다.";
                case Tell.ThreeFingers: return "창틀에 얹은 손의 손가락이 세 개였습니다.";
                case Tell.NoBreath: return "창문을 닫고 있어도 유리에 김이 서리지 않았습니다.";
                case Tell.MirrorShows: return "거울에는 초록색 본모습이 비쳤습니다.";
                case Tell.SlipsWhenStartled: return "경적에 놀란 순간 초록색 본모습이 드러났습니다.";
                case Tell.StoryBreaks: return "\"" + h.Lie + "\" 이 말은 다른 대답과 맞지 않았습니다.";
                case Tell.WrongCar: return h.SaidCar + " 차라고 했지만, 오는 길에 본 차는 " + Shift.CarColors[h.RoadsideCar] + "색이었습니다.";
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
            Vector2 look = PlayerInput.Look * (cam.fieldOfView / 65f);
            yaw = Mathf.Clamp(yaw + look.x, -60f, 110f);
            pitch = Mathf.Clamp(pitch - look.y, -35f, 40f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, PlayerInput.Zoom ? 26f : 65f, 1f - Mathf.Exp(-9f * Time.deltaTime));
            cam.transform.position = Car.Eye + Random.insideUnitSphere * shake;
            cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        void OnGUI()
        {
            float w = Screen.width, h = Screen.height;
            BuildStyles(h);
            if (shift != null && black < 1f)
            {
                int minutes = shift.Index * 40;
                GUI.Label(new Rect(h * 0.03f, h * 0.02f, w * 0.4f, h * 0.1f),
                    "0" + minutes / 60 + ":" + (minutes % 60).ToString("00") + "    " + "$" + shift.Money + "    연료 " + shift.Fuel + "칸 (다음 목적지까지 " + shift.FuelNeeded + "칸)", text);
                DrawFuel(h);
                if (radioLine != "") GUI.Label(new Rect(w * 0.1f, h * 0.72f, w * 0.8f, h * 0.08f), "[심야 제보 라디오] " + radioLine, sub);
                GUI.Label(new Rect(w * 0.1f, h * 0.79f, w * 0.8f, h * 0.08f), subtitle, sub);
                if (inspecting)
                    GUI.Label(new Rect(0, h * 0.92f, w, h * 0.05f), "[F] 손전등   [W] 창문   [H] 경적   [우클릭] 확대   [Tab] 메모      [Space] 태운다   [R] 두고 간다", sub);
                if (inspecting && windowOpen)
                    for (int i = 0; i < Shift.Questions.Length; i++)
                        GUI.Label(new Rect(h * 0.03f, h * (0.5f + i * 0.04f), w * 0.4f, h * 0.04f), "[" + (i + 1) + "] " + Shift.Questions[i], text);
                if (refueling)
                    GUI.Label(new Rect(0, h * 0.92f, w, h * 0.05f), "[E] 한 칸 주유 $" + Shift.FuelPrice + "      [Space] 출발", sub);
                if (PlayerInput.Notes) DrawNotes(w, h);
            }
            if (black > 0f) Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, black));
            GUI.Label(new Rect(0, h * 0.18f, w, h * 0.15f), title, big);
            GUI.Label(new Rect(w * 0.08f, h * 0.33f, w * 0.84f, h * 0.55f), body, sub);
        }

        void DrawFuel(float h)
        {
            Color full = shift.Fuel < shift.FuelNeeded ? new Color(0.85f, 0.2f, 0.1f) : new Color(0.85f, 0.6f, 0.2f);
            for (int i = 0; i < Shift.Tank; i++)
                Fill(new Rect(h * (0.03f + i * 0.045f), h * 0.065f, h * 0.04f, h * 0.014f), i < shift.Fuel ? full : new Color(0.15f, 0.14f, 0.12f));
        }

        void DrawNotes(float w, float h)
        {
            var r = new Rect(w - h * 0.75f, h * 0.08f, h * 0.72f, h * 0.76f);
            Fill(r, new Color(0.08f, 0.08f, 0.07f, 0.93f));
            GUI.Label(new Rect(r.x + h * 0.03f, r.y + h * 0.03f, r.width - h * 0.06f, r.height - h * 0.06f),

                "라디오에서 들은 제보\n(하나라도 맞으면 그놈이다)\n" + (notes == "" ? "\n(아직 없음)" : notes)
                + "\n\n창문은 오래 열어 두지 말 것. 경적은 한 번만.", text);
        }

        static void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void BuildStyles(float h)
        {
            if (big == null)
            {
                text = new GUIStyle(GUI.skin.label) { wordWrap = true };
                text.normal.textColor = new Color(0.85f, 0.83f, 0.76f);
                sub = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter };
                big = new GUIStyle(sub);
                big.normal.textColor = new Color(0.9f, 0.35f, 0.25f);
            }
            big.fontSize = Mathf.RoundToInt(h * 0.075f);
            text.fontSize = Mathf.RoundToInt(h * 0.023f);
            sub.fontSize = Mathf.RoundToInt(h * 0.026f);
        }

    }
}
