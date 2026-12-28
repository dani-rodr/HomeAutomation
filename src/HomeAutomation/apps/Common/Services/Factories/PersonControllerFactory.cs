namespace HomeAutomation.apps.Common.Services.Factories;

public interface IPersonControllerFactory
{
    IPersonController Create(TrackedPerson person);
}

public class PersonControllerFactory(ILogger<PersonController> logger) : IPersonControllerFactory
{
    public IPersonController Create(TrackedPerson person)
    {
        return new PersonController(person, logger);
    }
}
