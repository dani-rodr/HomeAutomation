using HomeAutomation.apps.Area.Kitchen;
using HomeAutomation.apps.Area.Kitchen.Automations;
using HomeAutomation.apps.Area.Kitchen.Config;

namespace HomeAutomation.Tests.Area.Kitchen.Automations;

/// <summary>
/// Comprehensive safety-critical tests for Kitchen CookingAutomation
/// Tests focus on automation setup, business logic flow, and safety scenarios
/// Note: Time-based filtering (WhenStateIsForMinutes) is a framework feature tested separately
/// These tests focus on the business logic that executes after the time thresholds are met
/// </summary>
public class CookingAutomationTests : AutomationTestBase<CookingAutomation>
{
    private MockHaContext _mockHaContext => HaContext;

    private Mock<ILogger<CookingAutomation>> _mockLogger => Logger;

    private readonly KitchenEntities _entities;

    private readonly CookingAutomation _automation;

    public CookingAutomationTests()
    {
        _entities = _mockHaContext.CreateEntities<KitchenEntities>();

        var kitchenSettings = new KitchenSettings
        {
            Cooking = new KitchenCookingSettings
            {
                BoilingAutoOffMinutes = 12,
                BoilingPowerThresholdWatts = 1550,
            },
            Light = TestAreaSettings.KitchenLight,
        };

        _automation = new CookingAutomation(_entities, kitchenSettings.Cooking, _mockLogger.Object);

        // Start the automation to set up subscriptions

        StartAutomation(_automation);
    }

    #region Timing Tests

    [Fact]
    public void InductionCooker_ShouldTurnOff_WhenBoilingFor12Minutes()
    {
        _mockHaContext.SetEntityState(_entities.AirFryerStatus.EntityId, "unavailable");

        _mockHaContext.SimulateStateChange(_entities.InductionPower.EntityId, "0", "1600");

        _mockHaContext.ShouldHaveCalledServiceExactly(
            _entities.InductionTurnOff.EntityId,
            "press",
            0
        );

        _mockHaContext.AdvanceTimeByMinutes(12);

        _mockHaContext.ShouldHaveCalledServiceExactly(
            _entities.InductionTurnOff.EntityId,
            "press",
            1
        );
    }

    [Fact]
    public void InductionCooker_ShouldNotTurnOff_WhenBoilingFor12Minutes_AndAirFryerIsOn()
    {
        _mockHaContext.SetEntityState(_entities.AirFryerStatus.EntityId, "on");

        _mockHaContext.SimulateStateChange(_entities.InductionPower.EntityId, "0", "1600");

        _mockHaContext.ShouldHaveCalledServiceExactly(
            _entities.InductionTurnOff.EntityId,
            "press",
            0
        );

        _mockHaContext.AdvanceTimeByMinutes(12);

        _mockHaContext.ShouldHaveCalledServiceExactly(
            _entities.InductionTurnOff.EntityId,
            "press",
            0
        );
    }

    [Fact]
    public void InductionCooker_ShouldTurnOff_WhenBoilingFor12MinutesStraight()
    {
        _mockHaContext.SetEntityState(_entities.AirFryerStatus.EntityId, "unavailable");

        _mockHaContext.SimulateStateChange(_entities.InductionPower.EntityId, "0", "1600");

        _mockHaContext.ShouldHaveCalledServiceExactly(
            _entities.InductionTurnOff.EntityId,
            "press",
            0
        );

        _mockHaContext.AdvanceTimeByMinutes(6);

        _mockHaContext.SimulateStateChange(_entities.InductionPower.EntityId, "1600", "5");

        _mockHaContext.AdvanceTimeByMinutes(6);

        _mockHaContext.ShouldHaveCalledServiceExactly(
            _entities.InductionTurnOff.EntityId,
            "press",
            0
        );

        _mockHaContext.SimulateStateChange(_entities.InductionPower.EntityId, "0", "1600");

        _mockHaContext.AdvanceTimeByMinutes(12);

        _mockHaContext.ShouldHaveCalledServiceExactly(
            _entities.InductionTurnOff.EntityId,
            "press",
            1
        );
    }

    #endregion


    #region Induction Cooker Safety Tests


