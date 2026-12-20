using System.Collections.Generic;
using UnityEngine;

namespace MazenFootball
{
    public enum MatchState { Menu, Playing, Paused, Celebration, SetPiece, HalfTime, FullTime }

    /// <summary>
    /// Owns the 11v11 match: teams, possession, human actions, set pieces,
    /// goals/out-of-bounds, clock, halves, pause and restart.
    /// Pitch axes: x = length (goals at +/-52.5), z = width.
    /// </summary>
    public class MatchManager : MonoBehaviour
    {
        [Header("Match")]
        public float halfDurationSeconds = 150f;
        public int HumanTeam => 0;

        public MatchState State { get; private set; } = MatchState.Menu;
        public BallController Ball { get; private set; }
        public List<PlayerController>[] Players { get; private set; }
        public int[] AttackSign { get; private set; } = { 1, -1 };
        public PlayerController ControlledPlayer { get; private set; }
        public PlayerController PressingPlayer { get; private set; }
        public float CpuDecisionTimer { get; set; }

        private MobileControls _controls;
        private MatchHUD _hud;
        private SimpleAudio _audio;
        private Transform _playersRoot;
        private GameObject _humanoidPrefab;
        private GameObject _marker;

        private TeamInfo _homeTeam;
        private TeamInfo _awayTeam;
        private readonly int[] _score = new int[2];
        private int _half = 1;
        private float _clock;
        private float _stateTimer;
        private float _shootCharge;
        private bool _shootCharging;
        private float _pressTimer;
        private float _tackleCooldown;
        private int _switchIndex;
        private PlayerController _setPieceReceiver;

        // 4-3-3 in normalised own-goal -> attack coordinates (x: -1 own goal, +1 attack).
        private static readonly Vector2[] Formation =
        {
            new Vector2(-0.96f, 0f),
            new Vector2(-0.72f, -0.62f), new Vector2(-0.78f, -0.22f), new Vector2(-0.78f, 0.22f), new Vector2(-0.72f, 0.62f),
            new Vector2(-0.42f, -0.42f), new Vector2(-0.48f, 0f), new Vector2(-0.42f, 0.42f),
            new Vector2(-0.08f, -0.58f), new Vector2(-0.02f, 0f), new Vector2(-0.08f, 0.58f)
        };
        private static readonly int[] ShirtNumbers = { 1, 2, 4, 5, 3, 8, 6, 10, 7, 9, 11 };

        public void Initialize(BallController ball, MobileControls controls, MatchHUD hud, SimpleAudio audio,
            Transform playersRoot, GameObject humanoidPrefab, GameObject marker)
        {
            Ball = ball;
            _controls = controls;
            _hud = hud;
            _audio = audio;
            _playersRoot = playersRoot;
            _humanoidPrefab = humanoidPrefab;
            _marker = marker;
            Players = new[] { new List<PlayerController>(), new List<PlayerController>() };

            _controls.OnPass += OnPassButton;
            _controls.OnThrough += OnThroughButton;
            _controls.OnShootPressed += OnShootPressed;
            _controls.OnShootReleased += OnShootReleased;
            _hud.OnStartMatch += StartMatch;
            _hud.OnPauseToggle += TogglePause;
            _hud.OnRestart += RestartMatch;
        }

        public Vector3 OwnGoal(int team) => new Vector3(-AttackSign[team] * StadiumBuilder.PitchLength / 2f, 0f, 0f);
        public Vector3 TargetGoal(int team) => new Vector3(AttackSign[team] * StadiumBuilder.PitchLength / 2f, 0f, 0f);

        public void StartMatch(string mode, TeamInfo home, TeamInfo away)
        {
            _homeTeam = home;
            _awayTeam = away;
            _score[0] = _score[1] = 0;
            _half = 1;
            _clock = 0f;
            AttackSign = new[] { 1, -1 };
            ClearPlayers();
            CreateTeam(0, home);
            CreateTeam(1, away);
            _hud.ShowStartPanel(false);
            _hud.ShowPausePanel(false);
            _controls.SetVisible(true);
            UpdateScoreHud();
            Kickoff(Random.value < 0.5f ? 0 : 1);
            _hud.ShowMessage(home.name + " ضد " + away.name, 2.4f);
            _audio.Whistle();
        }

        public void RestartMatch()
        {
            if (_homeTeam == null || _awayTeam == null) return;
            StartMatch("", _homeTeam, _awayTeam);
        }

