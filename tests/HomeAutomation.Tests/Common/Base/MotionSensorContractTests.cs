using System.Reflection;
using HomeAutomation.apps.Common.Base;
using HomeAutomation.apps.Common.Services.Factories;
using Microsoft.Extensions.Logging.Abstractions;

namespace HomeAutomation.Tests.Common.Base;

/// <summary>
/// Motion sensor entity IDs are built from text, so the compiler cannot check them against Home
/// Assistant. This compares them with HomeAssistantGenerated.cs. When it fails, the ESPHome firmware
/// and this repository disagree: fix the name, or run nd-codegen after flashing the sensors.
/// </summary>
public class MotionSensorContractTests : HaContextTestBase
{
    private static readonly Type[] SensorTypes =
    [
        .. typeof(MotionSensorBase)
            .Assembly.GetTypes()
            .Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(MotionSensorBase))),
    ];

    public static TheoryData<Type> MotionSensors => [.. SensorTypes];

    [Fact]
    public void EveryRoomWithASensor_ShouldBeChecked() => SensorTypes.Should().HaveCount(6);

    [Theory]
    [MemberData(nameof(MotionSensors))]
    public void EntitiesUsedByTheSensor_ShouldExistInHomeAssistant(Type sensorType)
    {
        var factory = new RecordingFactory(HaContext);
        var logger = typeof(NullLogger<>).MakeGenericType(sensorType).GetField("Instance")!;

        Activator.CreateInstance(sensorType, factory, logger.GetValue(null));

        factory.Created.Should().HaveCountGreaterThan(30);
        factory.Created.Except(KnownEntityIds()).Should().BeEmpty();
    }

    private HashSet<string> KnownEntityIds()
    {
        var entities = new Entities(HaContext);
        return
        [
            .. typeof(Entities)
                .GetProperties()
                .Select(domain => domain.GetValue(entities)!)
                .SelectMany(domain =>
                    domain
                        .GetType()
                        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                        .Where(p =>
                            p.GetIndexParameters().Length == 0
                            && p.PropertyType.IsAssignableTo(typeof(Entity))
                        )
                        .Select(p => ((Entity)p.GetValue(domain)!).EntityId)
                ),
        ];
    }

    private sealed class RecordingFactory(IHaContext haContext) : ITypedEntityFactory
    {
        private readonly EntityFactory _inner = new(haContext, NullLogger<EntityFactory>.Instance);

        public List<string> Created { get; } = [];

        public T Create<T>(string entityId)
            where T : Entity => Create<T>(string.Empty, entityId);

        public T Create<T>(string deviceName, string entityId)
            where T : Entity
        {
            var entity = _inner.Create<T>(deviceName, entityId);
            Created.Add(entity.EntityId);
            return entity;
        }
    }
}
