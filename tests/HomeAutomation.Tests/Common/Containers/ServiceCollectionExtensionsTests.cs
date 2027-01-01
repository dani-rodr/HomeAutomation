using HomeAutomation.apps.Area.Bathroom;
using HomeAutomation.apps.Area.Bedroom;
using HomeAutomation.apps.Area.Bedroom.Config;
using HomeAutomation.apps.Area.Desk;
using HomeAutomation.apps.Area.Kitchen;
using HomeAutomation.apps.Area.LivingRoom;
using HomeAutomation.apps.Area.Pantry;
using HomeAutomation.apps.Common.Base;
using HomeAutomation.apps.Common.Contracts;
using HomeAutomation.apps.Common.Services.Logging;
using HomeAutomation.apps.Common.Settings;
using HomeAutomation.apps.Security;
using Microsoft.Extensions.DependencyInjection;
using NetDaemon.AppModel;

namespace HomeAutomation.Tests.Common.Containers;

public class ServiceCollectionExtensionsTests : HaContextTestBase
{
    [Fact]
    public void BathroomEntities_ShouldMapToHomeAssistant()
    {
        var bathroom = Resolve<BathroomEntities>();

        ShouldBe(
            bathroom.Light,
            "switch.bathroom_motion_sensor",
            "binary_sensor.bathroom_presence_sensors",
            "number.bathroom_motion_sensor_clear_delay",
            "light.bathroom_lights"
        );
    }

    [Fact]
    public void PantryEntities_ShouldMapToHomeAssistant()
    {
        var pantry = Resolve<PantryEntities>();

        ShouldBe(
            pantry.Light,
            "switch.pantry_motion_sensor",
            "binary_sensor.pantry_motion_sensors",
            "number.pantry_motion_sensor_clear_delay",
            "light.pantry_lights"
        );
        ShouldBe(pantry.MirrorLight, "light.controller_rgb_df1c0d");
        ShouldBe(pantry.OnScale, "binary_sensor.bedroom_motion_sensor_on_scale");
        ShouldBe(pantry.Bathroom.MasterSwitch, "switch.bathroom_motion_sensor");
        ShouldBe(pantry.Bathroom.Presence, "binary_sensor.bathroom_presence_sensors");
    }

    [Fact]
    public void KitchenEntities_ShouldMapToHomeAssistant()
    {
        var kitchen = Resolve<KitchenEntities>();

        ShouldBe(
            kitchen.Light,
            "switch.kitchen_motion_sensor",
            "binary_sensor.kitchen_motion_sensors",
            "number.kitchen_motion_sensor_clear_delay",
            "light.rgb_light_strip"
        );
        ShouldBe(kitchen.PowerPlug, "binary_sensor.smart_plug_3_power_exceeds_threshold");
        ShouldBe(kitchen.CookingAutomation, "switch.cooking_automation");
        ShouldBe(kitchen.InductionPower, "sensor.smart_plug_3_sonoff_s31_power");
        ShouldBe(kitchen.InductionTurnOff, "button.induction_cooker_power");
        ShouldBe(
            kitchen.AirFryerStatus,
            "sensor.xiaomi_smart_air_fryer_pro_4l_air_fryer_operating_status"
        );
    }

    [Fact]
    public void BedroomEntities_ShouldMapToHomeAssistant()
    {
        var bedroom = Resolve<BedroomEntities>();

        ShouldBe(
            bedroom.Light,
            "switch.bedroom_motion_sensor",
            "binary_sensor.bedroom_presence_sensors",
            "number.bedroom_motion_sensor_clear_delay",
            "light.bed_lights"
        );
        ShouldBe(
            bedroom.Fan,
            "switch.bedroom_fan_automation",
            "binary_sensor.bedroom_presence_sensors",
            "switch.sonoff_100238104e_1"
        );
        ShouldBe(bedroom.MainFan, "switch.sonoff_100238104e_1");
        ShouldBe(bedroom.Presence, "binary_sensor.bedroom_presence_sensors");
        ShouldBe(bedroom.Door, "binary_sensor.contact_sensor_door");
        ShouldBe(bedroom.ClimateAutomation, "switch.ac_automation");
        ShouldBe(bedroom.AirConditioner, "climate.ac");
        ShouldBe(bedroom.AcFanModeToggle, "button.ac_fan_mode_toggle");
        ShouldBe(bedroom.PowerSavingMode, "input_boolean.ac_power_saving_mode");
        ShouldBe(bedroom.House, "binary_sensor.house");
        ShouldBe(bedroom.Weather, "weather.home");
    }