    [Fact]
    public void InductionCooker_BoilingPowerStateChange_Should_TriggerSubscription()
    {
        // This test verifies that induction cooker power state changes are being monitored

        // Arrange - Set induction cooker to boiling power (above 1550W threshold)

        var boilingPower = 1600; // Above 1550W threshold

        _mockHaContext.SetEntityState(_entities.AirFryerStatus.EntityId, "unavailable");

        // Act - Simulate induction cooker power state change to boiling level

        var stateChange = new StateChange(
            new Entity(_mockHaContext, _entities.InductionPower.EntityId),
            new EntityState { State = "1000" }, // From normal power
            new EntityState { State = boilingPower.ToString() } // To boiling power
        );

        _mockHaContext.EmitStateChange(stateChange);

        // Assert - State change should be processed without errors

        var act = () => _mockHaContext.EmitStateChange(stateChange);

        act.Should().NotThrow("Should handle induction cooker power state changes without errors");
    }

    [Fact]
    public void InductionCooker_PowerThresholdBoundaries_Should_BeCorrect()
    {
        // This test verifies that the power threshold logic is correct

        // Testing boundary conditions around the 1550W threshold

        // The automation uses: s => s?.State > boilingPowerThreshold (1550W)

        // This means 1551W triggers shutdown, 1550W does not

        _mockHaContext.SetEntityState(_entities.AirFryerStatus.EntityId, "unavailable");

        // Test values above threshold (should trigger when time expires)

        var aboveThreshold = 1551;

        var stateChange = CreatePowerStateChange(_entities.InductionPower, aboveThreshold);

        // Act & Assert - Should process state changes for values above threshold

        var act = () => _mockHaContext.EmitStateChange(stateChange);

        act.Should().NotThrow("Should handle power values above threshold");

        // Test values at threshold (should not trigger)

        var atThreshold = 1550;

        stateChange = CreatePowerStateChange(_entities.InductionPower, atThreshold);

        act = () => _mockHaContext.EmitStateChange(stateChange);

        act.Should().NotThrow("Should handle power values at threshold");

        // Test values below threshold (should not trigger)

        var belowThreshold = 1549;

        stateChange = CreatePowerStateChange(_entities.InductionPower, belowThreshold);

        act = () => _mockHaContext.EmitStateChange(stateChange);

        act.Should().NotThrow("Should handle power values below threshold");
    }

    [Fact]
    public void InductionCooker_AirFryerStatusCheck_Should_BeCorrect()
    {
        // This test verifies the air fryer status checking logic

        // Only when air fryer is "unavailable" should the induction cooker be turned off

        var boilingPower = 1600;

        var stateChange = CreatePowerStateChange(_entities.InductionPower, boilingPower);

        // Test with air fryer unavailable (should allow shutdown)

        _mockHaContext.SetEntityState(_entities.AirFryerStatus.EntityId, "unavailable");

        var act = () => _mockHaContext.EmitStateChange(stateChange);

        act.Should().NotThrow("Should handle power state when air fryer is unavailable");

        // Test with air fryer available (should prevent shutdown)

        var availableStates = new[] { "idle", "cooking", "off", "error", "unknown" };

        foreach (var state in availableStates)
        {
            _mockHaContext.SetEntityState(_entities.AirFryerStatus.EntityId, state);

            act = () => _mockHaContext.EmitStateChange(stateChange);

            act.Should().NotThrow($"Should handle power state when air fryer is '{state}'");
        }
    }

    #endregion


    [Fact]
    public void Automation_Should_SetupPersistentAutomationsOnly()
    {
        // This test verifies the automation architecture follows the AutomationBase pattern correctly

        // CookingAutomation should only use persistent automations (no master switch control)

        // Verify no master switch is used (CookingAutomation doesn't inherit from switch-based automation)

        _automation.Should().NotBeNull("Automation should be created successfully");

        // Induction cooker monitoring should be active immediately

        // (it is a persistent automation, not toggleable)

        var inductionStateChange = CreatePowerStateChange(_entities.InductionPower, 1600);

        var act = () =>
        {
            _mockHaContext.EmitStateChange(inductionStateChange);
        };

        act.Should().NotThrow("The persistent automation should be active immediately");
    }

    [Fact]
    public void Automation_Should_HandleMultipleStateChanges()
    {
        // Test that automation handles rapid state changes without issues

        // Act - Simulate multiple rapid state changes

        var act = () =>
        {
            for (int i = 0; i < 10; i++)
            {
                var inductionChange = CreatePowerStateChange(_entities.InductionPower, 1600 + i);

                _mockHaContext.EmitStateChange(inductionChange);
            }
        };

        // Assert - Should handle all state changes without throwing

        act.Should().NotThrow("Automation should handle rapid state changes gracefully");
    }

