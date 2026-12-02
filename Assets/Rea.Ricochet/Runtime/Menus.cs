// The original's rooms as MindAttic Components screens (UR-T9), filled from Core's MenuFlow, Maps and MatchSetup. Game
// adds them to the kit's front end: Players, Controls, How to play and Credits on the main menu and the in-game menu, the
// game settings (the announcer) under the kit's Settings, beside the name and
// colour. Each builder only fills a screen it is handed, so a test can build one on a stack of its own.
//   Start (U.RICO-T52, the titlescreen room's setup panel): players, shapes, type, rotation, overlap, goal, turn time and
//     bounces, each row's message on the line at the bottom while the pointer is on it, Default, and Next to Players.
//   Players (names/players rooms): who you play as (the kit's name and colour), how many AI opponents fill the empty
//     seats, how well they aim and how many aim assists everyone starts with; its Start button goes straight on to the game
//     (obj_btn_start: hosts one from the main menu, or asks the others by the match vote in a game). There is no map room:
//     every round is the random level and the point goal is set on the Start screen.
//   Map (U.RICO-T118, spike, never the default): only while maps.json's "mapRoom" is on, one step on from Players: the
//     random arena or a hand-laid map with its description, and Start. Off as shipped, so nothing reaches it.
//   Start and Players both carry a Reset to defaults (UR-T41, the original's Default button) when Game gives them a reset:
//     the whole setup back to the defaults and saved, the screen rebuilt to show it.
//   Vote to kick (UR-T14, in game only): a button for each player who may be voted out.
//   Controls, How to play (obj_slide's slides with Last/Next and a "3/9" counter), Credits.
//   Rebind controls (UR-T36): one row per key, mouse button or gamepad control the RicochetControls asset binds;
//     clicking a row's button starts an interactive rebind, saved to the active Unity.Shared profile at once.
using System;
using System.Collections.Generic;
using MindAttic.Components.Unity; // MenuScreen, MaText, MaSelect, TextStyle
using MindAttic.Components.Unity.Core; // ButtonVariant
using Rea.Ricochet.Core.Ai;
using Rea.Ricochet.Core.Arsenal;
using Rea.Ricochet.Core.Art;
using Rea.Ricochet.Core.Level;
using Rea.Ricochet.Core.Match;
using Rea.Ricochet.Core.Menu;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rea.Ricochet
{
    public static class Menus
    {
        private static readonly System.Random s_randomNameDice = new System.Random();

        /// <summary>
        /// The players room: the local player's name (and a way to change it and the colour), then the AI opponents, their
        /// skill and the aim assists, and the Start button that goes on to the game (<paramref name="next"/>, when given, labelled
        /// <paramref name="nextLabel"/> or "Start").
        /// </summary>
        public static void BuildPlayers(MenuScreen s, MatchSetup setup, string playingAs, Action changeNameAndColour, Action<MenuScreen> next,
            Action resetSetup = null, string nextLabel = null)
        {
            s.Subtitle = "Up to " + MatchRules.MaxSeats + " seats: everyone who joins, then the AI opponents.";
            AddResetButton(s, resetSetup, () => BuildPlayers(s, setup, playingAs, changeNameAndColour, next, resetSetup, nextLabel));
            if (!string.IsNullOrEmpty(playingAs))
            {
                s.AddText("You play as " + playingAs + ".", TextStyle.Label);
            }

            if (changeNameAndColour != null)
            {
                s.AddButton("Name and colour", changeNameAndColour);
            }

            s.AddRange("AI opponents", 0, MatchRules.MaxSeats - 1, setup.AiCount, v => setup.AiCount = Mathf.RoundToInt(v), wholeNumbers: true);
            s.AddRange("AI skill (every opponent)", Ai.MinSkill, Ai.MaxSkill, setup.AiSkill, v => setup.AiSkill = Mathf.RoundToInt(v), wholeNumbers: true);
            s.AddButton("Each opponent's skill and name", () => s.Stack.Push(OpponentsTitle, t => BuildOpponents(t, setup)));
            s.AddRange("Aim assists each (10 = unlimited)", 0, ArsenalRules.Unlimited, setup.AimAssists, v => setup.AimAssists = Mathf.RoundToInt(v),
                wholeNumbers: true);
            if (next != null)
            {
                s.AddButton(nextLabel ?? StartLabel, () => next(s), ButtonVariant.Primary);
            }
        }

        /// <summary>The players room's go-on button (obj_btn_start).</summary>
        public const string StartLabel = "Start";

        /// <summary>The title of the screen that sets each AI opponent apart.</summary>
        public const string OpponentsTitle = "AI opponents";

        /// <summary>
        /// UR-T28: each AI opponent's own skill (obj_btn_skillup/skilldown_playerN) and name, with the names room's default
        /// and random names buttons (obj_btn_default_names/obj_btn_random_names).
        /// </summary>
        public static void BuildOpponents(MenuScreen s, MatchSetup setup)
        {
            s.Subtitle = setup.AiCount == 0 ? "No AI opponents: add some on the Players screen." : "Set each opponent's skill (0 to 10) and name.";
            s.AddButton("Default names", () =>
            {
                setup.UseDefaultNames();
                s.Clear();
                BuildOpponents(s, setup);
            });
            s.AddButton("Random names", () =>
            {
                setup.UseRandomNames(s_randomNameDice);
                s.Clear();
                BuildOpponents(s, setup);
            });
            for (int i = 0; i < setup.AiCount; i++)
            {
                int ai = i;
                var names = new List<string> { "AI " + (ai + 1) };
                names.AddRange(AiNames.All);
                s.AddSelect("AI " + (ai + 1) + " name", names, setup.NameIndexOf(ai) + 1, v => setup.SetNameIndex(ai, v - 1));
                s.AddRange("AI " + (ai + 1) + " skill", Ai.MinSkill, Ai.MaxSkill, setup.SkillOf(ai), v => setup.SetSkill(ai, Mathf.RoundToInt(v)),
                    wholeNumbers: true);
            }
        }

        /// <summary>
        /// U.RICO-T118: the optional map room (only while <see cref="Maps.MapRoomEnabled"/>): the maps it offers
        /// (<see cref="Maps.InMapRoom"/>, the random arena first) with the chosen one's description, then <paramref name="start"/>,
        /// labelled <paramref name="startLabel"/>, which goes on into the game.
        /// </summary>
        public static void BuildMap(MenuScreen s, MatchSetup setup, string startLabel, Action start, Action resetSetup = null)
        {
            s.Subtitle = "Pick where to play: the random arena, as the original played, or a hand-laid map.";
            AddResetButton(s, resetSetup, () => BuildMap(s, setup, startLabel, start, resetSetup));
            IReadOnlyList<MapInfo> offered = Maps.InMapRoom;
            var names = new List<string>();
            int chosen = 0;
            for (int i = 0; i < offered.Count; i++)
            {
                names.Add(offered[i].Name);
                if (offered[i].Index == setup.Map)
                {
                    chosen = i;
                }
            }

            setup.Map = offered[chosen].Index; // a map the room does not offer (the practice range) is the random arena
            MaText description = null;
            s.AddSelect("Map", names, chosen, v =>
            {
                setup.Map = offered[Mathf.Clamp(v, 0, offered.Count - 1)].Index;
                if (description != null)
                {
                    description.Text = Maps.At(setup.Map).Description;
                }
            });
            description = s.AddText(Maps.At(setup.Map).Description, TextStyle.Muted);
            if (start != null)
            {
                s.AddButton(startLabel, start, ButtonVariant.Primary);
            }
        }

        // The goal: one round, or first to 500 ... 10000 points (obj_btn_goal_less / more).
        private static MaSelect AddGoal(MenuScreen s, MatchSetup setup)
        {
            var goals = new List<string>();
            var values = new List<int>();
            int goal = MatchSetup.OneRound;
            do
            {
                values.Add(goal);
                goals.Add(MatchSetup.DescribeGoal(goal));
                goal = MatchSetup.NextGoal(goal);
            }
            while (goal != MatchSetup.OneRound);

            return s.AddSelect("Goal", goals, Math.Max(0, values.IndexOf(setup.Goal)), v => setup.Goal = values[Mathf.Clamp(v, 0, values.Count - 1)]);
        }

        /// <summary>The Start screen's shape types, in <see cref="ShapeKind"/> order.</summary>
        public static readonly string[] ShapeTypeNames = { "Abstract", "Triangles", "Bars", "Circles", "Squares", "Random" };

        /// <summary>The Start screen's rotations, in <see cref="LevelSeeds.Rotations"/> order.</summary>
        public static readonly string[] RotationNames = { "None", "45 degrees", "90 degrees", "360 degrees" };

        /// <summary>The name of the Start screen's hover line, for tests.</summary>
        public const string TipName = "Tip";

        /// <summary>
        /// U.RICO-T52, the Start screen: the titlescreen room's setup panel (obj_btn_players / polygons / shapes / rotation /
        /// overlap / goal / turntime / bounces with their less and more arrows, obj_btn_default) as the first setup screen.
        /// The control under the pointer (or the keyboard's focus) shows its message on the line at the bottom, as the
        /// original drew it; Next goes on to the players room (<paramref name="next"/>).
        /// </summary>
        public static void BuildSetup(MenuScreen s, MatchSetup setup, Action<MenuScreen> next, Action resetSetup = null)
        {
            s.Subtitle = "Set up the match: who plays, the arena's shapes and the rules.";
            MaText tip = null;
            Action<string> show = name =>
            {
                if (tip != null)
                {
                    tip.Text = MenuFlow.Tip(name);
                }
            };

            MaButton reset = AddResetButton(s, resetSetup, () => BuildSetup(s, setup, next, resetSetup));
            Hover(s, reset, "defaults", show);
            Hover(s, s.AddRange("Players (AI opponents)", 0, MatchRules.MaxSeats - 1, setup.AiCount, v => setup.AiCount = Mathf.RoundToInt(v),
                wholeNumbers: true), "players", show);
            var counts = new List<string>();
            foreach (int count in LevelSeeds.ShapeCounts)
            {
                counts.Add(count.ToString());
            }

            Hover(s, s.AddSelect("Shapes", counts, Math.Max(0, Array.IndexOf(LevelSeeds.ShapeCounts, setup.ShapeCount)),
                v => setup.ShapeCount = LevelSeeds.ShapeCounts[Mathf.Clamp(v, 0, LevelSeeds.ShapeCounts.Length - 1)]), "shapes", show);
            Hover(s, s.AddSelect("Type", ShapeTypeNames, (int)setup.ShapeType,
                v => setup.ShapeType = (ShapeKind)Mathf.Clamp(v, 0, ShapeTypeNames.Length - 1)), "type", show);
            Hover(s, s.AddSelect("Rotation", RotationNames, Math.Max(0, Array.IndexOf(LevelSeeds.Rotations, setup.Rotation)),
                v => setup.Rotation = LevelSeeds.Rotations[Mathf.Clamp(v, 0, LevelSeeds.Rotations.Length - 1)]), "rotation", show);
            Hover(s, s.AddToggle("Overlap", setup.Overlap, v => setup.Overlap = v), "overlap", show);
            Hover(s, AddGoal(s, setup), "goal", show);
            Hover(s, s.AddRange("Turn time (seconds)", MatchSetup.MinTurnSeconds, MatchSetup.MaxTurnSeconds, setup.TurnSeconds,
                v => setup.TurnSeconds = Mathf.RoundToInt(v), wholeNumbers: true), "turnTime", show);
            Hover(s, s.AddRange("Bounces", 1, MatchSetup.MaxBouncesLimit, setup.MaxBounces, v => setup.MaxBounces = Mathf.RoundToInt(v),
                wholeNumbers: true), "bounces", show);
            tip = s.AddText(string.Empty, TextStyle.Muted);
            tip.name = TipName;
            if (next != null)
            {
                Hover(s, s.AddButton("Next: " + MenuFlow.Title(MenuFlow.Next(Room.Setup)), () => next(s), ButtonVariant.Primary), "next", show);
            }
        }

        // The hover message of a control: its whole row (label and all) shows it while the pointer or the focus is on it.
        private static void Hover(MenuScreen s, Component control, string tip, Action<string> show)
        {
            if (control == null)
            {
                return;
            }

            Transform row = control.transform;
            while (row.parent != null && row.parent != s.Items)
            {
                row = row.parent;
            }

            MenuTip hover = row.gameObject.GetComponent<MenuTip>();
            if (hover == null)
            {
                hover = row.gameObject.AddComponent<MenuTip>();
            }

            hover.Name = tip;
            hover.Show = show;
        }

        /// <summary>The label of the setup screens' Default button (UR-T41, the original's obj_btn_default).</summary>
        public const string ResetSetupLabel = "Reset to defaults";

        // UR-T41: the setup screens' Default button, when the screen is given a reset: it puts every choice of the setup
        // (players, map and settings rooms alike) back to the defaults, then rebuilds the screen so it shows them.
        private static MaButton AddResetButton(MenuScreen s, Action resetSetup, Action rebuild)
        {
            if (resetSetup == null)
            {
                return null;
            }

            return s.AddButton(ResetSetupLabel, () =>
            {
                resetSetup();
                s.Clear();
                rebuild();
            }, ButtonVariant.Danger);
        }

        /// <summary>The settings room's announcements box: the personality on the air, and how often they speak.</summary>
        public static void AddGameSettings(MenuScreen s, MatchSetup setup)
        {
            s.AddSection(MenuFlow.Title(Room.Settings));
            var voices = new List<string>();
            foreach (AnnouncerVoice voice in Announcer.Voices)
            {
                voices.Add(voice.Name);
            }

            s.AddSelect("Announcer", voices, setup.AnnouncerVoice, v => setup.AnnouncerVoice = v);
            s.AddRange("Announcements (0 off, 1 every time, 4 rarely)", 0, Announcer.MaxFrequency, setup.Announcements,
                v => setup.Announcements = Mathf.RoundToInt(v), wholeNumbers: true);
            AddMatchRules(s, setup);
        }

        /// <summary>
        /// UR-T25: the original's settings room rules: the turn time, bounces and damage (obj_btn_turntime/bounces/damage_less/more),
        /// each weapon's and item's box and starting count (obj_checkbox_* and the count arrows), the drops' boxes and
        /// pause_redirector.
        /// </summary>
        public static void AddMatchRules(MenuScreen s, MatchSetup setup)
        {
            s.AddSection("Match rules");
            s.AddRange("Turn time (seconds)", MatchSetup.MinTurnSeconds, MatchSetup.MaxTurnSeconds, setup.TurnSeconds,
                v => setup.TurnSeconds = Mathf.RoundToInt(v), wholeNumbers: true);
            s.AddRange("Bounces a shot makes", 1, MatchSetup.MaxBouncesLimit, setup.MaxBounces, v => setup.MaxBounces = Mathf.RoundToInt(v), wholeNumbers: true);
            var damages = new List<string>();
            int damageIndex = 0;
            for (int d = 0; d < MatchSetup.DamageChoices.Length; d++)
            {
                damages.Add(MatchSetup.DamageChoices[d].ToString());
                if (MatchSetup.DamageChoices[d] <= setup.WeaponDamage)
                {
                    damageIndex = d;
                }
            }

            s.AddSelect("Weapon damage", damages, damageIndex,
                v => setup.WeaponDamage = MatchSetup.DamageChoices[Mathf.Clamp(v, 0, MatchSetup.DamageChoices.Length - 1)]);
            s.AddSection("Weapons (on, and how many each player starts with; 10 = unlimited)");
            for (int i = 0; i < ArsenalRules.Kinds; i++)
            {
                var weapon = (Weapon)i;
                string name = ArsenalRules.Name(weapon);
                s.AddToggle(name + " in play", setup.WeaponOn(weapon), v => setup.SetWeaponOn(weapon, v));
                s.AddRange(name + " at the start", 0, ArsenalRules.Unlimited, setup.WeaponCount(weapon), v => setup.SetWeaponCount(weapon, Mathf.RoundToInt(v)),
                    wholeNumbers: true);
            }

            s.AddSection("Items (on, and how many each player starts with; the aim assists are on the Players screen)");
            for (int i = 0; i < ArsenalRules.Kinds; i++)
            {
                var item = (Item)i;
                string name = ArsenalRules.Name(item);
                s.AddToggle(name + " in play", setup.ItemOn(item), v => setup.SetItemOn(item, v));
                if (item != Item.AimAssist)
                {
                    s.AddRange(name + " at the start", 0, ArsenalRules.Unlimited, setup.ItemCount(item), v => setup.SetItemCount(item, Mathf.RoundToInt(v)),
                        wholeNumbers: true);
                }
            }

            s.AddSection("Drops");
            s.AddToggle("Weapon drops", setup.DropOn(DropKind.Weapon), v => setup.SetDropOn(DropKind.Weapon, v));
            s.AddToggle("Item drops", setup.DropOn(DropKind.Item), v => setup.SetDropOn(DropKind.Item, v));
            s.AddToggle("Health drops", setup.DropOn(DropKind.Health), v => setup.SetDropOn(DropKind.Health, v));
            s.AddToggle("Random drops", setup.DropOn(DropKind.Powerup), v => setup.SetDropOn(DropKind.Powerup, v));
            s.AddToggle("Pause redirectors once placed", setup.PauseRedirector, v => setup.PauseRedirector = v);
            s.AddToggle("Fog of war", setup.FogOfWar, v => setup.FogOfWar = v);
        }

        /// <summary>The controls room: a line a binding.</summary>
        public static void BuildControls(MenuScreen s)
        {
            // obj_keyboardlayout, centred in the controls room, redrawn for the bindings as they are now (U.RICO-T54)
            KeyboardPictureView.Attach(AddPicture(s, MenuLooks.KeyboardLayout, 300f));
            foreach (ControlBinding binding in MenuFlow.Controls)
            {
                s.AddText(binding.Keys + "   " + binding.Action);
            }
        }

        /// <summary>
        /// The rebind screen (UR-T36): one row per control the RicochetControls asset binds (a composite action's
        /// keyboard half and its gamepad half as separate rows, since each is its own control to press), the button
        /// showing what triggers it now and starting an interactive rebind on click, and a Reset to defaults. A
        /// change is saved to the active Unity.Shared profile the moment it completes, so it is kept for every
        /// session (<see cref="InputBindings"/>).
        /// </summary>
        // The one rebind in progress, if any: StartRebind cancels it before starting another (two rows pending at
        // once would race for which one re-enables the map), and leaving the screen any way at all - Back, closing
        // the in-game menu, navigating elsewhere - cancels it too, so the Gameplay map can never come back disabled.
        private static InputActionRebindingExtensions.RebindingOperation _activeRebind;

        public static void BuildRebind(MenuScreen s)
        {
            s.Hidden -= CancelActiveRebind; // BuildRebind re-runs itself (Reset to defaults), so guard against a
            s.Hidden += CancelActiveRebind; // second subscription to the same screen's Hidden event.

            s.Subtitle = "Click a control, then press, click or move the one you want instead. Esc cancels.";
            s.AddButton("Reset to defaults", () =>
            {
                InputBindings.ResetToDefaults();
                s.Clear();
                BuildRebind(s);
            }, ButtonVariant.Danger);

            foreach (InputAction action in InputBindings.Gameplay.actions)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (action.bindings[i].isComposite)
                    {
                        continue; // the composite's own entry carries no control; its parts (below) are what rebinds
                    }

                    int bindingIndex = i;
                    MaRow row = s.AddRow(equalWidths: false);
                    row.AddText(action.name, TextStyle.Label);
                    row.AddFlexibleSpace();
                    MaButton button = null;
                    button = row.AddButton(DescribeBinding(action, bindingIndex), () => StartRebind(action, bindingIndex, button));
                }
            }
        }

        private static string DescribeBinding(InputAction action, int bindingIndex) =>
            action.bindings[bindingIndex].ToDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions);

        // Cancelling fires the pending operation's own OnCancel callback (synchronously), which restores its
        // button's label and re-enables its map - so this alone is enough to undo whatever StartRebind did.
        private static void CancelActiveRebind() => _activeRebind?.Cancel();

        private static void StartRebind(InputAction action, int bindingIndex, MaButton button)
        {
            CancelActiveRebind();

            InputActionMap map = action.actionMap;
            map.Disable();
            button.Label = "Press a control...";
            _activeRebind = action.PerformInteractiveRebinding(bindingIndex)
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnComplete(op =>
                {
                    _activeRebind = null;
                    op.Dispose();
                    InputBindings.Save();
                    button.Label = DescribeBinding(action, bindingIndex);
                    map.Enable();
                })
                .OnCancel(op =>
                {
                    _activeRebind = null;
                    op.Dispose();
                    button.Label = DescribeBinding(action, bindingIndex);
                    map.Enable();
                })
                .Start();
        }

        /// <summary>The how-to-play room: one slide at a time, with its counter and Last / Next (wrapping).</summary>
        public static void BuildHowToPlay(MenuScreen s, int first = 0)
        {
            int slide = MenuFlow.ClampSlide(first);
            MaText counter = s.AddText(string.Empty, TextStyle.Caption);
            // obj_slide's spr_howtoplay1, its counter over it and its text under it; the slide's pictures on it (U.RICO-T54)
            UnityEngine.UI.Image frame = AddPicture(s, MenuLooks.HowToPlaySlide, 300f);
            MaText title = s.AddText(string.Empty, TextStyle.Heading);
            MaText body = s.AddText(string.Empty);

            void Show()
            {
                Slide shown = MenuFlow.Slides[slide];
                counter.Text = MenuFlow.SlideCounter(slide);
                title.Text = shown.Title;
                body.Text = string.Join("\n\n", shown.Lines);
                ShowSlidePictures(frame, shown);
            }

            MaRow row = s.AddRow();
            row.AddButton("Last", () =>
            {
                slide = MenuFlow.PreviousSlide(slide);
                Show();
            });
            row.AddButton("Next", () =>
            {
                slide = MenuFlow.NextSlide(slide);
                Show();
            }, ButtonVariant.Primary);
            Show();
        }

        /// <summary>The name of a slide picture on the how-to-play frame (followed by its sprite), for tests.</summary>
        public const string SlideImageName = "Slide image";

        // U.RICO-T54: the slide's pictures (menu.json's "images") on the black frame, in Core's SlidePicture slots, each in
        // its own proportions; a sprite the catalogue lacks leaves its slot empty.
        private static void ShowSlidePictures(UnityEngine.UI.Image frame, Slide slide)
        {
            if (frame == null)
            {
                return;
            }

            Transform parent = frame.transform;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject old = parent.GetChild(i).gameObject;
                old.SetActive(false);
                UnityEngine.Object.Destroy(old);
            }

            IReadOnlyList<PictureRect> slots = SlidePicture.Slots(slide.Images.Count);
            float w = (float)SlidePicture.Width;
            float h = (float)SlidePicture.Height;
            for (int i = 0; i < slots.Count; i++)
            {
                Sprite sprite = GameArt.Frame(slide.Images[i]);
                if (sprite == null)
                {
                    continue;
                }

                PictureRect r = slots[i];
                var rect = new GameObject(SlideImageName + ": " + slide.Images[i], typeof(RectTransform)).GetComponent<RectTransform>();
                rect.gameObject.layer = parent.gameObject.layer;
                rect.SetParent(parent, false);
                rect.anchorMin = new Vector2((float)r.X / w, 1f - (float)r.Bottom / h);
                rect.anchorMax = new Vector2((float)r.Right / w, 1f - (float)r.Y / h);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                UnityEngine.UI.Image image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
        }

        /// <summary>
        /// The kick room (UR-T14), off the in-game menu: a button for each player this peer may vote to kick (Core's
        /// <see cref="VoteMenu.KickTargets"/>: not themselves, not the host, not an AI), each starting that vote through
        /// <paramref name="startKick"/> with their client id; or a line saying there is nobody.
        /// </summary>
        public static void BuildKick(MenuScreen s, IEnumerable<VoteMember> roster, Action<ulong> startKick)
        {
            IReadOnlyList<VoteMember> targets = VoteMenu.KickTargets(roster);
            s.Subtitle = targets.Count == 0 ? VoteMenu.NobodyToKick : VoteMenu.KickSubtitle;
            foreach (VoteMember target in targets)
            {
                ulong clientId = target.ClientId;
                s.AddButton(VoteMenu.KickButton(target.Name), () => startKick?.Invoke(clientId), ButtonVariant.Danger);
            }
        }

        /// <summary>The name of the picture a screen shows (U.RICO-T78), for tests.</summary>
        public const string PictureName = "GML picture";

        /// <summary>
        /// U.RICO-T78: the room's picture (its GML sprite <paramref name="sprite"/>) at the top of the screen, as wide as the card
        /// and at most <paramref name="maxHeight"/> tall, in its own proportions; nothing when the catalogue lacks it.
        /// </summary>
        public static UnityEngine.UI.Image AddPicture(MenuScreen s, string sprite, float maxHeight)
        {
            Sprite picture = GameArt.Frame(sprite);
            if (picture == null)
            {
                return null;
            }

            var rect = new GameObject(PictureName + ": " + sprite, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = s.Items.gameObject.layer;
            rect.SetParent(s.Items, false);
            UnityEngine.UI.Image image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = picture;
            image.preserveAspect = true;
            image.raycastTarget = false;
            UnityEngine.UI.LayoutElement size = rect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            float height = Mathf.Min(maxHeight, picture.rect.height);
            size.minHeight = size.preferredHeight = height;
            size.flexibleWidth = 1f;
            return image;
        }

        /// <summary>
        /// The credits room: obj_creditsimage's picture where the room centred it, with the credits rolling up over it
        /// (U.RICO-T55, <see cref="CreditsRollView"/>); a plain list, a line each, when the picture's art is missing.
        /// </summary>
        public static void BuildCredits(MenuScreen s)
        {
            UnityEngine.UI.Image picture = AddPicture(s, MenuLooks.CreditsImage, 360f);
            if (picture != null)
            {
                CreditsRollView.Create(picture, MenuFlow.Credits);
                return;
            }

            bool first = true;
            foreach (string line in CreditsRoll.Lines(MenuFlow.Credits))
            {
                s.AddText(line, first ? TextStyle.Heading : TextStyle.Body);
                first = false;
            }
        }
    }
}