    [Fact]
    public void LivingRoomEntities_ShouldMapToHomeAssistant()
    {
        var livingRoom = Resolve<LivingRoomEntities>();

        ShouldBe(
            livingRoom.Light,
            "switch.sala_motion_sensor",
            "binary_sensor.living_room_presence_sensors",
            "number.sala_motion_sensor_clear_delay",
            "light.sala_lights_group"
        );
        ShouldBe(
            livingRoom.Fan,
            "switch.sala_fan_automation",
            "binary_sensor.sala_motion_sensor_occupancy",
            "switch.ceiling_fan",
            "switch.sonoff_1002381023_1"
        );
        ShouldBe(
            livingRoom.AirPurifier,
            "switch.clean_air",
            "binary_sensor.living_room_presence_sensors",
            "switch.xiaomi_smart_air_purifier_4_compact_air_purifier_fan_switch",
            "switch.sonoff_1002381023_1"
        );
        ShouldBe(livingRoom.StandFan, "switch.sonoff_1002381023_1");
        ShouldBe(
            livingRoom.AirPurifierLed,
            "switch.xiaomi_smart_air_purifier_4_compact_air_purifier_led_status"
        );
        ShouldBe(livingRoom.Pm25Sensor, "sensor.xiaomi_sg_753990712_cpa4_pm2_5_density_p_3_4");
        ShouldBe(livingRoom.Tv, "media_player.tcl65c755");
        ShouldBe(livingRoom.TvAdb, "media_player.adb_65c755");
        ShouldBe(livingRoom.TvDisplay, "light.tcl_display");
        ShouldBe(livingRoom.TvBacklight, "light.tv_backlight_3_lite");
        ShouldBe(livingRoom.TvAutomation, "switch.tv_automation");
        ShouldBe(livingRoom.TabletBatteryLevel, "sensor.mipad5_battery_level");
        ShouldBe(livingRoom.TabletCharger, "switch.mipad_charger_socket_1");
        ShouldBe(livingRoom.FrontDoor, "binary_sensor.door_wrapper");
        ShouldBe(livingRoom.Kitchen.MasterSwitch, "switch.kitchen_motion_sensor");
        ShouldBe(livingRoom.Kitchen.Presence, "binary_sensor.kitchen_motion_sensors");
        ShouldBe(livingRoom.Pantry.Light, "light.pantry_lights");
        ShouldBe(livingRoom.Pantry.MasterSwitch, "switch.pantry_motion_sensor");
        ShouldBe(livingRoom.Pantry.Presence, "binary_sensor.pantry_motion_sensors");
    }

    [Fact]
    public void DeskEntities_ShouldMapToHomeAssistant()
    {
        var desk = Resolve<DeskEntities>();

        ShouldBe(
            desk.Light,
            "switch.lg_tv_motion_sensor",
            "binary_sensor.desk_motion_sensor_occupancy",
            "number.desk_motion_sensor_clear_delay",
            "light.lg_display"
        );
        ShouldBe(desk.Display, "media_player.lg_tv");
        ShouldBe(desk.DesktopPower, "switch.daniel_pc");
        ShouldBe(desk.SalaLights, "light.sala_lights");
    }