        public void TogglePause()
        {
            if (State == MatchState.Playing)
            {
                State = MatchState.Paused;
                Time.timeScale = 0f;
                _hud.ShowPausePanel(true);
            }
            else if (State == MatchState.Paused)
            {
                State = MatchState.Playing;
                Time.timeScale = 1f;
                _hud.ShowPausePanel(false);
            }
        }

        private void Update()
        {
            if (State == MatchState.Paused || State == MatchState.Menu || State == MatchState.FullTime) return;

            if (State == MatchState.Celebration || State == MatchState.SetPiece || State == MatchState.HalfTime)
            {
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f)
                {
                    if (State == MatchState.HalfTime) BeginSecondHalf();
                    else if (State == MatchState.SetPiece && _setPieceReceiver != null)
                    {
                        Ball.Attach(_setPieceReceiver);
                        _setPieceReceiver = null;
                        State = MatchState.Playing;
                        _audio.Whistle();
                    }
                    else Kickoff(_lastConcededTeam);
                }
                return;
            }

            _clock += Time.deltaTime;
            _tackleCooldown -= Time.deltaTime;
            if (_pressTimer > 0f) { _pressTimer -= Time.deltaTime; if (_pressTimer <= 0f) PressingPlayer = null; }
            if (_shootCharging) _shootCharge = Mathf.Clamp01(_shootCharge + Time.deltaTime * 1.5f);

            UpdateControlledPlayer();
            UpdateHumanMovement();
            TeamAI.Update(this, Time.deltaTime);
            SeparatePlayers();
            TryPickupBall();
            CheckBallOut();
            UpdateClockHud();
            _controls.SetDefenseMode(Ball.Owner == null || Ball.Owner.TeamIndex != HumanTeam);

            if (_clock >= halfDurationSeconds)
            {
                if (_half == 1)
                {
                    State = MatchState.HalfTime;
                    _stateTimer = 3f;
                    _hud.ShowMessage("نهاية الشوط الأول", 3f);
                    _audio.Whistle(2);
                }
                else
                {
                    State = MatchState.FullTime;
                    _hud.ShowMessage("نهاية المباراة: " + _homeTeam.name + " " + _score[0] + " - " + _score[1] + " " + _awayTeam.name, 8f);
                    _audio.Whistle(3);
                    foreach (PlayerController p in Players[0]) p.Stop();
                    foreach (PlayerController p in Players[1]) p.Stop();
                }
            }
        }

        private int _lastConcededTeam;

        private void BeginSecondHalf()
        {
            _half = 2;
            _clock = 0f;
            AttackSign = new[] { -AttackSign[0], -AttackSign[1] };
            ResetPositions();
            Kickoff(1);
            _hud.ShowMessage("بداية الشوط الثاني", 2.2f);
            _audio.Whistle();
        }

        private void CreateTeam(int teamIndex, TeamInfo team)
        {
            for (int i = 0; i < 11; i++)
            {
                PlayerRole role = i == 0 ? PlayerRole.Goalkeeper
                    : i <= 4 ? PlayerRole.Defender
                    : i <= 7 ? PlayerRole.Midfielder : PlayerRole.Forward;
                GameObject visual;
                IPlayerAnimator animator;
                if (_humanoidPrefab != null)
                    visual = PlayerVisualFactory.BuildFromPrefab(_humanoidPrefab, team, ShirtNumbers[i], role == PlayerRole.Goalkeeper, out animator);
                else
                    visual = PlayerVisualFactory.Build(team, ShirtNumbers[i], role == PlayerRole.Goalkeeper, out animator);
                visual.transform.SetParent(_playersRoot, false);
                PlayerController player = visual.AddComponent<PlayerController>();
                player.Initialize(teamIndex, ShirtNumbers[i], role, FormationPosition(teamIndex, i), animator);
                Players[teamIndex].Add(player);
            }
        }

        private Vector3 FormationPosition(int teamIndex, int index)
        {
            Vector2 f = Formation[index];
            return new Vector3(f.x * AttackSign[teamIndex] * (StadiumBuilder.PitchLength / 2f - 3f),
                0f, f.y * (StadiumBuilder.PitchWidth / 2f - 4f));
        }

        private void ResetPositions()
        {
            for (int team = 0; team < 2; team++)
                for (int i = 0; i < Players[team].Count; i++)
                {
                    Players[team][i].HomePosition = FormationPosition(team, i);
                    Players[team][i].transform.position = Players[team][i].HomePosition;
                    Players[team][i].Stop();
                    Players[team][i].Face(new Vector3(AttackSign[team], 0f, 0f));
                }
        }

