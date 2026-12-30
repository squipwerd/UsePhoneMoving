using HarmonyLib;
using Il2CppScheduleOne;
using Il2CppScheduleOne.State;
using Il2CppScheduleOne.Vehicles;

namespace UsePhoneMoving;

/// <summary>
/// The game already lets the phone open in a vehicle, but pedals, steering and handbrake only respond while the
/// vehicle is the active screen. Those three steps look at the phone's screen instead while it is open. The exit
/// key is checked elsewhere and stays off, because leaving the vehicle from under the phone could confuse the game.
/// </summary>
internal static class PhoneDriving
{
    /// <summary>The phone's screen while it is open and the mod is on, otherwise null.</summary>
    public static MonoState PhoneState;

    /// <summary>Returns the vehicle's own state to put back afterwards, or null if nothing changed.</summary>
    public static MonoState UsePhoneState(LandVehicle vehicle)
    {
        var phone = PhoneState;
        if (phone == null) return null;
        var original = vehicle._state;
        vehicle._state = phone;
        return original;
    }

    public static MonoState Begin(LandVehicle vehicle) =>
        // Typing in the phone must not press the handbrake.
        PhoneState != null && vehicle.LocalPlayerIsDriver && !GameInput.IsTyping ? UsePhoneState(vehicle) : null;

    public static void End(LandVehicle vehicle, MonoState original)
    {
        if (original != null) vehicle._state = original;
    }
}

[HarmonyPatch(typeof(LandVehicle), nameof(LandVehicle.UpdateThrottle))]
internal static class DriveThrottle
{
    private static void Prefix(LandVehicle __instance, out MonoState __state) => __state = PhoneDriving.Begin(__instance);
    private static void Finalizer(LandVehicle __instance, MonoState __state) => PhoneDriving.End(__instance, __state);
}

[HarmonyPatch(typeof(LandVehicle), nameof(LandVehicle.UpdateSteerAngle))]
internal static class DriveSteering
{
    private static void Prefix(LandVehicle __instance, out MonoState __state) => __state = PhoneDriving.Begin(__instance);
    private static void Finalizer(LandVehicle __instance, MonoState __state) => PhoneDriving.End(__instance, __state);
}

[HarmonyPatch(typeof(LandVehicle), nameof(LandVehicle.ApplyThrottle))]
internal static class DriveHandbrake
{
    private static void Prefix(LandVehicle __instance, out MonoState __state) => __state = PhoneDriving.Begin(__instance);
    private static void Finalizer(LandVehicle __instance, MonoState __state) => PhoneDriving.End(__instance, __state);
}
