using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Hit = HealthbarPlugin.HealthBarCoordinator.Hit;

namespace HealthbarPlugin
{
    [HarmonyPatch(typeof(HealthManager), "TakeDamage", typeof(HitInstance))]
    internal static class DamagePatch
    {
        private static void Prefix(HealthManager __instance, HitInstance __0, out Hit __state)
        {
            __state = default;
            if (!Plugin.Ready || __instance == null || __instance.isDead) return;
            var shared = __instance.SendDamageTo;
            __state = HealthBarCoordinator.Begin(shared != null ? shared : __instance, __0.IsHeroDamage);
        }

        private static void Postfix(Hit __state) => HealthBarCoordinator.Finish(__state);
    }

    // ApplyTagDamage already delegates to this overload. It changes the local HP,
    // even when the normal TakeDamage path redirects to another HealthManager.
    [HarmonyPatch(typeof(HealthManager), "ApplyExtraDamage", typeof(HitInstance))]
    internal static class ExtraDamagePatch
    {
        private static void Prefix(HealthManager __instance, HitInstance __0, out Hit __state) =>
            __state = HealthBarCoordinator.Begin(__instance, __0.IsHeroDamage);

        private static void Postfix(Hit __state) => HealthBarCoordinator.Finish(__state);
    }

    [HarmonyPatch(typeof(HealthManager), "ApplyExtraDamage", typeof(int))]
    internal static class UnattributedDamagePatch
    {
        private static void Prefix(HealthManager __instance, out Hit __state) =>
            __state = HealthBarCoordinator.Begin(__instance, false);

        private static void Postfix(Hit __state) => HealthBarCoordinator.Finish(__state);
    }

    [HarmonyPatch]
    internal static class LifetimePatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (string name in new[] { "OnDisable", "SendDeathEvent", "SetDead", "RefillHP", "HealToMax" })
                yield return AccessTools.Method(typeof(HealthManager), name, Type.EmptyTypes);
            yield return AccessTools.Method(typeof(HealthManager), "SetIsDead", new[] { typeof(bool) });
        }

        private static void Postfix(HealthManager __instance, MethodBase __originalMethod)
        {
            if (!Plugin.Ready || (__originalMethod.Name == "SetIsDead" && !__instance.isDead)) return;
            HealthBarCoordinator.End(__instance);
        }
    }
}
