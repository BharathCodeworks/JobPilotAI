namespace JobPilotAI.Application.Exceptions;

public sealed class RegistrationRejectedException : Exception
{
    public RegistrationRejectedException() : base("The registration details do not meet the account requirements.") { }
}

public sealed class PasswordOperationRejectedException : Exception
{
    public PasswordOperationRejectedException() : base("The password operation could not be completed.") { }
}
