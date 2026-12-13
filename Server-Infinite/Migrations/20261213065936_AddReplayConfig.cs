using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServerInfinite.Migrations
{
    /// <inheritdoc />
    public partial class AddReplayConfig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "exvs2ob_replay_config",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CardId = table.Column<int>(type: "INTEGER", nullable: false),
                    View1 = table.Column<uint>(type: "INTEGER", nullable: false),
                    View2Player = table.Column<uint>(type: "INTEGER", nullable: false),
                    View2Team = table.Column<uint>(type: "INTEGER", nullable: false),
                    UseCustomizeBgmFlag = table.Column<uint>(type: "INTEGER", nullable: false),
                    Timeline = table.Column<uint>(type: "INTEGER", nullable: false),
                    HideName = table.Column<uint>(type: "INTEGER", nullable: false),
                    CreateTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTime = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exvs2ob_replay_config", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_exvs2ob_replay_config_CardId",
                table: "exvs2ob_replay_config",
                column: "CardId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "exvs2ob_replay_config");
        }
    }
}
