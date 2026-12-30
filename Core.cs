using System;
using Il2CppScheduleOne;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.State;
using Il2CppScheduleOne.UI.Phone;
using MelonLoader;

[assembly: MelonInfo(typeof(UsePhoneMoving.Core), ModInfo.Name, ModInfo.Version, ModInfo.Author)]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace UsePhoneMoving;

/// <summary>
/// Every screen in the game is a state that lists what it locks, and the game applies that list when
/// the screen becomes active. This changes one entry for the phone (movement: locked to free), so the
/// game still does all locking and unlocking itself, including for whatever opens on top of the phone.
/// Driving, looking around and the on-screen icons are in the other files; this decides when they are on.
/// </summary>
public sealed class Core : MelonMod
{
    private MelonPreferences_Entry<bool> _enabled;

    private MonoState _phoneState;
    private bool _originalIsCustom;
    private StateProperties _originalProperties;
    private bool _unlocked;
    private bool _failed;
    private readonly ControlIcons _icons = new();

    public override void OnInitializeMelon()
    {
        // Saved to UserData/MelonPreferences.cfg in the r2modman profile.
        var settings = MelonPreferences.CreateCategory(ModInfo.Name);
        _enabled = settings.CreateEntry("Enabled", true, description: "Walk, drive and look around while the phone is open.");
        LoggerInstance.Msg(_enabled.Value ? "Loaded." : "Loaded, but disabled in settings.");
    }

    public override void OnUpdate()
    {
        if (_failed) return;
        try
        {
            if (!TrackPhone()) return;

            // Vehicles and skateboards lock walking on purpose, so leave the phone's lock in place there.
            // The game reads this when the phone opens, so it has to be right before then.
            var player = Player.Local;
            var ready = _enabled.Value && player != null;
            var inVehicle = ready && player.IsInVehicle;
            var onFoot = ready && !inVehicle && !player.IsSkating;
            SetUnlocked(onFoot);

            // False on the character screen and during calls, which are screens of their own.
            var showing = (onFoot || inVehicle) && PlayerSingleton<Phone>.Instance.IsOpen && _phoneState.IsActive;
            PhoneDriving.PhoneState = showing && inVehicle ? _phoneState : null;
            PhoneLook.Update(showing, inVehicle);

            var keyboard = showing && GameInput.GetCurrentInputDeviceIsKeyboardMouse();
            var driving = inVehicle && player.CurrentVehicleSeat != null && player.CurrentVehicleSeat.isDriverSeat;
            _icons.Update(move: keyboard && (onFoot || driving), look: keyboard);
        }
        catch (Exception e)
        {
            // Stop instead of failing every frame, for example after a game update.
            _failed = true;
            PhoneDriving.PhoneState = null;
            PhoneLook.Stop();
            LoggerInstance.Error("Turned off until the next launch because of an error:", e);
        }
    }

    /// <summary>Finds the phone, and re-reads its original settings whenever a save is (re)loaded.</summary>
    private bool TrackPhone()
    {
        if (_phoneState != null && PlayerSingleton<Phone>.InstanceExists) return true; // null once the object is destroyed
        PhoneDriving.PhoneState = null;
        PhoneLook.Update(usable: false, inVehicle: false);
        _icons.Update(move: false, look: false);
        if (!PlayerSingleton<Phone>.InstanceExists) return false;

        _phoneState = PlayerSingleton<Phone>.Instance.State;
        if (_phoneState == null) return false;

        _originalIsCustom = _phoneState._customStateProperties;
        _originalProperties = _phoneState._properties;
        _unlocked = false;
        LoggerInstance.Msg($"Found the phone (movement: {_phoneState.Properties.Movement}).");
        return true;
    }

    private void SetUnlocked(bool unlocked)
    {
        if (unlocked == _unlocked) return;

        if (unlocked)
        {
            var properties = _phoneState.Properties; // resolves the preset if the phone uses one
            properties.Movement = StateProperties.EMovementState.Free;
            _phoneState._properties = properties;
            _phoneState._customStateProperties = true;
        }
        else
        {
            _phoneState._properties = _originalProperties;
            _phoneState._customStateProperties = _originalIsCustom;
        }
        _unlocked = unlocked;
    }
}