        private void Kickoff(int teamWithBall)
        {
            ResetPositions();
            Ball.Place(new Vector3(0f, Ball.Radius, 0f));
            PlayerController striker = Players[teamWithBall][9];
            striker.transform.position = new Vector3(-AttackSign[teamWithBall] * 0.8f, 0f, 0f);
            Ball.Attach(striker);
            State = MatchState.Playing;
            CpuDecisionTimer = 1f;
        }

        private void ClearPlayers()
        {
            if (Players == null) return;
            foreach (List<PlayerController> team in Players)
            {
                foreach (PlayerController player in team)
                    if (player != null) Destroy(player.gameObject);
                team.Clear();
            }
        }

        private void UpdateControlledPlayer()
        {
            if (Ball.Owner != null && Ball.Owner.TeamIndex == HumanTeam)
                ControlledPlayer = Ball.Owner;
            else if (ControlledPlayer == null || ControlledPlayer.IsGoalkeeper)
                ControlledPlayer = ClosestPlayer(HumanTeam, Ball.transform.position, true);

            if (_marker != null && ControlledPlayer != null)
            {
                _marker.SetActive(true);
                Vector3 p = ControlledPlayer.transform.position;
                _marker.transform.position = new Vector3(p.x, 0.03f, p.z);
            }
        }

        private void UpdateHumanMovement()
        {
            if (ControlledPlayer == null) return;
            ControlledPlayer.SetMoveInput(_controls.MoveAxis, _controls.SprintHeld);
        }

        private void OnPassButton()
        {
            if (State != MatchState.Playing) return;
            if (Ball.Owner != null && Ball.Owner.TeamIndex == HumanTeam)
                ExecutePass(Ball.Owner, false, _controls.MoveAxis);
            else SwitchControlledPlayer();
        }

        private void OnThroughButton()
        {
            if (State != MatchState.Playing) return;
            if (Ball.Owner != null && Ball.Owner.TeamIndex == HumanTeam)
                ExecutePass(Ball.Owner, true, _controls.MoveAxis);
            else
            {
                PressingPlayer = ClosestPlayer(HumanTeam, Ball.transform.position, true);
                _pressTimer = 2.5f;
                _hud.ShowMessage("ضغط!", 0.8f);
            }
        }

        private void OnShootPressed()
        {
            if (State != MatchState.Playing) return;
            if (Ball.Owner != null && Ball.Owner.TeamIndex == HumanTeam)
            {
                _shootCharging = true;
                _shootCharge = 0.15f;
            }
            else if (ControlledPlayer != null) AttemptTackle(ControlledPlayer);
        }

        private void OnShootReleased()
        {
            if (!_shootCharging) return;
            _shootCharging = false;
            if (State == MatchState.Playing && Ball.Owner != null && Ball.Owner.TeamIndex == HumanTeam)
                ExecuteShoot(Ball.Owner, _shootCharge, _controls.MoveAxis.y);
        }

        private void SwitchControlledPlayer()
        {
            var candidates = new List<PlayerController>();
            foreach (PlayerController p in Players[HumanTeam])
                if (!p.IsGoalkeeper) candidates.Add(p);
            candidates.Sort((a, b) => Vector3.Distance(a.transform.position, Ball.transform.position)
                .CompareTo(Vector3.Distance(b.transform.position, Ball.transform.position)));
            _switchIndex = (_switchIndex + 1) % Mathf.Min(4, candidates.Count);
            ControlledPlayer = candidates[_switchIndex];
        }

        public void ExecutePass(PlayerController passer, bool through, Vector2 inputDirection)
        {
            PlayerController target = ChoosePassTarget(passer, inputDirection, through);
            if (target == null) return;
            Vector3 lead = target.transform.position + target.Velocity * 0.35f;
            if (through) lead += new Vector3(AttackSign[passer.TeamIndex] * 7f, 0f, 0f);
            Vector3 delta = lead - Ball.transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            float speed = Mathf.Clamp(distance * 1.15f, 9f, 26f);
            Vector3 velocity = delta.normalized * speed;
            if (through && distance > 18f) velocity.y = 2.2f;
            passer.Animator?.PlayKick(through ? 0.6f : 0.35f);
            passer.Face(delta);
            Ball.Kick(velocity, 0f, passer.TeamIndex);
            _audio.Kick(0.35f);
            CpuDecisionTimer = Random.Range(0.8f, 1.4f);
        }

