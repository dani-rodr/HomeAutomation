using HomeAutomation.apps.Common.Base;
using HomeAutomation.apps.Common.Contracts;

namespace HomeAutomation.Tests.Common.Base;

public class FanAutomationBaseTests : HaContextTestBase
{
    [Fact]
    public void Constructor_WhenFanCollectionIsEmpty_ShouldThrowClearConfigurationException()
    {
        // Arrange
        var fan = new MotionFan(
            new SwitchEntity(HaContext, "switch.fan_master"),
            new BinarySensorEntity(HaContext, "binary_sensor.fan_motion"),
            Fans: []
        );
        var logger = new Mock<ILogger>();

        // Act
        var act = () => _ = new TestFanAutomation(fan, logger.Object);

        // Assert
        act.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("At least one fan must be configured*");
    }

    private sealed class TestFanAutomation(MotionFan fan, ILogger logger)
        : FanAutomationBase(fan, logger)
    {
        protected override IEnumerable<IDisposable> GetToggleableAutomations() => [];
    }
}
