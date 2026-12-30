namespace JobPilotAI.Application.Exceptions;

public sealed class DuplicateJobException : Exception
{
    public DuplicateJobException() : base("This job source record already exists.") { }
}
