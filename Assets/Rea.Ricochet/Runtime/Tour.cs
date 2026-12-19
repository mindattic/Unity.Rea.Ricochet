// U.RICO-T250: the filmable tour. Launched with --tour, Game walks the rooms a visitor would see (Game.RunTour) and hosts
// practice matches against the AI, looping until Esc. This class is the tour's pair of hands in a match: on the local
// player's turn it plans a shot the way an AI seat does (Ai.Plan, the original's check_ai) and plays it through the same
// on-screen controls a click on the turn and fire buttons feeds (OnScreenControls), so the preview, the barrel's sound and
// every shot go through the player's own input path. Opt-in only: an ordinary launch never creates it.
using System;
using System.Linq;
using Rea.Ricochet.Core.Ai;
using Rea.Ricochet.Core.Match;
using Unity.Multiplayer; // NetSession
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rea.Ricochet
{
    public sealed class Tour : MonoBehaviour
    {
        /// <summary>How well the tour's player shoots (0-10, the AI skill scale): good, not perfect, so rounds run on.</summary>
        public const int PilotSkill = 8;

        /// <summary>Seconds the tour's player "thinks" on its turn before it starts turning the barrel.</summary>
        public const float ThinkSeconds = 1.2f;

        /// <summary>Seconds it holds on target, the preview drawn, before it fires.</summary>
        public const float HoldSeconds = 0.8f;

        /// <summary>The longest the tour stays in one match, in seconds from its first turn, before it leaves for the next.</summary>
        public static float MatchSeconds { get; set; } = 90f;

        private readonly System.Random _dice = new System.Random();
        private AiPlan _plan;
        private float _turnStarted = -1f;
        private float _onTarget = -1f;

        /// <summary>True when the process was launched with --tour.</summary>
        public static bool Requested { get; } = Array.Exists(Environment.GetCommandLineArgs(), a => a == "--tour");

        /// <summary>The session whose local player the tour plays for (set by Game once a match is up).</summary>
        public NetSession Session { get; set; }

        public static Tour Create()
        {
            // U.RICO-T251: the recorder takes focus; the tour keeps playing without it.
            Application.runInBackground = true;
            var go = new GameObject("Tour");
            DontDestroyOnLoad(go);
            return go.AddComponent<Tour>();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Debug.Log("[Tour] Esc: quitting.");
                Application.Quit();
                return;
            }

            Pilot();
        }

        private void OnDisable()
        {
            OnScreenControls.Reset();
        }

        private void Pilot()
        {
            OnScreenControls.Turn = 0f;
            Player me = Session != null ? Player.In(Session).FirstOrDefault(p => p.IsLocalHuman) : null;
            if (me == null || me.ShotInFlight || me.Moved || !Turns.MayFire(Session, me.Seat)
                || Turns.For(Session) == null || Turns.For(Session).MatchPhase != MatchPhase.Aiming)
            {
                _plan = null;
                _turnStarted = -1f;
                _onTarget = -1f;
                return;
            }

            if (_turnStarted < 0f)
            {
                _turnStarted = Time.time;
            }

            if (Time.time - _turnStarted < ThinkSeconds)
            {
                return;
            }

            if (_plan == null)
            {
                _plan = Ai.Plan(Arena.ToCore(me.Position), Arena.SeatTarget(me.Seat), Arena.LevelFor(Session, me.Seat),
                    Arena.Targets(Session), PilotSkill, _dice, Arena.Rules);
            }

            double left = Ai.Difference(me.ShownHeading, _plan.Heading);
            if (Math.Abs(left) > 0.01)
            {
                double step = Arena.Rules.DegreesPerSecond * Mathf.Max(Time.deltaTime, 0.0001f);
                OnScreenControls.Turn = (float)Math.Max(-1, Math.Min(1, left / step));
                _onTarget = -1f;
                return;
            }

            if (_onTarget < 0f)
            {
                _onTarget = Time.time;
            }

            if (Time.time - _onTarget >= HoldSeconds)
            {
                OnScreenControls.Fire.Click();
                _onTarget = float.MaxValue; // one press per turn; the next turn starts the plan over
            }
        }
    }
}