        private PlayerController ChoosePassTarget(PlayerController passer, Vector2 inputDirection, bool through)
        {
            PlayerController best = null;
            float bestScore = float.NegativeInfinity;
            Vector3 desired = inputDirection.sqrMagnitude > 0.05f
                ? new Vector3(inputDirection.x, 0f, inputDirection.y).normalized
                : passer.transform.forward;
            foreach (PlayerController mate in Players[passer.TeamIndex])
            {
                if (mate == passer || mate.IsGoalkeeper) continue;
                Vector3 delta = mate.transform.position - passer.transform.position;
                float distance = delta.magnitude;
                if (distance < 2f) continue;
                float alignment = Vector3.Dot(delta.normalized, desired);
                float forwardness = (mate.transform.position.x - passer.transform.position.x) * AttackSign[passer.TeamIndex];
                float score = alignment * 3f - distance * 0.035f + (through ? forwardness * 0.08f : 0f);
                if (score > bestScore) { bestScore = score; best = mate; }
            }
            return best;
        }

        public void ExecuteShoot(PlayerController shooter, float power01, float aimSide)
        {
            Vector3 goal = TargetGoal(shooter.TeamIndex);
            Vector3 aim = goal + new Vector3(0f, 0f, Mathf.Clamp(aimSide, -1f, 1f) * 3.1f);
            Vector3 delta = aim - Ball.transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            float speed = Mathf.Lerp(16f, 34f, power01);
            Vector3 velocity = delta.normalized * speed;
            velocity.y = Mathf.Lerp(1.5f, 7.5f, power01) * Mathf.Clamp01(distance / 22f);
            float curve = -aimSide * power01 * 2.2f;
            shooter.Animator?.PlayKick(power01);
            shooter.Face(delta);
            Ball.Kick(velocity, curve, shooter.TeamIndex);
            _audio.Kick(power01);
        }

        public void AttemptTackle(PlayerController tackler)
        {
            if (_tackleCooldown > 0f || Ball.Owner == null || Ball.Owner.TeamIndex == tackler.TeamIndex) return;
            _tackleCooldown = 0.7f;
            tackler.Animator?.PlayTackle();
            float distance = Vector3.Distance(tackler.transform.position, Ball.Owner.transform.position);
            if (distance > 2.1f)
            {
                tackler.Stun(0.35f);
                return;
            }
            PlayerController victim = Ball.Owner;
            float successChance = distance < 1.3f ? 0.72f : 0.45f;
            if (Random.value < successChance)
            {
                Ball.Attach(tackler);
                victim.Stun(0.5f);
                if (tackler.TeamIndex == HumanTeam) _hud.ShowMessage("قطع رائع!", 1f);
            }
            else if (Random.value < 0.35f)
            {
                // Foul: free kick to the victim's team.
                _audio.Whistle();
                _hud.ShowMessage("خطأ! ضربة حرة", 1.8f);
                AwardSetPiece(victim.TeamIndex, victim.transform.position, victim);
            }
            else
            {
                tackler.Stun(0.6f);
            }
        }

        public void OnGoalkeeperSave(PlayerController keeper)
        {
            if (keeper.TeamIndex == HumanTeam) _hud.ShowMessage("تصدي رائع!", 1.4f);
            _audio.Kick(0.7f);
        }

        public PlayerController ClosestPlayer(int team, Vector3 position, bool excludeGoalkeeper)
        {
            PlayerController best = null;
            float bestDistance = float.MaxValue;
            foreach (PlayerController player in Players[team])
            {
                if (excludeGoalkeeper && player.IsGoalkeeper) continue;
                float d = Vector3.Distance(player.transform.position, position);
                if (d < bestDistance) { bestDistance = d; best = player; }
            }
            return best;
        }

        private void TryPickupBall()
        {
            if (Ball.Owner != null || Ball.Body.isKinematic) return;
            if (Ball.transform.position.y > 1.5f) return;
            for (int team = 0; team < 2; team++)
            {
                PlayerController closest = ClosestPlayer(team, Ball.transform.position, false);
                if (closest == null) continue;
                float reach = closest.IsGoalkeeper ? 1.6f : 1.05f;
                if (Vector3.Distance(closest.transform.position, Ball.transform.position) < reach
                    && Ball.Body.velocity.magnitude < 17f)
                {
                    Ball.Attach(closest);
                    CpuDecisionTimer = Random.Range(0.7f, 1.3f);
                    return;
                }
            }
        }

