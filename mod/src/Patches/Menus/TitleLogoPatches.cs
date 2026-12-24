using HarmonyLib;

namespace BigWalkArchipelago.Patches.Menus
{
    [HarmonyPatch(typeof(SplashMenu), nameof(SplashMenu.OnEnable))]
    internal static class SplashMenuOnEnableLogoPatch
    {
        private static void Postfix(SplashMenu __instance)
        {
            try { TitleMenuArchipelagoLogo.OnSplash(__instance); }
            catch (Exception ex) { TitleMenuArchipelagoLogo.Failed(ex); }
        }
    }

    [HarmonyPatch(typeof(SplashMenu), nameof(SplashMenu.Update))]
    internal static class SplashMenuUpdateLogoPatch
    {
        private static void Postfix()
        {
            try
            {
                TitleMenuArchipelagoLogo.FollowSplash();
                TitleMenuArchipelagoLogo.Animate();
            }
            catch (Exception ex) { TitleMenuArchipelagoLogo.Failed(ex); }
        }
    }

    [HarmonyPatch(typeof(TitleMenu), nameof(TitleMenu.OnEnable))]
    internal static class TitleMenuOnEnableLogoPatch
    {
        private static void Postfix(TitleMenu __instance)
        {
            try { TitleMenuArchipelagoLogo.OnTitle(__instance); }
            catch (Exception ex) { TitleMenuArchipelagoLogo.Failed(ex); }
        }
    }

    [HarmonyPatch(typeof(TitleMenu), nameof(TitleMenu.Update))]
    internal static class TitleMenuUpdateLogoPatch
    {
        private static void Postfix()
        {
            try { TitleMenuArchipelagoLogo.Animate(); }
            catch (Exception ex) { TitleMenuArchipelagoLogo.Failed(ex); }
        }
    }
}
