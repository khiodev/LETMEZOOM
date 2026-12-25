using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using TerraFX.Interop.Windows;
using UnityEngine;

namespace ScrollMod;

[BepInPlugin(ModID, ModName, ModVersion)]
public class Plugin : BasePlugin
{
    public const string ModID = "kh1o_LetMeZoom";
    public const string ModName = "LET ME ZOOM";
    public const string ModVersion = "1.1.0";

    internal static ManualLogSource log;

    public static ConfigEntry<bool> _invert;
    public static ConfigEntry<int> _stepAmount;
    public static ConfigEntry<int> _min;
    public static ConfigEntry<int> _max;

    private Harmony _harmony = null!;
    public override void Load()
    {
        //CONFIG

        _invert = Config.Bind(section:"Main", key:"InvertScroll", defaultValue:false, description:"When set to true it makes scrolling invert");
        _stepAmount = Config.Bind(section: "Main", key: "ScrollAmount", defaultValue: 5, description: "Each scroll increase/decreases the zoom by the set number");
        _min = Config.Bind(section: "Main", key: "MinFOV", defaultValue: 40, description: "Minimum FOV");
        _max = Config.Bind(section: "Main", key: "MaxFOV", defaultValue: 120, description: "Maximum FOV");

        //

        log = Log;
        _harmony = new Harmony(ModID);
        _harmony.PatchAll(typeof(ModPatches).Assembly);

        ClassInjector.RegisterTypeInIl2Cpp<UpdateLoop>();
        AddComponent<UpdateLoop>();

        Log.LogInfo("LET ME ZOOOM");
    }

    public override bool Unload()
    {
        _harmony.UnpatchSelf();
        return base.Unload();
    }
}

public class UpdateLoop : MonoBehaviour
{
    public UpdateLoop(System.IntPtr ptr) : base(ptr) { }

    private void Update()
    {
        GameManager instance = GameManager.Instance;
        SaveManager save = SaveManager.Instance;
        
        Camera cam = Camera.main;
        PlayerCamera pCam = ModPatches.CurrentPCam;

        int stepAmount = Plugin._stepAmount.Value;
        bool invert = Plugin._invert.Value;
        int currentScroll = 0;

        int[] minmax = { Plugin._min.Value, Plugin._max.Value }; // minimum FOV and max FOV

        if (ModPatches.paused) return; // if the gmae is paused dont run the code at all
        if (instance == null || !instance.isPlaying) return; // starts only when you're fully in the game (after the portal cutscene)
        if (cam == null || pCam == null) return;

        float scroll = Input.mouseScrollDelta.y;
        currentScroll = (int)cam.fieldOfView;

        if (scroll > 0f)
        {
            currentScroll = (invert) ? currentScroll + stepAmount : currentScroll - stepAmount;
        }
        else if (scroll < 0f)
        {
            currentScroll = (invert) ? currentScroll - stepAmount : currentScroll + stepAmount;
        }

        currentScroll = Math.Clamp(currentScroll, minmax[0], minmax[1]);
        save.config.cfVideoSettings.fov = currentScroll; // i had to do this because the game just automatically sets the fov back to the saved one
        pCam.SetFov(currentScroll);
    }
}

internal static class ModPatches
{
    internal static PlayerCamera CurrentPCam = null;
    internal static bool paused = false;

    // Gets the playerCamera script to use the SetFOV() method
    [HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.Update))]
    internal static class GetPCam
    {
        static void Postfix(PlayerCamera __instance)
        {
            if (__instance != null)
                CurrentPCam = __instance;
        }
    }

    // This checks if the game is paused or not
    [HarmonyPatch(typeof(PauseUi), nameof(PauseUi.IsPaused))]
    internal static class PauseState
    {
        static void Postfix(PauseUi __instance, ref bool __result)
        {
            if (__instance == null) return;
            paused = __result;
        }
    }
}