using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServerInfinite.Migrations
{
    /// <inheritdoc />
    public partial class AddRouteBattleOptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<uint>(
                name: "BattleOption1",
                table: "exvs2ob_route_battle_setting",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "BattleOption2",
                table: "exvs2ob_route_battle_setting",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "BattleOption3",
                table: "exvs2ob_route_battle_setting",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BattleOption1",
                table: "exvs2ob_route_battle_setting");

            migrationBuilder.DropColumn(
                name: "BattleOption2",
                table: "exvs2ob_route_battle_setting");

            migrationBuilder.DropColumn(
                name: "BattleOption3",
                table: "exvs2ob_route_battle_setting");
        }
    }
}
