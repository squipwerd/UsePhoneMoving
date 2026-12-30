using System.Runtime.CompilerServices;
using HarmonyLib;
using Il2CppScheduleOne;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.State;
using Il2CppScheduleOne.Vehicles;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace UsePhoneMoving;

/// <summary>
/// Turns the view while middle mouse is held with the phone open. The cursor is locked meanwhile, which stops it
/// drifting off the phone and makes the game's UI ignore clicks. <see cref="IgnoreLeftClick"/> covers the rest.
/// </summary>
internal static class PhoneLook
{
    public static bool Active { get; private set; }

    /// <summary>True until the vehicle camera has seen the start of this turn.</summary>
    public static bool JustStarted;

    private static Vector2 _cursor;

    /// <param name="usable">The phone is on screen and the mod is on.</param>
    public static void Update(bool usable, bool inVehicle)
    {
        var mouse = Mouse.current;
        usable = usable && mouse != null && LookInput.GameFocused();

        if (!Active)
        {
            // Not while left is held: that would cut off a drag halfway.
            if (!usable || !LookInput.MiddlePressed() || LookInput.LeftHeld()) return;
            Begin(mouse);
        }
        else if (!usable || !LookInput.MiddleHeld())
        {
            End(mouse);
            return;
        }

        if (inVehicle) return; // the vehicle camera turns itself, see VehicleLook
        var camera = PlayerSingleton<PlayerCamera>.Instance;
        if (!camera.CanLook && !camera.transformOverriden) camera.RotateCamera();
    }

    /// <summary>Gives the mouse back if the mod has to switch itself off mid-turn.</summary>
    public static void Stop()
    {
        if (Active) End(null);
    }

    private static void Begin(Mouse mouse)
    {
        _cursor = mouse.position.ReadValue();
        var module = EventSystem.current == null ? null : EventSystem.current.currentInputModule?.TryCast<InputSystemUIInputModule>();
        if (module != null) module.cursorLockBehavior = InputSystemUIInputModule.CursorLockBehavior.OutsideScreen;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Active = JustStarted = true;
    }

    private static void End(Mouse mouse)
    {
        Active = JustStarted = false;
        // If the phone closed meanwhile, the game has already locked the mouse for normal play: leave that alone.
        if (!MouseController.IsMouseVisible) return;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        mouse?.WarpCursorPosition(_cursor);
    }
}

/// <summary>The real mouse, kept apart so that the in-game test can stand in for it without touching Windows' mouse.</summary>
internal static class LookInput
{
    [MethodImpl(MethodImplOptions.NoInlining)] public static bool GameFocused() => Application.isFocused;
    [MethodImpl(MethodImplOptions.NoInlining)] public static bool MiddlePressed() => Mouse.current.middleButton.wasPressedThisFrame;
    [MethodImpl(MethodImplOptions.NoInlining)] public static bool MiddleHeld() => Mouse.current.middleButton.isPressed;
    [MethodImpl(MethodImplOptions.NoInlining)] public static bool LeftHeld() => Mouse.current.leftButton.isPressed;
}

/// <summary>
/// The game calls this for both press and release and works out which from whether the button is already held.
/// So when a press is ignored its release must be too, even if middle mouse was let go in between.
/// </summary>
[HarmonyPatch(typeof(GameInput), nameof(GameInput.OnPrimaryClick))]
internal static class IgnoreLeftClick
{
    private static bool _ignoredPress;

    private static bool Prefix()
    {
        if (_ignoredPress)
        {
            _ignoredPress = false;
            return false;
        }
        if (!PhoneLook.Active || GameInput.GetButton(GameInput.ButtonCode.PrimaryClick)) return true;
        _ignoredPress = true;
        return false;
    }
}

/// <summary>
/// Vehicles turn the camera while right mouse is held and the vehicle is the active screen.
/// During the vehicle camera's own update only, middle mouse counts as right mouse and the phone as the vehicle.
/// </summary>
internal static class VehicleLook
{
    private const GameInput.ButtonCode Turn = GameInput.ButtonCode.SecondaryClick;

    internal struct Changes
    {
        public MonoState State;
        public bool Held, Pressed;
    }

    public static Changes Apply(VehicleCamera camera)
    {
        var changes = new Changes();
        if (!PhoneLook.Active) return changes;
        var vehicle = camera.vehicle;
        if (vehicle == null || !vehicle.LocalPlayerIsInVehicle) return changes;

        var input = PersistentSingleton<GameInput>.Instance;
        changes.State = PhoneDriving.UsePhoneState(vehicle);
        if (!input.buttonsDown.Contains(Turn))
        {
            input.buttonsDown.Add(Turn);
            changes.Held = true;
        }
        if (PhoneLook.JustStarted && !input.buttonsDownThisFrame.Contains(Turn))
        {
            input.buttonsDownThisFrame.Add(Turn);
            changes.Pressed = true;
        }
        return changes;
    }

    public static void Undo(VehicleCamera camera, Changes changes)
    {
        if (changes.State != null) camera.vehicle._state = changes.State;
        if (!changes.Held && !changes.Pressed) return;
        var input = PersistentSingleton<GameInput>.Instance;
        if (changes.Held) input.buttonsDown.Remove(Turn);
        if (changes.Pressed) input.buttonsDownThisFrame.Remove(Turn);
    }
}

[HarmonyPatch(typeof(VehicleCamera), nameof(VehicleCamera.Update))]
internal static class VehicleLookUpdate
{
    private static void Prefix(VehicleCamera __instance, out VehicleLook.Changes __state) => __state = VehicleLook.Apply(__instance);

    private static void Finalizer(VehicleCamera __instance, VehicleLook.Changes __state)
    {
        VehicleLook.Undo(__instance, __state);
        if (__state.State != null) PhoneLook.JustStarted = false;
    }
}

[HarmonyPatch(typeof(VehicleCamera), nameof(VehicleCamera.LateUpdate))]
internal static class VehicleLookLateUpdate
{
    private static void Prefix(VehicleCamera __instance, out VehicleLook.Changes __state) => __state = VehicleLook.Apply(__instance);

    private static void Finalizer(VehicleCamera __instance, VehicleLook.Changes __state) => VehicleLook.Undo(__instance, __state);
}
