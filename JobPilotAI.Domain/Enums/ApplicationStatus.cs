using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobPilotAI.Domain.Enums
{
    public enum ApplicationStatus
    {
        Pending = 1,
        Applied = 2,
        Assessment = 3,
        InterviewScheduled = 4,
        InterviewCompleted = 5,
        Selected = 6,
        Rejected = 7,
        Withdrawn = 8,
        Saved = 9,
        Offer = 10
    }
}