        private void SeparatePlayers()
        {
            var all = new List<PlayerController>();
            all.AddRange(Players[0]);
            all.AddRange(Players[1]);
            for (int i = 0; i < all.Count; i++)
            for (int j = i + 1; j < all.Count; j++)
            {
                Vector3 delta = all[j].transform.position - all[i].transform.position;
                delta.y = 0f;
                float distance = delta.magnitude;
                if (distance > 0.01f && distance < 0.85f)
                {
                    Vector3 push = delta.normalized * ((0.85f - distance) * 0.5f);
                    all[i].transform.position -= push;
                    all[j].transform.position += push;
                }
            }
        }

        private void CheckBallOut()
        {
            Vector3 p = Ball.transform.position;
            float hl = StadiumBuilder.PitchLength / 2f;
            float hw = StadiumBuilder.PitchWidth / 2f;

            if (Mathf.Abs(p.x) > hl && Mathf.Abs(p.z) < StadiumBuilder.GoalWidth / 2f && p.y < StadiumBuilder.GoalHeight)
            {
                int scoringTeam = p.x > 0 ? (AttackSign[0] > 0 ? 0 : 1) : (AttackSign[0] < 0 ? 0 : 1);
                OnGoal(scoringTeam);
                return;
            }
            if (Mathf.Abs(p.z) > hw + 0.5f)
            {
                int throwTeam = Ball.LastTouchTeam >= 0 ? 1 - Ball.LastTouchTeam : 0;
                Vector3 spot = new Vector3(Mathf.Clamp(p.x, -hl + 2f, hl - 2f), Ball.Radius, Mathf.Sign(p.z) * (hw - 0.6f));
                _hud.ShowMessage("رمية تماس", 1.4f);
                AwardSetPiece(throwTeam, spot, ClosestPlayer(throwTeam, spot, true));
                return;
            }
            if (Mathf.Abs(p.x) > hl + 1f)
            {
                int defendingTeam = p.x > 0 ? (AttackSign[0] > 0 ? 1 : 0) : (AttackSign[0] < 0 ? 1 : 0);
                bool corner = Ball.LastTouchTeam == defendingTeam;
                if (corner)
                {
                    int attackTeam = 1 - defendingTeam;
                    Vector3 spot = new Vector3(Mathf.Sign(p.x) * (hl - 0.7f), Ball.Radius, Mathf.Sign(p.z == 0 ? 1f : p.z) * (hw - 0.7f));
                    _hud.ShowMessage("ركنية!", 1.6f);
                    AwardSetPiece(attackTeam, spot, ClosestPlayer(attackTeam, spot, true));
                }
                else
                {
                    Vector3 spot = OwnGoal(defendingTeam) + new Vector3(AttackSign[defendingTeam] * 5.5f, Ball.Radius, 0f);
                    _hud.ShowMessage("ضربة مرمى", 1.4f);
                    AwardSetPiece(defendingTeam, spot, Players[defendingTeam][0]);
                }
            }
        }

        private void OnGoal(int scoringTeam)
        {
            _score[scoringTeam]++;
            _lastConcededTeam = 1 - scoringTeam;
            UpdateScoreHud();
            string scorerName = scoringTeam == 0 ? _homeTeam.name : _awayTeam.name;
            _hud.ShowMessage("هدف! " + scorerName, 3f);
            _audio.Goal();
            _audio.Whistle();
            foreach (PlayerController player in Players[scoringTeam])
            {
                player.Stop();
                player.Animator?.PlayCelebrate();
            }
            State = MatchState.Celebration;
            _stateTimer = 3.2f;
        }

        private void AwardSetPiece(int team, Vector3 spot, PlayerController receiver)
        {
            if (receiver == null) receiver = ClosestPlayer(team, spot, true);
            receiver.transform.position = spot + new Vector3(-AttackSign[team] * 0.8f, 0f, 0f);
            Ball.Place(spot);
            _setPieceReceiver = receiver;
            State = MatchState.SetPiece;
            _stateTimer = 1.1f;
        }

        private void UpdateScoreHud()
        {
            if (_homeTeam != null && _awayTeam != null)
                _hud.SetScore(_homeTeam, _awayTeam, _score[0], _score[1]);
        }

        private void UpdateClockHud()
        {
            float matchMinute = (_half - 1) * 45f + (_clock / halfDurationSeconds) * 45f;
            int minute = Mathf.FloorToInt(matchMinute);
            int second = Mathf.FloorToInt((matchMinute - minute) * 60f);
            _hud.SetClock(minute.ToString("00") + ":" + second.ToString("00") + "  ش" + _half);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }
    }
}
