namespace JobPilotAI.Application.Exceptions;

public sealed class CandidateAccessDeniedException : Exception
{
    public CandidateAccessDeniedException() : base("You do not have access to this candidate profile.") { }
}
