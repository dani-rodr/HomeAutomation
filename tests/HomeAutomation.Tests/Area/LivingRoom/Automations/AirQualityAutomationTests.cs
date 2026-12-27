using HomeAutomation.apps.Area.LivingRoom.Automations;
using HomeAutomation.apps.Area.LivingRoom.Automations.Entities;
using HomeAutomation.apps.Area.LivingRoom.Config;

namespace HomeAutomation.Tests.Area.LivingRoom.Automations;

/// <summary>
/// Comprehensive behavioral tests for LivingRoom AirQualityAutomation using clean assertion syntax
/// Tests air quality monitoring, fan control based on PM2.5 levels, and environmental automation
/// </summary>
public class AirQualityAutomationTests : AutomationTestBase<AirQualityAutomation>
{
    private MockHaContext _mockHaContext => HaContext;

    private Mock<ILogger<AirQualityAutomation>> _mockLogger => Logger;

    private readonly TestEntities _entities;
    private readonly LivingRoomSettings _settings;

    private readonly AirQualityAutomation _automation;

    public AirQualityAutomationTests()
    {
        // Create test entities wrapper

        _entities = new TestEntities(_mockHaContext);

        _settings = new LivingRoomSettings
        {
            AirQuality = new LivingRoomAirQualitySettings
            {
                CleanThresholdPm25 = 7,
                DirtyThresholdPm25 = 75,
                ManualOverrideResetMinutes = 10,
            },
            Light = TestAreaSettings.LivingRoomLight,
            Fan = TestAreaSettings.LivingRoomFan,
        };

        _automation = new AirQualityAutomation(_entities, _settings.AirQuality, _mockLogger.Object);

        StartAutomation(_automation);

        _mockHaContext.SetEntityState(_entities.Fans.First().EntityId, "off");

        _mockHaContext.ShouldHaveCalledSwitchExactly(
            _entities.MasterSwitch.EntityId,
            "turn_off",
            0
        );

        // Simulate master switch being ON to enable automation logic

        _mockHaContext.SimulateStateChange(_entities.MasterSwitch.EntityId, "off", "on");

        // Clear any initialization service calls

        _mockHaContext.ClearServiceCalls();
    }

    #region Air Quality Threshold Tests