    [Fact]
    public void SecurityEntities_ShouldMapToHomeAssistant()
    {
        var security = Resolve<SecurityEntities>();

        ShouldBe(security.LockAutomation, "switch.lock_automation");
        ShouldBe(security.Lock, "lock.lock_wrapper");
        ShouldBe(security.Flytrap, "switch.flytrap");
        ShouldBe(security.FrontDoor, "binary_sensor.door_wrapper");
        ShouldBe(security.House, "binary_sensor.house");

        ShouldBe(security.Kitchen.MasterSwitch, "switch.kitchen_motion_sensor");
        ShouldBe(security.Kitchen.Light, "light.rgb_light_strip");
        ShouldBe(
            security.OccupancySensors,
            "binary_sensor.house_occupancy",
            "binary_sensor.desk_motion_sensor_occupancy"
        );
        ShouldBe(
            security.EmptyHouseResetSwitches,
            "switch.sala_fan_automation",
            "switch.bedroom_fan_automation",
            "switch.bedroom_motion_sensor",
            "switch.pantry_motion_sensor"
        );
    }

    [Fact]
    public void SecurityEntities_ShouldMapPeopleToHomeAssistant()
    {
        var security = Resolve<SecurityEntities>();
        var daniel = security.Daniel;
        var athena = security.Athena;

        ShouldBe(daniel.Presence, "input_boolean.daniel_home");
        ShouldBe(daniel.ToggleLocation, "button.manual_tracker_button_daniel");
        ShouldBe(daniel.Counter, "counter.people");
        ShouldBe(daniel.HomeTriggers, "binary_sensor.oneplus_13_ble");
        ShouldBe(daniel.AwayTriggers, "binary_sensor.oneplus_13_ble");
        daniel.MayLeaveDevicesHome.Should().BeFalse();
        daniel.UnlockOnHomeTrigger.Should().BeTrue();

        ShouldBe(athena.Presence, "input_boolean.athena_home");
        ShouldBe(athena.ToggleLocation, "button.manual_tracker_button_athena");
        ShouldBe(athena.Counter, "counter.people");
        string[] devices = ["binary_sensor.iphone_17_pro_max_ble", "binary_sensor.apple_watch_ble"];
        athena.HomeTriggers.Select(e => e.EntityId).Should().Equal(devices);
        athena.AwayTriggers.Select(e => e.EntityId).Should().Equal(devices);
        athena.MayLeaveDevicesHome.Should().BeTrue();
        athena.UnlockOnHomeTrigger.Should().BeTrue();
    }

    [Fact]
    public void LiveSettings_ShouldBeSharedWithinAnApp()
    {
        using var provider = CreateServiceProvider();
        using var firstApp = provider.CreateScope();
        using var secondApp = provider.CreateScope();

        var settings = GetSettings(firstApp);

        settings.Should().BeSameAs(GetSettings(firstApp));
        settings.Should().NotBeSameAs(GetSettings(secondApp));

        static ILiveAppConfig<BedroomSettings> GetSettings(IServiceScope app) =>
            app.ServiceProvider.GetRequiredService<ILiveAppConfig<BedroomSettings>>();
    }

    [Fact]
    public void AddHomeEntitiesAndServices_ShouldResolveBathroomApp()
    {
        using var provider = CreateServiceProvider();
        using var scope = provider.CreateScope();

        var app = scope.ServiceProvider.GetRequiredService<BathroomApp>();

        app.Should().NotBeNull();
    }

    [Fact]
    public void AddHomeEntitiesAndServices_ShouldResolveBedroomApp()
    {
        using var provider = CreateServiceProvider();
        using var scope = provider.CreateScope();

        var app = scope.ServiceProvider.GetRequiredService<BedroomApp>();

        app.Should().NotBeNull();
    }

    [Fact]
    public void AddHomeEntitiesAndServices_ShouldResolveKitchenApp()
    {
        using var provider = CreateServiceProvider();
        using var scope = provider.CreateScope();

        var app = scope.ServiceProvider.GetRequiredService<KitchenApp>();

        app.Should().NotBeNull();
    }