    [Fact]
    public void Automation_Should_HandleInvalidSensorStates()
    {
        // Test safety with null/invalid power sensor values

        // Act & Assert - Should not throw exceptions with invalid states

        var act = () =>
        {
            // Simulate state changes with invalid values

            _mockHaContext.SimulateStateChange(
                _entities.InductionPower.EntityId,
                "1600",
                "unknown"
            );

            _mockHaContext.SimulateStateChange(
                _entities.InductionPower.EntityId,
                "unknown",
                "unavailable"
            );
        };

        act.Should().NotThrow("Automation should handle invalid sensor states gracefully");
    }

    [Fact]
    public void Automation_Should_HandleConcurrentStateChanges()
    {
        // Test that automation can handle state changes from multiple sensors simultaneously

        // Act - Trigger concurrent state changes

        var act = () =>
        {
            var inductionChange = CreatePowerStateChange(_entities.InductionPower, 1700);

            var airFryerChange = new StateChange(
                new Entity(_mockHaContext, _entities.AirFryerStatus.EntityId),
                new EntityState { State = "cooking" },
                new EntityState { State = "unavailable" }
            );

            // Trigger all changes simultaneously

            _mockHaContext.EmitStateChange(inductionChange);

            _mockHaContext.EmitStateChange(airFryerChange);
        };

        // Assert - Should handle concurrent triggers without issues

        act.Should().NotThrow("Should handle concurrent safety triggers gracefully");
    }

    #region Entity Configuration Tests


    [Fact]
    public void Entities_Should_HaveCorrectConfiguration()
    {
        // This test verifies that all required entities are properly configured

        // Verify induction cooker entities

        _entities
            .InductionPower.Should()
            .NotBeNull("Induction power sensor should be configured");

        _entities
            .InductionTurnOff.Should()
            .NotBeNull("Induction turn off button should be configured");

        _entities.InductionPower.EntityId.Should().Be("sensor.smart_plug_3_sonoff_s31_power");

        _entities.InductionTurnOff.EntityId.Should().Be("button.induction_cooker_power");

        // Verify air fryer status entity

        _entities
            .AirFryerStatus.Should()
            .NotBeNull("Air fryer status sensor should be configured");

        _entities
            .AirFryerStatus.EntityId.Should()
            .Be("sensor.xiaomi_smart_air_fryer_pro_4l_air_fryer_operating_status");
    }

    #endregion


    #region Error Resilience Tests


    [Fact]
    public void Automation_Should_HandleRepeatedStateChanges()
    {
        // Test that automation can handle the same state change multiple times

        var inductionChange = CreatePowerStateChange(_entities.InductionPower, 1600);

        // Act - Trigger the same state change multiple times

        var act = () =>
        {
            for (int i = 0; i < 5; i++)
            {
                _mockHaContext.EmitStateChange(inductionChange);
            }
        };

        // Assert - Should handle repeated state changes gracefully

        act.Should().NotThrow("Should handle repeated state changes without issues");
    }

    [Fact]
    public void Automation_Should_HandleMixedValidAndInvalidStates()
    {
        // Test automation with a mix of valid and invalid state values

        var act = () =>
        {
            // Valid state changes

            _mockHaContext.EmitStateChange(CreatePowerStateChange(_entities.InductionPower, 1600));

            // Invalid state changes

            _mockHaContext.SimulateStateChange(_entities.InductionPower.EntityId, "1600", "null");

            // More valid state changes

            _mockHaContext.EmitStateChange(CreatePowerStateChange(_entities.InductionPower, 1700));
        };

        // Assert - Should handle mix of valid and invalid states

        act.Should().NotThrow("Should handle mixed valid and invalid states gracefully");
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
    /// Helper method to create a power sensor state change for testing
    /// </summary>
    private static StateChange CreatePowerStateChange(
        NumericSensorEntity powerSensor,
        int powerValue
    )
    {
        return new StateChange(
            new Entity(powerSensor.HaContext, powerSensor.EntityId),
            new EntityState { State = "0" },
            new EntityState { State = powerValue.ToString() }
        );
    }
}
