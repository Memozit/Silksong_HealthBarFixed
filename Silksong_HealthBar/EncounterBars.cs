using System;
using HutongGames.PlayMaker;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HealthbarPlugin
{
    // Read-only adapters. Only the three matching rooms inspect their Boss Scene root.
    // No FSM actions, callbacks, damage amounts or victory conditions are replaced.
    internal abstract class EncounterBars
    {
        private static EncounterBars active;
        private static GameObject host;
        private static Scene pendingScene;
        private static string pendingRoom;
        private static int attempts;
        private static float retryAt;
        private BossHealthBar view;
        private float lastHit = float.NegativeInfinity;
        protected string Name;
        protected int Max;
        protected abstract int Current();
        protected virtual bool Owns(HealthManager owner) => false;
        internal virtual int DamageHp(HealthManager owner) => owner.hp;

        internal static void Enter(Scene scene, GameObject uiHost)
        {
            Clear();
            if (!scene.IsValid() || !scene.isLoaded) return;
            var room = scene.name.ToLowerInvariant();
            if (room != "cradle_03" && room != "bellway_centipede_arena" && room != "belltown_08") return;
            host = uiHost;
            pendingScene = scene;
            pendingRoom = room;
            attempts = 3;
            TryBind(Time.unscaledTime);
        }

        private static void TryBind(float now)
        {
            // Some rooms become active before PlayMaker has populated its variables.
            // Bound the retries and never search the scene in the normal draw loop.
            if (host == null || !pendingScene.IsValid() || !pendingScene.isLoaded) { Clear(); return; }
            --attempts;
            retryAt = now + (attempts == 2 ? 0.25f : 0.75f);
            try
            {
                foreach (var root in pendingScene.GetRootGameObjects())
                {
                    if (root.name != "Boss Scene") continue;
                    Bind(pendingRoom, root.transform, host);
                    if (active != null) { attempts = 0; return; }
                }
            }
            catch (Exception ex) { if (attempts == 0) Fail(ex); return; }
            if (attempts == 0)
            {
                Plugin.logger?.LogInfo($"[BossBar] {pendingRoom} uses normal tracking. Encounter data unavailable.");
                Clear();
            }
        }

        private static void Bind(string room, Transform root, GameObject uiHost)
        {
            host = uiHost;
            if (room == "bellway_centipede_arena")
            {
                var head = Manager(root, "Giant Centipede Head");
                var tail = Manager(root, "Giant Centipede Butt");
                if (head != null && tail != null && head != tail && head.SendDamageTo == null && tail.SendDamageTo == null)
                    active = new Bell(head, tail);
            }
            else if (room == "cradle_03")
            {
                var silk = Manager(root, "Silk Boss");
                if (silk != null) active = Silk.Create(silk);
            }
            else if (room == "belltown_08")
            {
                var effigy = root.Find("Wisp Pyre Effigy");
                if (effigy != null) active = Flame.Create(effigy);
            }
            if (active != null && active.Max <= 0) active = null;
        }

        private static HealthManager Manager(Transform root, string name)
        {
            var part = root.Find(name);
            return part != null ? part.GetComponent<HealthManager>() : null;
        }

        private static PlayMakerFSM Machine(Transform part, string name)
        {
            if (part == null) return null;
            foreach (var machine in part.GetComponents<PlayMakerFSM>())
                if (machine != null && machine.FsmName == name) return machine;
            return null;
        }

        internal static EncounterBars For(HealthManager owner) =>
            active != null && active.Owns(owner) ? active : null;

        internal void Hit() => lastHit = Time.unscaledTime;
        internal void Stop()
        {
            lastHit = float.NegativeInfinity;
            DropView();
        }

        private void DropView()
        {
            if (view != null) view.Retire();
            view = null;
        }

        internal static void Refresh() => active?.DropView();

        internal static void Clear()
        {
            var old = active;
            active = null;
            host = null;
            attempts = 0;
            pendingScene = default;
            pendingRoom = null;
            old?.DropView();
        }

        private static void Fail(Exception error)
        {
            Clear();
            Plugin.logger?.LogWarning($"[BossBar] Falling back to regular bars. {error.Message}");
        }

        internal static void Tick(float now)
        {
            if (attempts > 0 && now >= retryAt) TryBind(now);
            if (active == null) return;
            try { active.Draw(now); }
            catch (Exception ex) { Fail(ex); }
        }

        private void Draw(float now)
        {
            int current = Current();
            if (current <= 0 || host == null || Max > Plugin.BossMaxHealth.Value)
            {
                Stop();
                return;
            }
            if (!Plugin.ShowBossHealthBar.Value || now - lastHit >= HealthBarCoordinator.Delay(true))
            {
                DropView();
                return;
            }
            if (view == null) view = host.AddComponent<BossHealthBar>();
            view.ShowEncounter(Name, Math.Min(current, Max), Max);
        }

        private sealed class Bell : EncounterBars
        {
            private readonly HealthManager head, tail;
            internal Bell(HealthManager first, HealthManager second)
            {
                head = first;
                tail = second;
                Name = "Giant Centipede Head";
                Max = checked(HealthBarCoordinator.InitialMaximum(head) + HealthBarCoordinator.InitialMaximum(tail));
            }

            protected override bool Owns(HealthManager owner) => owner == head || owner == tail;

            protected override int Current()
            {
                if (head == null || tail == null || head.isDead || tail.isDead ||
                    (!head.isActiveAndEnabled && !tail.isActiveAndEnabled)) return 0;
                // The encounter adds the signed values. One end may be below zero.
                return (int)Math.Max(0L, Math.Min(Max, (long)head.hp + tail.hp));
            }
        }

        private sealed class Silk : EncounterBars
        {
            private HealthManager boss;
            private PlayMakerFSM control;
            private readonly int[] future = new int[6];
            private int phase;

            internal static Silk Create(HealthManager owner)
            {
                var fsm = Machine(owner.transform, "Phase Control");
                if (fsm == null) return null;
                var tracker = new Silk { boss = owner, control = fsm, Name = "Silk Boss" };
                for (int i = 5; i >= 0; --i)
                {
                    var hp = fsm.FsmVariables.FindFsmInt("P" + (i + 1) + " HP");
                    if (hp == null || hp.Value <= 0) return null;
                    tracker.future[i] = tracker.Max;
                    tracker.Max = checked(tracker.Max + hp.Value);
                }
                return tracker;
            }

            protected override bool Owns(HealthManager owner) => owner == boss;

            private int Remaining()
            {
                // Stagger and cutscene states between P3 and P4 keep the previous
                // budget. A new P1 also resets the estimate on a retry.
                switch (control.ActiveStateName)
                {
                    case "P1": case "Set P1": case "HP Check 1": phase = 0; break;
                    case "P2": case "Set P2": case "HP Check 2": phase = 1; break;
                    case "P3": case "Set P3": case "Set P3 Web Strand": case "HP Check 3": phase = 2; break;
                    case "P4": case "Set P4": case "HP Check 4": phase = 3; break;
                    case "P5": case "Set P5": case "HP Check 5": phase = 4; break;
                    case "P6": case "Set P6": case "HP Check 6": phase = 5; break;
                }
                return (int)Math.Min(Max, (long)future[phase] + boss.hp);
            }

            internal override int DamageHp(HealthManager owner) => control == null ? owner.hp : Remaining();
            protected override int Current() =>
                boss == null || control == null || !boss.isActiveAndEnabled || boss.isDead ? 0 : Remaining();
        }

        private sealed class Flame : EncounterBars
        {
            private PlayMakerFSM summon;
            private FsmBool coreExposed;
            private readonly FsmInt[] health = new FsmInt[5];
            private readonly PlayMakerFSM[] parts = new PlayMakerFSM[5];
            private readonly bool[] broken = new bool[5];
            private int previous;
            private static readonly string[] Suffix = { "BL", "BR", "TL", "TR" };

            internal static Flame Create(Transform effigy)
            {
                var tracker = new Flame { Name = "Wisp Pyre Effigy" };
                tracker.summon = Machine(effigy, "Summon Control");
                if (tracker.summon != null)
                    tracker.coreExposed = tracker.summon.FsmVariables.FindFsmBool("Core Exposed");
                for (int i = 0; i < 5; ++i)
                {
                    var fsm = i == 4 ? Machine(effigy, "Take Damage") :
                        Machine(effigy.Find("Brazier Arm " + Suffix[i]), "wisp_brazier_arm");
                    if (fsm == null) return null;
                    var hp = fsm.FsmVariables.FindFsmInt("HP");
                    if (hp == null || hp.Value <= 0) return null;
                    tracker.parts[i] = fsm;
                    tracker.health[i] = hp;
                    tracker.Max = checked(tracker.Max + hp.Value);
                }
                tracker.previous = tracker.Max;
                return tracker;
            }

            protected override int Current()
            {
                if (parts[4] == null || !parts[4].gameObject.activeInHierarchy) return 0;
                if (summon != null)
                {
                    switch (summon.ActiveStateName)
                    {
                        case "Final Hit": case "Deactivate Pods": case "Body Burn": case "Body Burst":
                        case "Core Land": case "Core Steam": case "Core Explode": case "Award":
                        case "Defeated": case "End": return 0;
                        case "Set HP": case "Retry":
                            Array.Clear(broken, 0, broken.Length);
                            previous = Max;
                            return 0;
                    }
                }
                long total = 0;
                for (int i = coreExposed != null && coreExposed.Value ? 4 : 0; i < 5; ++i)
                {
                    var state = parts[i] != null ? parts[i].ActiveStateName : null;
                    int hp = health[i].Value;
                    // Hit-count breaks can retire a lantern with positive HP.
                    if (hp <= 0 || parts[i] == null || state == "Break" || state == "Pop Core") broken[i] = true;
                    else if (state == "Light Up") broken[i] = false;
                    if (broken[i])
                    {
                        if (i == 4) return 0;
                        continue;
                    }
                    total += hp;
                }
                int value = (int)Math.Min(Max, total);
                // No HitInstance or reliable player attribution for lanterns.
                // Only update the meter, never fabricate a damage popup.
                if (value < previous) Hit();
                previous = value;
                return value;
            }
        }
    }
}
