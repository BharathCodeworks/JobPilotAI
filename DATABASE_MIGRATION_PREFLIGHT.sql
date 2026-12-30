/*
  JobPilotAI migration preflight diagnostics.
  READ ONLY: this file contains SELECT statements and does not apply migrations or change data.
  Run manually against a copy or the intended database before applying any reviewed migration.
  Result sets with rows require investigation before unique indexes or narrowing changes are applied.
*/
SET NOCOUNT ON;

PRINT 'Legacy candidate profiles without an Identity owner. Associate these deliberately before relying on owner-scoped APIs.';
IF OBJECT_ID(N'dbo.CandidateProfiles', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.CandidateProfiles', N'UserId') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT Id, Email, FullName FROM dbo.CandidateProfiles WHERE UserId IS NULL ORDER BY Id;';

PRINT 'Duplicate candidate email values (the legacy unique email index may already prevent these).';
IF OBJECT_ID(N'dbo.CandidateProfiles', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.CandidateProfiles', N'Email') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT Email, COUNT_BIG(*) AS DuplicateCount FROM dbo.CandidateProfiles GROUP BY Email HAVING COUNT_BIG(*) > 1;';

PRINT 'Multiple active candidate profiles assigned to one user (filtered unique UserId index risk).';
IF OBJECT_ID(N'dbo.CandidateProfiles', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.CandidateProfiles', N'UserId') IS NOT NULL AND COL_LENGTH(N'dbo.CandidateProfiles', N'IsDeleted') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT UserId, COUNT_BIG(*) AS ActiveProfileCount FROM dbo.CandidateProfiles WHERE UserId IS NOT NULL AND IsDeleted = 0 GROUP BY UserId HAVING COUNT_BIG(*) > 1;';

PRINT 'Duplicate candidate-skill associations (unique composite index risk).';
IF OBJECT_ID(N'dbo.CandidateSkills', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT CandidateProfileId, SkillId, COUNT_BIG(*) AS DuplicateCount FROM dbo.CandidateSkills GROUP BY CandidateProfileId, SkillId HAVING COUNT_BIG(*) > 1;';

PRINT 'Duplicate candidate-job applications (unique composite index risk).';
IF OBJECT_ID(N'dbo.JobApplications', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT CandidateProfileId, JobId, COUNT_BIG(*) AS DuplicateCount FROM dbo.JobApplications GROUP BY CandidateProfileId, JobId HAVING COUNT_BIG(*) > 1;';

PRINT 'Duplicate candidate-job match rows (unique composite index risk).';
IF OBJECT_ID(N'dbo.JobMatches', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT CandidateProfileId, JobId, COUNT_BIG(*) AS DuplicateCount FROM dbo.JobMatches GROUP BY CandidateProfileId, JobId HAVING COUNT_BIG(*) > 1;';

PRINT 'Duplicate source identifiers or normalized job URLs (job-ingestion unique index risk).';
IF OBJECT_ID(N'dbo.Jobs', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.Jobs', N'SourceJobId') IS NOT NULL AND COL_LENGTH(N'dbo.Jobs', N'Source') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT Source, SourceJobId, COUNT_BIG(*) AS DuplicateCount FROM dbo.Jobs WHERE SourceJobId IS NOT NULL GROUP BY Source, SourceJobId HAVING COUNT_BIG(*) > 1;';
IF OBJECT_ID(N'dbo.Jobs', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.Jobs', N'NormalizedSourceUrl') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT NormalizedSourceUrl, COUNT_BIG(*) AS DuplicateCount FROM dbo.Jobs WHERE NormalizedSourceUrl IS NOT NULL GROUP BY NormalizedSourceUrl HAVING COUNT_BIG(*) > 1;';

PRINT 'Multiple current default resumes per candidate (filtered unique default index risk).';
IF OBJECT_ID(N'dbo.Resumes', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.Resumes', N'IsDefault') IS NOT NULL AND COL_LENGTH(N'dbo.Resumes', N'IsDeleted') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT CandidateProfileId, COUNT_BIG(*) AS DefaultResumeCount FROM dbo.Resumes WHERE IsDefault = 1 AND IsDeleted = 0 GROUP BY CandidateProfileId HAVING COUNT_BIG(*) > 1;';

PRINT 'Legacy text values that exceed the current model limits. Review before applying the BackendMvpSchema narrowing operations.';
IF OBJECT_ID(N'dbo.Skills', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.Skills', N'Name') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT Id, Name, LEN(Name) AS ValueLength FROM dbo.Skills WHERE LEN(Name) > 200;';
IF OBJECT_ID(N'dbo.Jobs', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.Jobs', N'JobTitle') IS NOT NULL EXEC sys.sp_executesql N'SELECT Id, JobTitle, LEN(JobTitle) AS ValueLength FROM dbo.Jobs WHERE LEN(JobTitle) > 200;';
    IF COL_LENGTH(N'dbo.Jobs', N'Location') IS NOT NULL EXEC sys.sp_executesql N'SELECT Id, Location, LEN(Location) AS ValueLength FROM dbo.Jobs WHERE LEN(Location) > 300;';
    IF COL_LENGTH(N'dbo.Jobs', N'Source') IS NOT NULL EXEC sys.sp_executesql N'SELECT Id, Source, LEN(Source) AS ValueLength FROM dbo.Jobs WHERE LEN(Source) > 100;';
    IF COL_LENGTH(N'dbo.Jobs', N'CompanyName') IS NOT NULL EXEC sys.sp_executesql N'SELECT Id, CompanyName, LEN(CompanyName) AS ValueLength FROM dbo.Jobs WHERE LEN(CompanyName) > 300;';
END;
IF OBJECT_ID(N'dbo.Companies', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.Companies', N'Name') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT Id, Name, LEN(Name) AS ValueLength FROM dbo.Companies WHERE LEN(Name) > 300;';

PRINT 'Out-of-range scores that violate current database check constraints.';
IF OBJECT_ID(N'dbo.JobMatches', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.JobMatches', N'MatchScore') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT Id, MatchScore FROM dbo.JobMatches WHERE MatchScore < 0 OR MatchScore > 100;';
IF OBJECT_ID(N'dbo.InterviewPractices', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.InterviewPractices', N'Score') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT Id, Score FROM dbo.InterviewPractices WHERE Score < 0 OR Score > 100;';

PRINT 'Check for orphaned rows before foreign-key creation or delete-behavior changes.';
IF OBJECT_ID(N'dbo.CandidateSkills', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.CandidateProfiles', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT cs.Id, cs.CandidateProfileId FROM dbo.CandidateSkills cs LEFT JOIN dbo.CandidateProfiles c ON c.Id = cs.CandidateProfileId WHERE c.Id IS NULL;';
IF OBJECT_ID(N'dbo.JobApplications', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.CandidateProfiles', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT a.Id, a.CandidateProfileId FROM dbo.JobApplications a LEFT JOIN dbo.CandidateProfiles c ON c.Id = a.CandidateProfileId WHERE c.Id IS NULL;';
IF OBJECT_ID(N'dbo.JobApplications', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.Jobs', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT a.Id, a.JobId FROM dbo.JobApplications a LEFT JOIN dbo.Jobs j ON j.Id = a.JobId WHERE j.Id IS NULL;';

PRINT 'Preflight completed. This script did not mutate database state.';
