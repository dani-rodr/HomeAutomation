using HomeAutomation.apps.Area.Bedroom;
using HomeAutomation.apps.Area.Desk;
using HomeAutomation.apps.Area.Kitchen;
using HomeAutomation.apps.Area.LivingRoom;
using HomeAutomation.apps.Area.Pantry;
using HomeAutomation.apps.Common;

namespace HomeAutomation.apps.Security;

public class SecurityEntities(
    Entities entities,
    GlobalEntities global,
    BedroomEntities bedroom,
    DeskEntities desk,
    KitchenEntities kitchen,
    LivingRoomEntities livingRoom,
    PantryEntities pantry
)
{
    public SwitchEntity LockAutomation => entities.Switch.LockAutomation;
    public LockEntity Lock => entities.Lock.LockWrapper;
    public SwitchEntity Flytrap => entities.Switch.Flytrap;

    public BinarySensorEntity FrontDoor => livingRoom.FrontDoor;
    public BinarySensorEntity House => global.House;

    public TrackedPerson Daniel =>
        new()
        {
            Name = "Daniel Rodriguez",
            Presence = entities.InputBoolean.DanielHome,
            ToggleLocation = entities.Button.ManualTrackerButtonDaniel,
            Counter = entities.Counter.People,
            HomeTriggers = [entities.BinarySensor.Oneplus13Ble],
            AwayTriggers = [entities.BinarySensor.Oneplus13Ble],
            UnlockOnHomeTrigger = true,
        };

    public TrackedPerson Athena =>
        new()
        {
            Name = "Athena Bezos",
            Presence = entities.InputBoolean.AthenaHome,
            ToggleLocation = entities.Button.ManualTrackerButtonAthena,
            Counter = entities.Counter.People,
            HomeTriggers = [entities.BinarySensor.Iphone],
            AwayTriggers = [entities.BinarySensor.Iphone],
            DirectUnlockTriggers = [entities.BinarySensor.BaseusTagBle],
            // Wi-Fi presence is too slow to unlock on; it only marks home and away
            UnlockOnHomeTrigger = false,
        };

    public MotionLight Kitchen => kitchen.Light;

    // The kitchen sensor is left out because it keeps triggering while the house is empty.
    public IReadOnlyList<BinarySensorEntity> OccupancySensors =>
        [entities.BinarySensor.HouseOccupancy, desk.Light.Presence];

    public IReadOnlyList<SwitchEntity> EmptyHouseResetSwitches =>
        [
            livingRoom.Fan.MasterSwitch,
            bedroom.Fan.MasterSwitch,
            bedroom.Light.MasterSwitch,
            pantry.Light.MasterSwitch,
        ];
}