    [Fact]
    public void RunInitialActions_Should_TurnOffFan_WhenAirQualityIsExcellent()
    {
        // Arrange: Set initial air quality to excellent

        _mockHaContext.SetEntityState(_entities.Pm25Sensor.EntityId, "5.0");

        // Act: Recreate automation and enable it to trigger RunInitialActions

        var automation = new AirQualityAutomation(
            _entities,
            _settings.AirQuality,
            _mockLogger.Object
        );

        automation.StartAutomation();

        _mockHaContext.SimulateStateChange(_entities.MasterSwitch.EntityId, "off", "on");

        // Assert: Fan should be turned off without waiting for state changes

        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.Fans.First().EntityId);
    }

    [Fact]
    public void RunInitialActions_Should_TurnOnSupportingFan_WhenAirQualityIsPoor()
    {
        // Arrange: Set poor air quality before automation starts

        _mockHaContext.SetEntityState(_entities.Pm25Sensor.EntityId, "100.0");

        // Act: Recreate automation and start it

        var automation = new AirQualityAutomation(
            _entities,
            _settings.AirQuality,
            _mockLogger.Object
        );

        automation.StartAutomation();

        _mockHaContext.SimulateStateChange(_entities.MasterSwitch.EntityId, "off", "on");

        // Assert: Supporting fan should turn on immediately due to poor air quality

        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.SupportingFan.EntityId);
    }

    [Fact(
        Skip = "Quarantined: air quality automation logic under review | issue HA-TEST-2001 | expires 2026-06-30"
    )]
    public void ExcellentAirQuality_Should_TurnOffMainFan()
    {
        // Arrange - Set air quality to excellent (below clean threshold)

        double excellentAirValue = 5.0; // Below clean threshold of 7

        // Act - Simulate excellent air quality for required wait time

        var stateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "10.0",
            excellentAirValue.ToString("F1")
        );

        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Main fan should turn off when air quality is excellent

        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.Fans.First().EntityId);
    }

    [Fact(
        Skip = "Quarantined: air quality automation logic under review | issue HA-TEST-2001 | expires 2026-06-30"
    )]
    public void ModerateAirQuality_Should_TurnOnMainFan_When_IsCleaningAir()
    {
        // Arrange - First simulate poor air quality to set IsCleaningAir to true

        var poorAirStateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "10.0",
            "100.0"
        );

        _mockHaContext.EmitStateChange(poorAirStateChange);

        _mockHaContext.ClearServiceCalls(); // Clear the poor air quality actions

        double moderateAirValue = 25.0; // Between clean (7) and dirty (75) thresholds

        // Act - Simulate moderate air quality (should trigger supporting fan turn off and reset cleaning state)

        var stateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "100.0",
            moderateAirValue.ToString("F1")
        );

        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Main fan should turn on and supporting fan should turn off when transitioning from cleaning state

        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Fans.First().EntityId);

        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.Fans.Last().EntityId);
    }

    [Fact(
        Skip = "Quarantined: air quality automation logic under review | issue HA-TEST-2001 | expires 2026-06-30"
    )]
    public void PoorAirQuality_Should_ActivateSupportingFan()
    {
        // Arrange - Poor air quality (above dirty threshold)

        double poorAirValue = 100.0; // Above dirty threshold of 75

        // Act - Simulate poor air quality

        var stateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "30.0",
            poorAirValue.ToString("F1")
        );

        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Supporting fan should turn on for poor air quality

        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Fans.Last().EntityId);
    }

    [Fact]
    public void PoorAirQuality_With_ShouldActivateFanTrue_Should_NotActivateSupportingFan()
    {
        // Arrange - First manually operate supporting fan to set ShouldActivateFan to true

        var manualStateChange = StateChangeHelpers.CreateSwitchStateChange(
            _entities.Fans.Last(),
            "off",
            "on",
            HaIdentity.DANIEL_RODRIGUEZ // Manual operation sets ShouldActivateFan to true
        );

        _mockHaContext.EmitStateChange(manualStateChange);

        _mockHaContext.ClearServiceCalls();

        double poorAirValue = 100.0; // Above dirty threshold

        // Act - Simulate poor air quality when fan is manually controlled

        var stateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "30.0",
            poorAirValue.ToString("F1")
        );

        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Supporting fan should not be activated again when manually controlled

        _mockHaContext.ShouldNeverHaveCalledSwitch(_entities.Fans.Last().EntityId);
    }

    #endregion


    #region Fan Control and State Management Tests


    [Fact(
        Skip = "Quarantined: air quality automation logic under review | issue HA-TEST-2001 | expires 2026-06-30"
    )]
    public void MainFan_StateChange_Should_SyncLedStatus()
    {
        // Act - Simulate main fan turning on

        var fanOnStateChange = StateChangeHelpers.SwitchTurnedOn(_entities.Fans.First());

        _mockHaContext.EmitStateChange(fanOnStateChange);

        // Assert - LED should turn on when fan turns on

        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.LedStatus.EntityId);

        // Clear calls for next test

        _mockHaContext.ClearServiceCalls();

        // Act - Simulate main fan turning off

        var fanOffStateChange = StateChangeHelpers.SwitchTurnedOff(_entities.Fans.First());

        _mockHaContext.EmitStateChange(fanOffStateChange);

        // Assert - LED should turn off when fan turns off

        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.LedStatus.EntityId);
    }

    [Fact]
    public void SupportingFan_ManualOperation_Should_SetShouldActivateFanTrue()
    {
        // Act - Simulate manual operation of supporting fan

        var manualStateChange = StateChangeHelpers.CreateSwitchStateChange(
            _entities.Fans.Last(),
            "off",
            "on",
            HaIdentity.DANIEL_RODRIGUEZ // Manual operation
        );

        _mockHaContext.EmitStateChange(manualStateChange);

        // Assert - ShouldActivateFan should be set to true (verified indirectly by not activating supporting fan on poor air quality)

        // Simulate poor air quality to verify ShouldActivateFan is true

        var poorAirStateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "30.0",
            "100.0"
        );

        _mockHaContext.EmitStateChange(poorAirStateChange);

        // Supporting fan should not be turned on again since it's manually controlled

        _mockHaContext.ShouldHaveCalledSwitchExactly(_entities.Fans.Last().EntityId, "turn_on", 0);
    }

    [Theory(
        Skip = "Quarantined: air quality automation logic under review | issue HA-TEST-2001 | expires 2026-06-30"
    )]
    [InlineData(5.0, "excellent")]
    [InlineData(25.0, "moderate")]
    [InlineData(100.0, "poor")]
    public void AirQuality_ThresholdBoundaries_Should_TriggerCorrectResponse(
        double pm25Value,
        string qualityDescription
    )
    {
        // Act - Simulate air quality change

        var stateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "50.0",
            pm25Value.ToString("F1")
        );

        _mockHaContext.EmitStateChange(stateChange);

        // Assert based on quality level

        switch (qualityDescription)
        {
            case "excellent":

                _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.Fans.First().EntityId);

                break;

            case "moderate":

                _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Fans.First().EntityId);

                break;

            case "poor":

                _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Fans.Last().EntityId);

                break;
        }
    }

    #endregion


    #region Persistent Automation Tests


    [Fact(
        Skip = "Quarantined: air quality automation logic under review | issue HA-TEST-2001 | expires 2026-06-30"
    )]
    public void MotionSensor_OffFor15Minutes_With_MasterSwitchOff_Should_TurnOnMasterSwitch()
    {
        // Arrange - Set master switch to off

        _mockHaContext.SetEntityState(_entities.MasterSwitch.EntityId, "off");

        _mockHaContext.ClearServiceCalls();

        // Act - Simulate motion sensor being off for 15 minutes

        _mockHaContext.EmitMotionCleared(_entities.MotionSensor);

        // Assert - Master switch should turn on when motion is off for 15 minutes and master switch is off

        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.MasterSwitch.EntityId);
    }

    [Fact]
    public void MotionSensor_OffFor15Minutes_With_MasterSwitchOn_Should_NotAffectMasterSwitch()
    {
        // Arrange - Master switch is already on (from setup)

        // Act - Simulate motion sensor being off for 15 minutes

        _mockHaContext.EmitMotionCleared(_entities.MotionSensor);

        // Assert - Master switch should not be affected since it's already on

        _mockHaContext.ShouldNeverHaveCalledSwitch(_entities.MasterSwitch.EntityId);
    }

    [Fact]
    public void AirPurifierFan_ManualTurnOn_Should_TurnOnMasterSwitch()
    {
        // Arrange - Set master switch to off

        _mockHaContext.SetEntityState(_entities.MasterSwitch.EntityId, "off");

        _mockHaContext.ClearServiceCalls();

        // Act - Simulate manual turn on of air purifier fan

        var manualFanOnStateChange = StateChangeHelpers.CreateSwitchStateChange(
            _entities.Fans.First(),
            "off",
            "on",
            HaIdentity.DANIEL_RODRIGUEZ
        );

        _mockHaContext.EmitStateChange(manualFanOnStateChange);

        // Assert - Master switch should turn on when fan is manually turned on

        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.MasterSwitch.EntityId);
    }

    [Fact]
    public void AirPurifierFan_ManualTurnOff_Should_TurnOffMasterSwitch()
    {
        // Act - Simulate manual turn off of air purifier fan

        var manualFanOffStateChange = StateChangeHelpers.CreateSwitchStateChange(
            _entities.Fans.First(),
            "on",
            "off",
            HaIdentity.DANIEL_RODRIGUEZ
        );

        _mockHaContext.EmitStateChange(manualFanOffStateChange);

        // Assert - Master switch should turn off when fan is manually turned off

        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.MasterSwitch.EntityId);
    }

    [Fact]
    public void AirPurifierFan_AutomatedOperation_Should_NotAffectMasterSwitch()
    {
        // Act - Simulate automated turn on of air purifier fan

        var automatedFanStateChange = StateChangeHelpers.CreateSwitchStateChange(
            _entities.Fans.First(),
            "off",
            "on",
            HaIdentity.SUPERVISOR // Automated operation
        );

        _mockHaContext.EmitStateChange(automatedFanStateChange);

        // Assert - Master switch should not be affected by automated operations

        _mockHaContext.ShouldNeverHaveCalledSwitch(_entities.MasterSwitch.EntityId);
    }

    #endregion


    #region Master Switch Behavior Tests


    [Fact]
    public void MasterSwitch_TurnedOff_Should_DisableAutomations()
    {
        // Arrange - Turn off master switch

        _mockHaContext.SimulateStateChange(_entities.MasterSwitch.EntityId, "on", "off");

        _mockHaContext.ClearServiceCalls();

        // Act - Try to trigger air quality automation with poor air quality

        var poorAirStateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "10.0",
            "100.0"
        );

        _mockHaContext.EmitStateChange(poorAirStateChange);

        // Assert - No fan operations should occur when master switch is off

        _mockHaContext.ShouldNeverHaveCalledSwitch(_entities.Fans.First().EntityId);

        _mockHaContext.ShouldNeverHaveCalledSwitch(_entities.Fans.Last().EntityId);
    }

    #endregion


    #region State Coordination Tests


    [Fact(
        Skip = "Quarantined: air quality automation logic under review | issue HA-TEST-2001 | expires 2026-06-30"
    )]
    public void ComplexAirQualitySequence_Should_HandleStateTransitions()
    {
        // Test a complete sequence: excellent -> poor -> moderate -> excellent

        // 1. Excellent air quality (≤7)

        var excellentAir = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "50.0",
            "5.0"
        );

        _mockHaContext.EmitStateChange(excellentAir);

        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.Fans.First().EntityId);

        _mockHaContext.ClearServiceCalls();

        // 2. Poor air quality (>75) - should activate supporting fan

        var poorAir = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "5.0",
            "100.0"
        );

        _mockHaContext.EmitStateChange(poorAir);

        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Fans.Last().EntityId);

        _mockHaContext.ClearServiceCalls();

        // 3. Moderate air quality (7-75) - should turn on main fan and off supporting fan

        var moderateAir = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "100.0",
            "30.0"
        );

        _mockHaContext.EmitStateChange(moderateAir);

        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Fans.First().EntityId);

        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.Fans.Last().EntityId);

        _mockHaContext.ClearServiceCalls();

        // 4. Back to excellent - should turn off main fan

        var excellentAirAgain = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "30.0",
            "4.0"
        );

        _mockHaContext.EmitStateChange(excellentAirAgain);

        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.Fans.First().EntityId);
    }

    [Fact(
        Skip = "Quarantined: air quality automation logic under review | issue HA-TEST-2001 | expires 2026-06-30"
    )]
    public void SupportingFan_OffFor10Minutes_Should_ResetShouldActivateFan()
    {
        // Arrange - First manually operate supporting fan to set ShouldActivateFan to true

        var manualOnStateChange = StateChangeHelpers.CreateSwitchStateChange(
            _entities.Fans.Last(),
            "off",
            "on",
            HaIdentity.DANIEL_RODRIGUEZ
        );

        _mockHaContext.EmitStateChange(manualOnStateChange);

        // Act - Simulate supporting fan being off for 10 minutes (resets ShouldActivateFan)

        var fanOffStateChange = StateChangeHelpers.SwitchTurnedOff(_entities.Fans.Last());

        _mockHaContext.EmitStateChange(fanOffStateChange);

        _mockHaContext.ClearServiceCalls();

        // Verify ShouldActivateFan is reset by triggering poor air quality

        var poorAirStateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "10.0",
            "100.0"
        );

        _mockHaContext.EmitStateChange(poorAirStateChange);

        // Assert - Supporting fan should turn on again, indicating ShouldActivateFan was reset

        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Fans.Last().EntityId);
    }

    #endregion


    #region Logging and Error Handling Tests


    [Fact(
        Skip = "Quarantined: air quality automation logic under review | issue HA-TEST-2001 | expires 2026-06-30"
    )]
    public void ExcellentAirQuality_Should_LogAppropriateMessage()
    {
        // Arrange

        double excellentValue = 5.0;

        // Act

        var stateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "50.0",
            excellentValue.ToString("F1")
        );

        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Verify logging occurred with correct information level

        _mockLogger.Verify(
            x =>
                x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Air quality improved")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }

    [Fact(
        Skip = "Quarantined: air quality automation logic under review | issue HA-TEST-2001 | expires 2026-06-30"
    )]
    public void ModerateAirQuality_Should_LogAppropriateMessage()
    {
        // Arrange - First set poor air quality to get into cleaning state

        var poorAirStateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "10.0",
            "100.0"
        );

        _mockHaContext.EmitStateChange(poorAirStateChange);

        double moderateValue = 30.0;

        // Act - Transition to moderate air quality (should log message)

        var stateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "100.0",
            moderateValue.ToString("F1")
        );

        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Verify logging occurred with correct information level

        _mockLogger.Verify(
            x =>
                x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Air quality moderate")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }

    [Fact(
        Skip = "Quarantined: air quality automation logic under review | issue HA-TEST-2001 | expires 2026-06-30"
    )]
    public void PoorAirQuality_Should_LogAppropriateMessage()
    {
        // Arrange

        double poorValue = 100.0;

        // Act

        var stateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "30.0",
            poorValue.ToString("F1")
        );

        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Verify logging occurred with correct information level

        _mockLogger.Verify(
            x =>
                x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Air quality poor")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }

    [Fact]
    public void Automation_Should_NotThrow_WhenStateChangesOccur()
    {
        // This test ensures automation setup doesn't throw exceptions

        // Act & Assert - Should not throw

        var act = () =>
        {
            _mockHaContext.EmitStateChange(
                StateChangeHelpers.CreateNumericSensorStateChange(
                    _entities.Pm25Sensor,
                    "50.0",
                    "5.0"
                )
            );

            _mockHaContext.EmitStateChange(
                StateChangeHelpers.CreateNumericSensorStateChange(
                    _entities.Pm25Sensor,
                    "5.0",
                    "100.0"
                )
            );

            _mockHaContext.EmitStateChange(
                StateChangeHelpers.SwitchTurnedOn(_entities.Fans.First())
            );
        };

        act.Should().NotThrow();
    }

    #endregion


    #region Edge Cases and Boundary Tests


    [Theory(
        Skip = "Quarantined: air quality automation logic under review | issue HA-TEST-2001 | expires 2026-06-30"
    )]
    [InlineData(7.0, "boundary_clean")] // Exactly at clean threshold
    [InlineData(7.1, "just_above_clean")] // Just above clean threshold
    [InlineData(75.0, "boundary_dirty")] // Exactly at dirty threshold
    [InlineData(75.1, "just_above_dirty")] // Just above dirty threshold
    public void AirQuality_BoundaryValues_Should_HandleCorrectly(double pm25Value, string scenario)
    {
        // Act

        var stateChange = StateChangeHelpers.CreateNumericSensorStateChange(
            _entities.Pm25Sensor,
            "50.0",
            pm25Value.ToString("F1")
        );

        _mockHaContext.EmitStateChange(stateChange);

        // Assert based on boundary scenario

        switch (scenario)
        {
            case "boundary_clean":

                // At threshold (7.0), should not trigger excellent air quality response

                _mockHaContext.ShouldNeverHaveCalledSwitch(_entities.Fans.First().EntityId);

                break;

            case "just_above_clean":

                // Should trigger moderate air quality response

                _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Fans.First().EntityId);

                break;

            case "boundary_dirty":

                // At dirty threshold, should still be moderate

                _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Fans.First().EntityId);

                break;

            case "just_above_dirty":

                // Should trigger poor air quality response

                _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Fans.Last().EntityId);

                break;
        }
    }

    [Fact]
    public void NullOrInvalidAirQualityValue_Should_NotCrashAutomation()
    {
        // Act & Assert - Should not throw

        var act = () =>
        {
            // Test null state

            var nullStateChange = StateChangeHelpers.CreateNumericSensorStateChange(
                _entities.Pm25Sensor,
                "50.0",
                null!
            );

            _mockHaContext.EmitStateChange(nullStateChange);

            // Test unavailable state

            var unavailableStateChange = StateChangeHelpers.CreateNumericSensorStateChange(
                _entities.Pm25Sensor,
                "50.0",
                HaEntityStates.UNAVAILABLE
            );

            _mockHaContext.EmitStateChange(unavailableStateChange);
        };

        act.Should().NotThrow();
    }

    #endregion


    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _automation.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Test wrapper that implements IAirQualityEntities interface
    /// Creates entities internally with the appropriate entity IDs for LivingRoom air quality automation
    /// </summary>
    private class TestEntities(IHaContext haContext) : IAirQualityEntities
    {
        public SwitchEntity MasterSwitch => new(haContext, "switch.living_room_air_quality_master");

        public BinarySensorEntity MotionSensor =>
            new(haContext, "binary_sensor.living_room_presence_sensors");

        public NumericSensorEntity Pm25Sensor => new(haContext, "sensor.air_quality_pm2_5");

        public SwitchEntity LedStatus => new(haContext, "switch.air_purifier_led");

        public SwitchEntity LivingRoomFanAutomation => new(haContext, "switch.sala_fan_automation");

        public IEnumerable<SwitchEntity> Fans =>
            [
                new SwitchEntity(haContext, "switch.air_purifier"),
                new SwitchEntity(haContext, "switch.living_room_ceiling_fan"),
            ];

        public SwitchEntity SupportingFan => new(haContext, "switch.sonoff_10023810231");
    }
}
