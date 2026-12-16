using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace HealthbarPlugin
{
    internal static class HealthBarCoordinator
    {
        // A life can outlive the nested call that killed/pooled it. Never look up the
        // new life from an old postfix. Only recently hit targets need a frame tick.
        internal sealed class Life
        {
            internal HealthManager Owner;
            internal Collider2D Collider;
            internal HealthBarView View;
            internal EncounterBars Encounter;
            internal int Hp => Encounter == null ? Owner.hp : Encounter.DamageHp(Owner);
            internal int Max, Last, Index = -1;
            internal int FinalHp;
            internal readonly int SceneGeneration = generation;
            internal float LastHit;
            internal long Accounted;
            internal bool Ended;
        }

        internal readonly struct Hit
        {
            internal readonly Life Life;
            internal readonly int Before;
            internal readonly long Previous;
            internal readonly bool Hero;
            internal readonly Vector3 Position;

            internal Hit(Life life, bool hero)
            {
                Life = life;
                Before = life.Hp;
                Previous = life.Accounted;
                Hero = hero;
                Position = hero && Plugin.ShowDamageText.Value ? life.Owner.transform.position : default;
            }
        }

        private static readonly FieldInfo InitialHp = AccessTools.Field(typeof(HealthManager), "initHp");
        private static ConditionalWeakTable<HealthManager, Life> lives = new ConditionalWeakTable<HealthManager, Life>();
        private static readonly List<Life> Active = new List<Life>();
        private static int generation;
        private static int errors;
        internal static bool HasWork => Active.Count != 0;

        internal static int InitialMaximum(HealthManager owner) =>
            InitialHp?.GetValue(owner) is int initial ? Math.Max(initial, owner.hp) : owner.hp;

        internal static float Delay(bool boss) =>
            boss && Plugin.BossHideDelay.Value > 0f ? Math.Max(0.1f, Plugin.BossHideDelay.Value) : Plugin.HealthBarHideDelay.Value;

        private static bool Alive(HealthManager owner) =>
            owner != null && !owner.isDead && owner.hp > 0 && owner.isActiveAndEnabled;

        internal static Hit Begin(HealthManager owner, bool hero)
        {
            if (!Plugin.Ready || owner == null || owner.isDead || !owner.isActiveAndEnabled) return default;
            try { return Capture(owner, hero); }
            catch (Exception error)
            {
                End(owner);
                Report(error);
                return default;
            }
        }

        private static Hit Capture(HealthManager owner, bool hero)
        {
            if (!Plugin.ShowDamageText.Value && !Plugin.ShowEnemyHealthBar.Value && !Plugin.ShowBossHealthBar.Value)
                return default;
            var special = EncounterBars.For(owner);
            if (owner.hp <= 0 && special == null) return default;
            if (lives.TryGetValue(owner, out var life) && life.Encounter != special)
            {
                End(owner);
                life = null;
            }
            if (life == null)
            {
                if (!hero || owner.hp > Plugin.BossMaxHealth.Value) return default;
                int max = InitialMaximum(owner);
                if (special == null && (max <= 0 || max > Plugin.BossMaxHealth.Value)) return default;
                life = new Life { Owner = owner, Max = max, Encounter = special,
                    Collider = special == null ? owner.GetComponent<Collider2D>() : null };
                lives.Add(owner, life);
            }
            return new Hit(life, hero);
        }

        internal static void Finish(Hit hit)
        {
            var life = hit.Life;
            if (life == null || !Plugin.Ready || life.SceneGeneration != generation) return;
            try
            {
                var owner = life.Owner;
                if (owner == null) { End(owner); return; }
                // For nested hits, subtract changes already handled by inner postfixes.
                // Unattributed calls participate in accounting but never start UI.
                int hp = life.Ended ? life.FinalHp : life.Hp;
                long damage = (long)hit.Before - hp - (life.Accounted - hit.Previous);
                life.Accounted += damage;
                bool notify = damage > 0 && hit.Hero;
                if (notify && Plugin.ShowDamageText.Value && DamageTextManager.Instance != null)
                {
                    var hero = HeroController.UnsafeInstance;
                    if (hero == null || ((Vector2)(hit.Position - hero.transform.position)).sqrMagnitude <= 35f * 35f)
                        DamageTextManager.Instance.ShowDamageText(hit.Position, (int)Math.Min(int.MaxValue, damage));
                }
                if (life.Ended) return;
                if (life.Encounter != null)
                {
                    if (notify) life.Encounter.Hit();
                    return;
                }
                if (!Alive(owner)) { End(owner); return; }
                life.Max = Math.Max(life.Max, Math.Max(hit.Before, hp));
                if (life.Max > Plugin.BossMaxHealth.Value) { End(owner); return; }
                if (!notify || (!Plugin.ShowEnemyHealthBar.Value && !Plugin.ShowBossHealthBar.Value)) return;

                life.LastHit = Time.unscaledTime;
                if (life.Index < 0)
                {
                    life.Index = Active.Count;
                    Active.Add(life);
                }
                bool boss = life.Max > Plugin.BossHealthThreshold.Value;
                if (life.View == null || life.View.BossStyle != boss)
                {
                    var hero = HeroController.UnsafeInstance;
                    UpdateView(life, hero == null ? (Vector3?)null : hero.transform.position);
                }
                else if (life.Last != hp)
                {
                    life.View.RefreshValues();
                    life.Last = hp;
                }
            }
            catch (Exception error) { Fail(life, error); }
        }

        private static void Fail(Life life, Exception error)
        {
            End(life.Owner);
            Report(error);
        }

        private static void Report(Exception error)
        {
            if (errors++ < 3) Plugin.logger?.LogError($"血条显示出错，已移除该目标。{error}");
        }

        internal static void End(HealthManager owner)
        {
            if (ReferenceEquals(owner, null) || !lives.TryGetValue(owner, out var life)) return;
            life.Ended = true;
            lives.Remove(owner);
            try
            {
                life.FinalHp = owner == null ? 0 : life.Hp;
                life.Encounter?.Stop();
            }
            catch (Exception error) { Report(error); }
            try { Deactivate(life); }
            catch (Exception error) { Report(error); }
        }

        private static void Deactivate(Life life)
        {
            if (life.Index >= 0)
            {
                int last = Active.Count - 1;
                var other = Active[last];
                other.Index = life.Index;
                Active[life.Index] = other;
                Active.RemoveAt(last);
                life.Index = -1;
            }
            Release(life);
        }

        private static void Release(Life life)
        {
            var view = life.View;
            life.View = null;
            if (view != null) view.Retire();
        }

        internal static void Tick(Vector3? hero, float now)
        {
            for (int i = Active.Count - 1; i >= 0; --i)
            {
                var life = Active[i];
                try
                {
                    if (!Alive(life.Owner)) { End(life.Owner); continue; }
                    // A carried corpse can be reset in place without a death callback.
                    // Only retire ordinary bars that we actually saw below their max.
                    if (life.Max <= Plugin.BossHealthThreshold.Value && life.Last > 0
                        && life.Last < life.Max && life.Owner.hp == life.Max)
                    {
                        End(life.Owner);
                        continue;
                    }
                    life.Max = Math.Max(life.Max, life.Owner.hp);
                    if (life.Max > Plugin.BossMaxHealth.Value) { End(life.Owner); continue; }
                    if (now - life.LastHit >= Delay(life.Max > Plugin.BossHealthThreshold.Value))
                    {
                        Deactivate(life);
                        continue;
                    }
                    UpdateView(life, hero);
                }
                catch (Exception error) { Fail(life, error); }
            }
        }

        private static void UpdateView(Life life, Vector3? hero)
        {
            var owner = life.Owner;
            bool boss = life.Max > Plugin.BossHealthThreshold.Value;
            if (life.View != null && (life.View.BossStyle != boss || !life.View.HasUi))
                Release(life);
            var position = owner.transform.position;
            float range = boss ? Plugin.BossRange.Value : 50f;
            if (!(boss ? Plugin.ShowBossHealthBar.Value : Plugin.ShowEnemyHealthBar.Value)
                || (hero.HasValue && ((Vector2)(position - hero.Value)).sqrMagnitude > range * range)
                || (!boss && !Plugin.KeepGuardingEnemies.Value && life.Collider != null && !life.Collider.enabled))
            {
                if (life.View != null) life.View.HideImmediately();
                return;
            }
            if (life.View == null)
            {
                life.View = boss ? (HealthBarView)owner.gameObject.AddComponent<BossHealthBar>()
                    : owner.gameObject.AddComponent<EnemyHealthBar>();
                life.View.Initialize(owner, life.Max);
            }
            else if (life.Last != owner.hp || life.View.MaxHealth != life.Max)
                life.View.RecordMaxHealth(life.Max);
            life.Last = owner.hp;
            life.View.Show(position);
        }

        internal static void RefreshAllViews()
        {
            EncounterBars.Refresh();
            foreach (var life in Active) Release(life);
            RoundedSpriteCache.Dispose();
            var hero = HeroController.UnsafeInstance;
            Tick(hero == null ? (Vector3?)null : hero.transform.position, Time.unscaledTime);
        }

        internal static void RemoveAllViews()
        {
            unchecked { ++generation; }
            while (Active.Count > 0) Deactivate(Active[Active.Count - 1]);
            lives = new ConditionalWeakTable<HealthManager, Life>();
            errors = 0;
        }
    }
}
