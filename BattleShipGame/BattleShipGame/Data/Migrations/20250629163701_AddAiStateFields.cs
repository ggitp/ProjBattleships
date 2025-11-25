using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BattleShipGame.Migrations
{
    /// <inheritdoc />
    public partial class AddAiStateFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AiTargetMode",
                table: "GameSessions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AiTargetQueueSerialized",
                table: "GameSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LastAiHitShipId",
                table: "GameSessions",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AiTargetMode",
                table: "GameSessions");

            migrationBuilder.DropColumn(
                name: "AiTargetQueueSerialized",
                table: "GameSessions");

            migrationBuilder.DropColumn(
                name: "LastAiHitShipId",
                table: "GameSessions");
        }
    }
}
