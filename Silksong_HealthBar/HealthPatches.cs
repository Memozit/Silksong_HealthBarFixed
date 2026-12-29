using System;
using HarmonyLib;
using Hit = HealthbarPlugin.HealthBarCoordinator.Hit;

namespace HealthbarPlugin
{
    [HarmonyPatch(typeof(HealthManager), "TakeDamage", typeof(HitInstance))]
    internal static class DamagePatch
    {
        private static void Prefix(HealthManager __instance, HitInstance hitInstance, out Hit __state)
        {
            __state = default;
            if (!Plugin.Ready || __instance == null || __instance.isDead) return;
            var shared = __instance.SendDamageTo;
            __state = HealthBarCoordinator.Begin(shared != null ? shared : __instance, hitInstance.IsHeroDamage);
        }

        private static void Postfix(Hit __state) => HealthBarCoordinator.Finish(__state);
    }

    // ApplyTagDamage already delegates to this overload. It changes the local HP,
    // even when the normal TakeDamage path redirects to another HealthManager.
    [HarmonyPatch(typeof(HealthManager), "ApplyExtraDamage", typeof(HitInstance))]
    internal static class ExtraDamagePatch
    {
        private static void Prefix(HealthManager __instance, HitInstance hitInstance, out Hit __state) =>
            __state = HealthBarCoordinator.Begin(__instance, hitInstance.IsHeroDamage);

        private static void Postfix(Hit __state) => HealthBarCoordinator.Finish(__state);
    }

    [HarmonyPatch(typeof(HealthManager), "ApplyExtraDamage", typeof(int))]
    internal static class UnattributedDamagePatch
    {
        private static void Prefix(HealthManager __instance, out Hit __state) =>
            __state = HealthBarCoordinator.Begin(__instance, false);

        private static void Postfix(Hit __state) => HealthBarCoordinator.Finish(__state);
    }

    [HarmonyPatch(typeof(HealthManager), "OnDisable", new Type[0])]
    internal static class OnDisablePatch
    {
        private static void Postfix(HealthManager __instance)
        {
            if (Plugin.Ready) HealthBarCoordinator.End(__instance);
        }
    }

    [HarmonyPatch(typeof(HealthManager), "SendDeathEvent", new Type[0])]
    internal static class SendDeathEventPatch
    {
        private static void Postfix(HealthManager __instance)
        {
            if (Plugin.Ready) HealthBarCoordinator.End(__instance);
        }
    }

    [HarmonyPatch(typeof(HealthManager), "SetDead", new Type[0])]
    internal static class SetDeadPatch
    {
        private static void Postfix(HealthManager __instance)
        {
            if (Plugin.Ready) HealthBarCoordinator.End(__instance);
        }
    }

    [HarmonyPatch(typeof(HealthManager), "RefillHP", new Type[0])]
    internal static class RefillHpPatch
    {
        private static void Postfix(HealthManager __instance)
        {
            if (Plugin.Ready) HealthBarCoordinator.End(__instance);
        }
    }

    [HarmonyPatch(typeof(HealthManager), "HealToMax", new Type[0])]
    internal static class HealToMaxPatch
    {
        private static void Postfix(HealthManager __instance)
        {
            if (Plugin.Ready) HealthBarCoordinator.End(__instance);
        }
    }

    [HarmonyPatch(typeof(HealthManager), "SetIsDead", typeof(bool))]
    internal static class SetIsDeadPatch
    {
        private static void Postfix(HealthManager __instance)
        {
            if (Plugin.Ready && __instance.isDead) HealthBarCoordinator.End(__instance);
        }
    }
}
