namespace JobPilotAI.Domain.Enums;

public enum MessageProvider { Gmail = 1, WhatsApp = 2, LinkedIn = 3, NaukriEmail = 4 }
public enum ConnectedAccountState { NotConnected = 1, Connecting = 2, Connected = 3, Syncing = 4, Error = 5, Expired = 6, Revoked = 7, Unavailable = 8, NotConfigured = 9 }
public enum MessageDirection { Incoming = 1, Outgoing = 2 }
public enum ConversationState { Open = 1, WaitingForRecruiter = 2, WaitingForCandidate = 3, Closed = 4, Archived = 5 }
public enum MessageCategory { InterviewInvitation = 1, InterviewConfirmation = 2, Assessment = 3, RecruiterContact = 4, JobOpportunity = 5, ApplicationUpdate = 6, Offer = 7, Rejection = 8, FollowUpRequired = 9, General = 10 }
public enum FollowUpState { Pending = 1, Completed = 2, Snoozed = 3, Cancelled = 4 }
