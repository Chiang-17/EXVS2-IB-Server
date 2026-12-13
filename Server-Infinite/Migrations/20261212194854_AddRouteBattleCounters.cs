using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServerInfinite.Migrations
{
    /// <inheritdoc />
    public partial class AddRouteBattleCounters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<uint>(
                name: "BossWinNum",
                table: "exvs2ob_stage_save_data",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "EliteWinNum",
                table: "exvs2ob_stage_save_data",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "NormalWinNum",
                table: "exvs2ob_stage_save_data",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "BossWinNum",
                table: "exvs2ob_route_battle_high_score",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "ClearNum",
                table: "exvs2ob_route_battle_high_score",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "EliteWinNum",
                table: "exvs2ob_route_battle_high_score",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "NormalWinNum",
                table: "exvs2ob_route_battle_high_score",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "PlayNum",
                table: "exvs2ob_route_battle_high_score",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BossWinNum",
                table: "exvs2ob_stage_save_data");

            migrationBuilder.DropColumn(
                name: "EliteWinNum",
                table: "exvs2ob_stage_save_data");

            migrationBuilder.DropColumn(
                name: "NormalWinNum",
                table: "exvs2ob_stage_save_data");

            migrationBuilder.DropColumn(
                name: "BossWinNum",
                table: "exvs2ob_route_battle_high_score");

            migrationBuilder.DropColumn(
                name: "ClearNum",
                table: "exvs2ob_route_battle_high_score");

            migrationBuilder.DropColumn(
                name: "EliteWinNum",
                table: "exvs2ob_route_battle_high_score");

            migrationBuilder.DropColumn(
                name: "NormalWinNum",
                table: "exvs2ob_route_battle_high_score");

            migrationBuilder.DropColumn(
                name: "PlayNum",
                table: "exvs2ob_route_battle_high_score");
        }
    }
}
