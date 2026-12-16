// PowerShell compiles this file together with the unmodified HealthBarCoordinator.
// These stand-ins observe UI calls only. RuntimeChecks covers real Unity components.
using System;
using System.Collections.Generic;
using HealthbarPlugin;
using UnityEngine;
using Bars = HealthbarPlugin.HealthBarCoordinator;

public static class CoordinatorChecks
{
    public static void Run()
    {
        var boss = new HealthManager { hp = 200 };
        Hit(boss, 1);
        Bars.Tick(null, 0);
        var view = boss.gameObject.View;
        Require(view is BossHealthBar && view.HasUi && view.MaxHealth == 200 && boss.hp == 199,
            "Boss bar active at 199/200");
        boss.hp = -7;
        Bars.Tick(null, 0);
        Require(!boss.isDead && view.Retired && !Bars.HasWork, "PR #4: retire on negative HP without a death event");

        Plugin.ShowBossHealthBar.Value = Plugin.ShowEnemyHealthBar.Value = false;
        Plugin.ShowDamageText.Value = true;
        var enemy = new HealthManager { hp = 20 };
        var secondBoss = new HealthManager { hp = 230 };
        Hit(enemy, 3);
        Hit(secondBoss, 9);
        Bars.Tick(null, 0);
        var numbers = DamageTextManager.Instance.Numbers;
        Require(enemy.gameObject.View == null && secondBoss.gameObject.View == null &&
            numbers.Count == 2 && numbers[0] == 3 && numbers[1] == 9,
            "PR #7: damage numbers for both targets with both types of bars off");
        Require(!Bars.HasWork, "Popup-only mode does not register bar updates");
        Plugin.ShowDamageText.Value = false;
        Hit(enemy, 1);
        Require(!Bars.HasWork && numbers.Count == 2 && enemy.hp == 16, "All displays disabled");
        Plugin.ShowEnemyHealthBar.Value = true;
        var carried = new HealthManager { hp = 25 };
        Hit(carried, 3);
        var oldBar = carried.gameObject.View;
        carried.hp = 25;
        Bars.Tick(null, 0);
        Require(!Bars.HasWork && oldBar.Retired, "Direct full refill retires the old enemy bar");
        Hit(carried, 2);
        Require(Bars.HasWork && carried.gameObject.View != oldBar && carried.hp == 23,
            "A reused target can acquire a fresh bar");
        Bars.RemoveAllViews();
    }

    private static void Hit(HealthManager owner, int amount)
    {
        var hit = Bars.Begin(owner, true);
        owner.hp -= amount;
        Bars.Finish(hit);
    }

    private static void Require(bool condition, string description)
    {
        if (!condition) throw new Exception(description);
        Console.WriteLine("PASS " + description);
    }
}

namespace HarmonyLib
{
    static class AccessTools
    {
        public static System.Reflection.FieldInfo Field(Type type, string name) => type.GetField(name);
    }
}

namespace UnityEngine
{
    struct Vector3 { public static Vector3 operator -(Vector3 a, Vector3 b) => default; }
    struct Vector2
    {
        public static explicit operator Vector2(Vector3 v) => default;
        public float sqrMagnitude => 0;
    }
    class Collider2D { public bool enabled => true; }
    class Transform { public Vector3 position => default; }
    static class Time { public static float unscaledTime => 0; }
    class GameObject
    {
        public HealthBarView View;
        public T AddComponent<T>() where T : HealthBarView, new()
        {
            var view = new T();
            View = view;
            return view;
        }
    }
}

class HealthManager
{
    public int hp;
    public bool isDead => false;
    public bool isActiveAndEnabled => true;
    public Transform transform { get; } = new Transform();
    public GameObject gameObject { get; } = new GameObject();
    public T GetComponent<T>() where T : new() => new T();
}
class HeroController
{
    public static HeroController UnsafeInstance => null;
    public Transform transform => null;
}

namespace HealthbarPlugin
{
    class Option<T> { public T Value; public Option(T value) { Value = value; } }
    static class Plugin
    {
        public static bool Ready => true;
        public static Option<bool> ShowBossHealthBar = new Option<bool>(true);
        public static Option<bool> ShowEnemyHealthBar = new Option<bool>(true);
        public static Option<bool> ShowDamageText = new Option<bool>(false);
        public static Option<int> BossHealthThreshold = new Option<int>(105);
        public static Option<int> BossMaxHealth = new Option<int>(3000);
        public static Option<float> HealthBarHideDelay = new Option<float>(1.5f);
        public static Option<float> BossHideDelay = new Option<float>(0f);
        public static Option<float> BossRange = new Option<float>(40f);
        public static Option<bool> KeepGuardingEnemies = new Option<bool>(true);
        public static Log logger => new Log();
    }
    class Log { public void LogError(string error) => throw new Exception(error); }
    class EncounterBars
    {
        public static EncounterBars For(HealthManager owner) => null;
        public static void Refresh() { }
        public int DamageHp(HealthManager owner) => owner.hp;
        public void Hit() { }
        public void Stop() { }
    }
    class DamageTextManager
    {
        public static DamageTextManager Instance { get; } = new DamageTextManager();
        public List<int> Numbers { get; } = new List<int>();
        public void ShowDamageText(Vector3 position, int amount) => Numbers.Add(amount);
    }
    static class RoundedSpriteCache { public static void Dispose() { } }
    class HealthBarView
    {
        public bool BossStyle => this is BossHealthBar;
        public bool HasUi { get; private set; }
        public bool Retired { get; private set; }
        public int MaxHealth { get; private set; }
        public void Initialize(HealthManager owner, int max) => RecordMaxHealth(max);
        public void RecordMaxHealth(int max) => MaxHealth = max;
        public void Show(Vector3 position) => HasUi = true;
        public void HideImmediately() => HasUi = false;
        public void Retire() { Retired = true; HasUi = false; }
        public void RefreshValues() { }
    }
    class BossHealthBar : HealthBarView { }
    class EnemyHealthBar : HealthBarView { }
}
