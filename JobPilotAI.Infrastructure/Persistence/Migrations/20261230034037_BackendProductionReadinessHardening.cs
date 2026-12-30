using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobPilotAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BackendProductionReadinessHardening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ApplicationStatusHistory_JobApplications_JobApplicationId",
                table: "ApplicationStatusHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_InterviewAnswers_InterviewSessions_InterviewSessionId",
                table: "InterviewAnswers");

            migrationBuilder.AddColumn<Guid>(
                name: "TokenFamilyId",
                table: "RefreshTokens",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_TokenFamilyId",
                table: "RefreshTokens",
                column: "TokenFamilyId");

            migrationBuilder.AddForeignKey(
                name: "FK_ApplicationStatusHistory_JobApplications_JobApplicationId",
                table: "ApplicationStatusHistory",
                column: "JobApplicationId",
                principalTable: "JobApplications",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InterviewAnswers_InterviewSessions_InterviewSessionId",
                table: "InterviewAnswers",
                column: "InterviewSessionId",
                principalTable: "InterviewSessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ApplicationStatusHistory_JobApplications_JobApplicationId",
                table: "ApplicationStatusHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_InterviewAnswers_InterviewSessions_InterviewSessionId",
                table: "InterviewAnswers");

            migrationBuilder.DropIndex(
                name: "IX_RefreshTokens_TokenFamilyId",
                table: "RefreshTokens");

            migrationBuilder.DropColumn(
                name: "TokenFamilyId",
                table: "RefreshTokens");

            migrationBuilder.AddForeignKey(
                name: "FK_ApplicationStatusHistory_JobApplications_JobApplicationId",
                table: "ApplicationStatusHistory",
                column: "JobApplicationId",
                principalTable: "JobApplications",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_InterviewAnswers_InterviewSessions_InterviewSessionId",
                table: "InterviewAnswers",
                column: "InterviewSessionId",
                principalTable: "InterviewSessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
