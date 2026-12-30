using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobPilotAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StoreGmailInternetMessageId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "InternetMessageId",
                table: "UnifiedMessages",
                type: "nvarchar(998)",
                maxLength: 998,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InternetMessageId",
                table: "UnifiedMessages");
        }
    }
}
