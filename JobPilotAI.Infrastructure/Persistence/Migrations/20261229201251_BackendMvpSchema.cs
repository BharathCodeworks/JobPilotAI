using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobPilotAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BackendMvpSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CandidateSkills_CandidateProfiles_CandidateProfileId",
                table: "CandidateSkills");

            migrationBuilder.DropForeignKey(
                name: "FK_CandidateSkills_Skills_SkillId",
                table: "CandidateSkills");

            migrationBuilder.DropForeignKey(
                name: "FK_InterviewPractices_CandidateProfiles_CandidateProfileId",
                table: "InterviewPractices");

            migrationBuilder.DropForeignKey(
                name: "FK_JobAlerts_CandidateProfiles_CandidateProfileId",
                table: "JobAlerts");

            migrationBuilder.DropForeignKey(
                name: "FK_JobApplications_CandidateProfiles_CandidateProfileId",
                table: "JobApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_JobApplications_Jobs_JobId",
                table: "JobApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_JobMatches_CandidateProfiles_CandidateProfileId",
                table: "JobMatches");

            migrationBuilder.DropForeignKey(
                name: "FK_JobMatches_Jobs_JobId",
                table: "JobMatches");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_CandidateProfiles_CandidateProfileId",
                table: "Notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_Resumes_CandidateProfiles_CandidateProfileId",
                table: "Resumes");

            migrationBuilder.DropIndex(
                name: "IX_Resumes_CandidateProfileId",
                table: "Resumes");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_CandidateProfileId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_JobMatches_CandidateProfileId",
                table: "JobMatches");

            migrationBuilder.DropIndex(
                name: "IX_JobApplications_CandidateProfileId",
                table: "JobApplications");

            migrationBuilder.DropIndex(
                name: "IX_JobAlerts_CandidateProfileId",
                table: "JobAlerts");

            migrationBuilder.DropIndex(
                name: "IX_CandidateSkills_CandidateProfileId",
                table: "CandidateSkills");

            migrationBuilder.DropIndex(
                name: "IX_CandidateSkills_SkillId",
                table: "CandidateSkills");

            migrationBuilder.DropIndex(
                name: "IX_CandidateProfiles_UserId",
                table: "CandidateProfiles");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Skills",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "NormalizedName",
                table: "Skills",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ContentHashSha256",
                table: "Resumes",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ExtractedStructuredDataJson",
                table: "Resumes",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "{\"Email\":null,\"Phone\":null,\"Summary\":null,\"Experience\":[],\"Education\":[],\"Skills\":[],\"Certifications\":[],\"Projects\":[],\"RawText\":\"\"}");

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Resumes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "Source",
                table: "Jobs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Location",
                table: "Jobs",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "JobTitle",
                table: "Jobs",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "CompanyName",
                table: "Jobs",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "EmploymentType",
                table: "Jobs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "FullTime");

            migrationBuilder.AddColumn<string>(
                name: "NormalizedSourceUrl",
                table: "Jobs",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PostedAtUtc",
                table: "Jobs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreferredSkills",
                table: "Jobs",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SourceJobId",
                table: "Jobs",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "Jobs",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "WorkMode",
                table: "Jobs",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<decimal>(
                name: "MatchScore",
                table: "JobMatches",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AddColumn<int>(
                name: "ResumeId",
                table: "JobApplications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "JobApplications",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<decimal>(
                name: "Score",
                table: "InterviewPractices",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Companies",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "NormalizedName",
                table: "Companies",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "Companies",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceCompanyId",
                table: "Companies",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CurrentCompany",
                table: "CandidateProfiles",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAtUtc",
                table: "CandidateProfiles",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmploymentPreferences",
                table: "CandidateProfiles",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "GitHubUrl",
                table: "CandidateProfiles",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "CandidateProfiles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "LinkedInUrl",
                table: "CandidateProfiles",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "NoticePeriodDays",
                table: "CandidateProfiles",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PortfolioUrl",
                table: "CandidateProfiles",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PreferredLocations",
                table: "CandidateProfiles",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");

            // Preserve useful legacy values and disambiguate existing case/space duplicates before unique indexes are created.
            migrationBuilder.Sql("UPDATE CandidateProfiles SET PreferredLocations = PreferredLocation WHERE NULLIF(LTRIM(RTRIM(PreferredLocations)), N'') IS NULL AND NULLIF(LTRIM(RTRIM(PreferredLocation)), N'') IS NOT NULL;");
            migrationBuilder.Sql("UPDATE Jobs SET Status = CASE WHEN IsActive = 1 THEN 1 ELSE 4 END, WorkMode = 1;");
            migrationBuilder.Sql("UPDATE JobApplications SET Source = N'Platform' WHERE NULLIF(LTRIM(RTRIM(Source)), N'') IS NULL;");
            migrationBuilder.Sql(";WITH defaults AS (SELECT Id, ROW_NUMBER() OVER (PARTITION BY CandidateProfileId ORDER BY CreatedAt DESC, Id DESC) AS RowNumber FROM Resumes WHERE IsDefault = 1) UPDATE resume SET IsDefault = 0 FROM Resumes AS resume INNER JOIN defaults ON defaults.Id = resume.Id WHERE defaults.RowNumber > 1;");
            migrationBuilder.Sql(";WITH names AS (SELECT Id, UPPER(LTRIM(RTRIM(Name))) AS Normalized, ROW_NUMBER() OVER (PARTITION BY UPPER(LTRIM(RTRIM(Name))) ORDER BY Id) AS RowNumber FROM Skills) UPDATE skill SET NormalizedName = CASE WHEN names.RowNumber = 1 THEN LEFT(names.Normalized, 200) ELSE LEFT(names.Normalized, 165) + N'#LEGACY-' + CONVERT(nvarchar(20), names.Id) END FROM Skills AS skill INNER JOIN names ON names.Id = skill.Id;");
            migrationBuilder.Sql(";WITH names AS (SELECT Id, UPPER(LTRIM(RTRIM(Name))) AS Normalized, ROW_NUMBER() OVER (PARTITION BY UPPER(LTRIM(RTRIM(Name))) ORDER BY Id) AS RowNumber FROM Companies) UPDATE company SET NormalizedName = CASE WHEN names.RowNumber = 1 THEN LEFT(names.Normalized, 300) ELSE LEFT(names.Normalized, 260) + N'#LEGACY-' + CONVERT(nvarchar(20), names.Id) END FROM Companies AS company INNER JOIN names ON names.Id = company.Id;");

            migrationBuilder.CreateTable(
                name: "ApplicationStatusHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JobApplicationId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationStatusHistory", x => x.Id);
                    table.CheckConstraint("CK_ApplicationStatusHistory_Status", "Status BETWEEN 1 AND 10");
                    table.ForeignKey(
                        name: "FK_ApplicationStatusHistory_JobApplications_JobApplicationId",
                        column: x => x.JobApplicationId,
                        principalTable: "JobApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("INSERT INTO ApplicationStatusHistory (JobApplicationId, Status, Note, ChangedAtUtc, CreatedAt) SELECT Id, ApplicationStatus, N'Legacy status at backend MVP migration.', COALESCE(AppliedAt, CreatedAt), COALESCE(AppliedAt, CreatedAt) FROM JobApplications;");

            migrationBuilder.CreateTable(
                name: "InterviewSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CandidateProfileId = table.Column<int>(type: "int", nullable: false),
                    JobId = table.Column<int>(type: "int", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InterviewType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterviewSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InterviewSessions_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InterviewSessions_Jobs_JobId",
                        column: x => x.JobId,
                        principalTable: "Jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "JobIngestionRuns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Provider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Succeeded = table.Column<bool>(type: "bit", nullable: false),
                    JobsFound = table.Column<int>(type: "int", nullable: false),
                    ErrorSummary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobIngestionRuns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "JobSkills",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JobId = table.Column<int>(type: "int", nullable: false),
                    SkillId = table.Column<int>(type: "int", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobSkills", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobSkills_Jobs_JobId",
                        column: x => x.JobId,
                        principalTable: "Jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JobSkills_Skills_SkillId",
                        column: x => x.SkillId,
                        principalTable: "Skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InterviewAnswers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InterviewSessionId = table.Column<int>(type: "int", nullable: false),
                    Question = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Answer = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Score = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    Feedback = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterviewAnswers", x => x.Id);
                    table.CheckConstraint("CK_InterviewAnswers_Score", "Score IS NULL OR Score BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_InterviewAnswers_InterviewSessions_InterviewSessionId",
                        column: x => x.InterviewSessionId,
                        principalTable: "InterviewSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Skills_NormalizedName",
                table: "Skills",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Resumes_CandidateProfileId_IsDefault",
                table: "Resumes",
                columns: new[] { "CandidateProfileId", "IsDefault" },
                unique: true,
                filter: "[IsDefault] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_CandidateProfileId_IsRead_CreatedAt",
                table: "Notifications",
                columns: new[] { "CandidateProfileId", "IsRead", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_NormalizedSourceUrl",
                table: "Jobs",
                column: "NormalizedSourceUrl",
                unique: true,
                filter: "[NormalizedSourceUrl] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_Source_SourceJobId",
                table: "Jobs",
                columns: new[] { "Source", "SourceJobId" },
                unique: true,
                filter: "[SourceJobId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_Status_IsActive_PostedAtUtc",
                table: "Jobs",
                columns: new[] { "Status", "IsActive", "PostedAtUtc" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Jobs_Experience",
                table: "Jobs",
                sql: "ExperienceRequired IS NULL OR ExperienceRequired >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Jobs_SalaryRange",
                table: "Jobs",
                sql: "(MinSalary IS NULL OR MinSalary >= 0) AND (MaxSalary IS NULL OR MaxSalary >= 0) AND (MinSalary IS NULL OR MaxSalary IS NULL OR MinSalary <= MaxSalary)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Jobs_Status",
                table: "Jobs",
                sql: "Status BETWEEN 1 AND 4");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Jobs_WorkMode",
                table: "Jobs",
                sql: "WorkMode BETWEEN 1 AND 3");

            migrationBuilder.CreateIndex(
                name: "IX_JobMatches_CandidateProfileId_JobId",
                table: "JobMatches",
                columns: new[] { "CandidateProfileId", "JobId" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_JobMatches_Score",
                table: "JobMatches",
                sql: "MatchScore BETWEEN 0 AND 100");

            migrationBuilder.CreateIndex(
                name: "IX_JobApplications_CandidateProfileId_ApplicationStatus",
                table: "JobApplications",
                columns: new[] { "CandidateProfileId", "ApplicationStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_JobApplications_CandidateProfileId_JobId",
                table: "JobApplications",
                columns: new[] { "CandidateProfileId", "JobId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JobApplications_ResumeId",
                table: "JobApplications",
                column: "ResumeId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_JobApplications_Method",
                table: "JobApplications",
                sql: "ApplicationMethod BETWEEN 1 AND 3");

            migrationBuilder.AddCheckConstraint(
                name: "CK_JobApplications_Status",
                table: "JobApplications",
                sql: "ApplicationStatus BETWEEN 1 AND 10");

            migrationBuilder.CreateIndex(
                name: "IX_JobAlerts_CandidateProfileId_IsActive",
                table: "JobAlerts",
                columns: new[] { "CandidateProfileId", "IsActive" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_InterviewPractices_Answers",
                table: "InterviewPractices",
                sql: "TotalQuestions >= 0 AND CorrectAnswers >= 0 AND CorrectAnswers <= TotalQuestions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_InterviewPractices_Score",
                table: "InterviewPractices",
                sql: "Score BETWEEN 0 AND 100");

            migrationBuilder.CreateIndex(
                name: "IX_Companies_NormalizedName",
                table: "Companies",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSkills_CandidateProfileId_SkillId",
                table: "CandidateSkills",
                columns: new[] { "CandidateProfileId", "SkillId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSkills_SkillId_CandidateProfileId",
                table: "CandidateSkills",
                columns: new[] { "SkillId", "CandidateProfileId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_CandidateSkills_Experience",
                table: "CandidateSkills",
                sql: "ExperienceInMonths >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CandidateSkills_Proficiency",
                table: "CandidateSkills",
                sql: "ProficiencyLevel BETWEEN 1 AND 4");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateProfiles_UserId",
                table: "CandidateProfiles",
                column: "UserId",
                unique: true,
                filter: "[UserId] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CandidateProfiles_ExpectedSalary",
                table: "CandidateProfiles",
                sql: "ExpectedSalary >= 0 AND ExpectedSalary <= 100000000");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CandidateProfiles_Experience",
                table: "CandidateProfiles",
                sql: "TotalExperienceYears BETWEEN 0 AND 50");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CandidateProfiles_NoticePeriod",
                table: "CandidateProfiles",
                sql: "NoticePeriodDays IS NULL OR NoticePeriodDays BETWEEN 0 AND 365");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationStatusHistory_JobApplicationId_ChangedAtUtc",
                table: "ApplicationStatusHistory",
                columns: new[] { "JobApplicationId", "ChangedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InterviewAnswers_InterviewSessionId",
                table: "InterviewAnswers",
                column: "InterviewSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_InterviewSessions_CandidateProfileId_StartedAtUtc",
                table: "InterviewSessions",
                columns: new[] { "CandidateProfileId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InterviewSessions_JobId",
                table: "InterviewSessions",
                column: "JobId");

            migrationBuilder.CreateIndex(
                name: "IX_JobIngestionRuns_Provider_StartedAtUtc",
                table: "JobIngestionRuns",
                columns: new[] { "Provider", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSkills_JobId_SkillId",
                table: "JobSkills",
                columns: new[] { "JobId", "SkillId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JobSkills_SkillId",
                table: "JobSkills",
                column: "SkillId");

            migrationBuilder.AddForeignKey(
                name: "FK_CandidateSkills_CandidateProfiles_CandidateProfileId",
                table: "CandidateSkills",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CandidateSkills_Skills_SkillId",
                table: "CandidateSkills",
                column: "SkillId",
                principalTable: "Skills",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InterviewPractices_CandidateProfiles_CandidateProfileId",
                table: "InterviewPractices",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_JobAlerts_CandidateProfiles_CandidateProfileId",
                table: "JobAlerts",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_JobApplications_CandidateProfiles_CandidateProfileId",
                table: "JobApplications",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_JobApplications_Jobs_JobId",
                table: "JobApplications",
                column: "JobId",
                principalTable: "Jobs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_JobApplications_Resumes_ResumeId",
                table: "JobApplications",
                column: "ResumeId",
                principalTable: "Resumes",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_JobMatches_CandidateProfiles_CandidateProfileId",
                table: "JobMatches",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_JobMatches_Jobs_JobId",
                table: "JobMatches",
                column: "JobId",
                principalTable: "Jobs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_CandidateProfiles_CandidateProfileId",
                table: "Notifications",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Resumes_CandidateProfiles_CandidateProfileId",
                table: "Resumes",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CandidateSkills_CandidateProfiles_CandidateProfileId",
                table: "CandidateSkills");

            migrationBuilder.DropForeignKey(
                name: "FK_CandidateSkills_Skills_SkillId",
                table: "CandidateSkills");

            migrationBuilder.DropForeignKey(
                name: "FK_InterviewPractices_CandidateProfiles_CandidateProfileId",
                table: "InterviewPractices");

            migrationBuilder.DropForeignKey(
                name: "FK_JobAlerts_CandidateProfiles_CandidateProfileId",
                table: "JobAlerts");

            migrationBuilder.DropForeignKey(
                name: "FK_JobApplications_CandidateProfiles_CandidateProfileId",
                table: "JobApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_JobApplications_Jobs_JobId",
                table: "JobApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_JobApplications_Resumes_ResumeId",
                table: "JobApplications");

            migrationBuilder.DropForeignKey(
                name: "FK_JobMatches_CandidateProfiles_CandidateProfileId",
                table: "JobMatches");

            migrationBuilder.DropForeignKey(
                name: "FK_JobMatches_Jobs_JobId",
                table: "JobMatches");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_CandidateProfiles_CandidateProfileId",
                table: "Notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_Resumes_CandidateProfiles_CandidateProfileId",
                table: "Resumes");

            migrationBuilder.DropTable(
                name: "ApplicationStatusHistory");

            migrationBuilder.DropTable(
                name: "InterviewAnswers");

            migrationBuilder.DropTable(
                name: "JobIngestionRuns");

            migrationBuilder.DropTable(
                name: "JobSkills");

            migrationBuilder.DropTable(
                name: "InterviewSessions");

            migrationBuilder.DropIndex(
                name: "IX_Skills_NormalizedName",
                table: "Skills");

            migrationBuilder.DropIndex(
                name: "IX_Resumes_CandidateProfileId_IsDefault",
                table: "Resumes");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_CandidateProfileId_IsRead_CreatedAt",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Jobs_NormalizedSourceUrl",
                table: "Jobs");

            migrationBuilder.DropIndex(
                name: "IX_Jobs_Source_SourceJobId",
                table: "Jobs");

            migrationBuilder.DropIndex(
                name: "IX_Jobs_Status_IsActive_PostedAtUtc",
                table: "Jobs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Jobs_Experience",
                table: "Jobs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Jobs_SalaryRange",
                table: "Jobs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Jobs_Status",
                table: "Jobs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Jobs_WorkMode",
                table: "Jobs");

            migrationBuilder.DropIndex(
                name: "IX_JobMatches_CandidateProfileId_JobId",
                table: "JobMatches");

            migrationBuilder.DropCheckConstraint(
                name: "CK_JobMatches_Score",
                table: "JobMatches");

            migrationBuilder.DropIndex(
                name: "IX_JobApplications_CandidateProfileId_ApplicationStatus",
                table: "JobApplications");

            migrationBuilder.DropIndex(
                name: "IX_JobApplications_CandidateProfileId_JobId",
                table: "JobApplications");

            migrationBuilder.DropIndex(
                name: "IX_JobApplications_ResumeId",
                table: "JobApplications");

            migrationBuilder.DropCheckConstraint(
                name: "CK_JobApplications_Method",
                table: "JobApplications");

            migrationBuilder.DropCheckConstraint(
                name: "CK_JobApplications_Status",
                table: "JobApplications");

            migrationBuilder.DropIndex(
                name: "IX_JobAlerts_CandidateProfileId_IsActive",
                table: "JobAlerts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_InterviewPractices_Answers",
                table: "InterviewPractices");

            migrationBuilder.DropCheckConstraint(
                name: "CK_InterviewPractices_Score",
                table: "InterviewPractices");

            migrationBuilder.DropIndex(
                name: "IX_Companies_NormalizedName",
                table: "Companies");

            migrationBuilder.DropIndex(
                name: "IX_CandidateSkills_CandidateProfileId_SkillId",
                table: "CandidateSkills");

            migrationBuilder.DropIndex(
                name: "IX_CandidateSkills_SkillId_CandidateProfileId",
                table: "CandidateSkills");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CandidateSkills_Experience",
                table: "CandidateSkills");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CandidateSkills_Proficiency",
                table: "CandidateSkills");

            migrationBuilder.DropIndex(
                name: "IX_CandidateProfiles_UserId",
                table: "CandidateProfiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CandidateProfiles_ExpectedSalary",
                table: "CandidateProfiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CandidateProfiles_Experience",
                table: "CandidateProfiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CandidateProfiles_NoticePeriod",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "NormalizedName",
                table: "Skills");

            migrationBuilder.DropColumn(
                name: "ContentHashSha256",
                table: "Resumes");

            migrationBuilder.DropColumn(
                name: "ExtractedStructuredDataJson",
                table: "Resumes");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Resumes");

            migrationBuilder.DropColumn(
                name: "EmploymentType",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "NormalizedSourceUrl",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "PostedAtUtc",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "PreferredSkills",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "SourceJobId",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "WorkMode",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "ResumeId",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "NormalizedName",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "SourceCompanyId",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "CurrentCompany",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "DeletedAtUtc",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "EmploymentPreferences",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "GitHubUrl",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "LinkedInUrl",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "NoticePeriodDays",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "PortfolioUrl",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "PreferredLocations",
                table: "CandidateProfiles");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Skills",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "Source",
                table: "Jobs",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Location",
                table: "Jobs",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(300)",
                oldMaxLength: 300);

            migrationBuilder.AlterColumn<string>(
                name: "JobTitle",
                table: "Jobs",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "CompanyName",
                table: "Jobs",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(300)",
                oldMaxLength: 300);

            migrationBuilder.AlterColumn<decimal>(
                name: "MatchScore",
                table: "JobMatches",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "Score",
                table: "InterviewPractices",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Companies",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(300)",
                oldMaxLength: 300);

            migrationBuilder.CreateIndex(
                name: "IX_Resumes_CandidateProfileId",
                table: "Resumes",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_CandidateProfileId",
                table: "Notifications",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_JobMatches_CandidateProfileId",
                table: "JobMatches",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_JobApplications_CandidateProfileId",
                table: "JobApplications",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_JobAlerts_CandidateProfileId",
                table: "JobAlerts",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSkills_CandidateProfileId",
                table: "CandidateSkills",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSkills_SkillId",
                table: "CandidateSkills",
                column: "SkillId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateProfiles_UserId",
                table: "CandidateProfiles",
                column: "UserId",
                unique: true,
                filter: "[UserId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_CandidateSkills_CandidateProfiles_CandidateProfileId",
                table: "CandidateSkills",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CandidateSkills_Skills_SkillId",
                table: "CandidateSkills",
                column: "SkillId",
                principalTable: "Skills",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_InterviewPractices_CandidateProfiles_CandidateProfileId",
                table: "InterviewPractices",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_JobAlerts_CandidateProfiles_CandidateProfileId",
                table: "JobAlerts",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_JobApplications_CandidateProfiles_CandidateProfileId",
                table: "JobApplications",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_JobApplications_Jobs_JobId",
                table: "JobApplications",
                column: "JobId",
                principalTable: "Jobs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_JobMatches_CandidateProfiles_CandidateProfileId",
                table: "JobMatches",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_JobMatches_Jobs_JobId",
                table: "JobMatches",
                column: "JobId",
                principalTable: "Jobs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_CandidateProfiles_CandidateProfileId",
                table: "Notifications",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Resumes_CandidateProfiles_CandidateProfileId",
                table: "Resumes",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