    [Fact]
    public void AddHomeEntitiesAndServices_ShouldResolveDeskApp()
    {
        using var provider = CreateServiceProvider();
        using var scope = provider.CreateScope();

        var app = scope.ServiceProvider.GetRequiredService<DeskApp>();

        app.Should().NotBeNull();
    }

    [Fact]
    public void AddHomeEntitiesAndServices_ShouldResolveLivingRoomApp()
    {
        using var provider = CreateServiceProvider();
        using var scope = provider.CreateScope();

        var app = scope.ServiceProvider.GetRequiredService<LivingRoomApp>();

        app.Should().NotBeNull();
    }

    [Fact]
    public void AddHomeEntitiesAndServices_ShouldResolvePantryApp()
    {
        using var provider = CreateServiceProvider();
        using var scope = provider.CreateScope();

        var app = scope.ServiceProvider.GetRequiredService<PantryApp>();

        app.Should().NotBeNull();
    }

    [Fact]
    public void AddHomeEntitiesAndServices_ShouldResolveSecurityApp()
    {
        using var provider = CreateServiceProvider();

        var app = provider.GetRequiredService<SecurityApp>();

        app.Should().NotBeNull();
    }

    [Fact]
    public void AddHomeEntitiesAndServices_ShouldResolveAutomationLogger()
    {
        using var provider = CreateServiceProvider();

        var logger = provider.GetRequiredService<ILogger<BathroomApp>>();

        logger.Should().BeOfType<AutomationLogger<BathroomApp>>();
    }

    [Fact]
    public void AddHomeEntitiesAndServices_ShouldResolveLoggingPolicyServices()
    {
        using var provider = CreateServiceProvider();

        var policy = provider.GetRequiredService<IAutomationLogPolicy>();
        var sink = provider.GetRequiredService<ILogbookSink>();

        policy.Should().BeOfType<AutomationLogPolicy>();
        sink.Should().BeOfType<LogbookSink>();
    }

    private T Resolve<T>()
        where T : class => HaContext.CreateEntities<T>();

    private static void ShouldBe(Entity entity, string entityId) =>
        entity.EntityId.Should().Be(entityId);

    private static void ShouldBe(IEnumerable<Entity> entities, params string[] entityIds) =>
        entities.Select(entity => entity.EntityId).Should().Equal(entityIds);

    private static void ShouldBe(
        MotionLight light,
        string masterSwitch,
        string presence,
        string sensorDelay,
        string lightId
    )
    {
        ShouldBe(light.MasterSwitch, masterSwitch);
        ShouldBe(light.Presence, presence);
        ShouldBe(light.SensorDelay, sensorDelay);
        ShouldBe(light.Light, lightId);
    }

    private static void ShouldBe(
        MotionFan fan,
        string masterSwitch,
        string presence,
        params string[] fans
    )
    {
        ShouldBe(fan.MasterSwitch, masterSwitch);
        ShouldBe(fan.Presence, presence);
        ShouldBe(fan.Fans, fans);
    }

    private ServiceProvider CreateServiceProvider()
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddSingleton<IHaContext>(HaContext);
        services.AddSingleton<IScheduler>(HaContext.Scheduler);
        services.AddSingleton<IAppConfig<NoAppSettings>>(new TestAppConfig<NoAppSettings>(new()));
        services.AddHomeAssistantGenerated();
        services.AddHomeEntitiesAndServices();
        services.AddTransient<BathroomApp>();
        services.AddTransient<BedroomApp>();
        services.AddTransient<DeskApp>();
        services.AddTransient<KitchenApp>();
        services.AddTransient<LivingRoomApp>();
        services.AddTransient<PantryApp>();
        services.AddTransient<SecurityApp>();

        return services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }
        );
    }

    private sealed class TestAppConfig<T>(T value) : IAppConfig<T>
        where T : class, new()
    {
        public T Value { get; } = value;
    }
}
