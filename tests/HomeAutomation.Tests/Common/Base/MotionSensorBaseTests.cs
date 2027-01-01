using HomeAutomation.apps.Common.Base;
using HomeAutomation.apps.Common.Services.Factories;
using Microsoft.Extensions.Logging.Abstractions;

namespace HomeAutomation.Tests.Common.Base;

public class MotionSensorBaseTests : HaContextTestBase
{
    private const string SmartPresence = "binary_sensor.device_smart_presence";
    private const string EngineeringMode = "switch.device_engineering_mode";

    private readonly Mock<ILogger> _logger = new();
    private readonly TestMotionSensor _sut;

    public MotionSensorBaseTests()
    {
        for (var gate = 0; gate < 9; gate++)
        {
            HaContext.SetEntityState($"sensor.device_g{gate}_move_energy", "10");
            HaContext.SetEntityState($"number.device_g{gate}_move_threshold", "50");
        }
        HaContext.SetEntityState("sensor.device_g3_move_energy", "80");
        HaContext.SetEntityState(SmartPresence, "off");

        _sut = new TestMotionSensor(
            new EntityFactory(HaContext, NullLogger<EntityFactory>.Instance),
            "device",
            _logger.Object
        );
    }

    [Fact]
    public void Occupied_InEngineeringMode_ShouldLogTheGateThatSawMovement()
    {
        HaContext.SetEntityState(EngineeringMode, "on");
        _sut.StartAutomation();

        HaContext.SimulateStateChange(SmartPresence, "off", "on");

        VerifyLogged("g3_move_energy", Times.Once());
        VerifyLogged("g2_move_energy", Times.Never());
    }

    [Fact]
    public void Occupied_OutsideEngineeringMode_ShouldLogNothing()
    {
        HaContext.SetEntityState(EngineeringMode, "off");
        _sut.StartAutomation();

        HaContext.SimulateStateChange(SmartPresence, "off", "on");

        VerifyLogged("_move_energy", Times.Never());
    }

    [Fact]
    public void Start_ShouldLeaveTheSensorAlone()
    {
        HaContext.SetEntityState(EngineeringMode, "on");

        _sut.StartAutomation();
        HaContext.SimulateStateChange(SmartPresence, "unavailable", "off");

        HaContext.ServiceCalls.Should().BeEmpty("the sensor recovers and restarts on its own");
    }

    private void VerifyLogged(string text, Times times) =>
        _logger.Verify(
            x =>
                x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains(text)),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            times
        );

    private sealed class TestMotionSensor(
        ITypedEntityFactory factory,
        string deviceName,
        ILogger logger
    ) : MotionSensorBase(factory, deviceName, logger);
}
