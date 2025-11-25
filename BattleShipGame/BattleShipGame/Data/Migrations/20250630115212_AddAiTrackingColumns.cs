using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BattleShipGame.Migrations
{
    /// <inheritdoc />
    public partial class AddAiTrackingColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AiCurrentHitsSerialized",
                table: "GameSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AiDirectionVectorSerialized",
                table: "GameSessions",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AiCurrentHitsSerialized",
                table: "GameSessions");

            migrationBuilder.DropColumn(
                name: "AiDirectionVectorSerialized",
                table: "GameSessions");
        }
    }
}
