using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServerInfinite.Migrations
{
    /// <inheritdoc />
    public partial class AddPracticeRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "exvs2ob_practice_scene_record",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CardId = table.Column<int>(type: "INTEGER", nullable: false),
                    SceneSeq = table.Column<uint>(type: "INTEGER", nullable: false),
                    SceneDifficulty = table.Column<uint>(type: "INTEGER", nullable: false),
                    BestScore = table.Column<uint>(type: "INTEGER", nullable: false),
                    PlayCount = table.Column<uint>(type: "INTEGER", nullable: false),
                    LastPlayedAt = table.Column<ulong>(type: "INTEGER", nullable: false),
                    CreateTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTime = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exvs2ob_practice_scene_record", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "exvs2ob_practice_summary_record",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CardId = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalHighScore = table.Column<uint>(type: "INTEGER", nullable: false),
                    ClearCount = table.Column<uint>(type: "INTEGER", nullable: false),
                    AllSClearCount = table.Column<uint>(type: "INTEGER", nullable: false),
                    CreateTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTime = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exvs2ob_practice_summary_record", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_exvs2ob_practice_scene_record_CardId_SceneSeq_SceneDifficulty",
                table: "exvs2ob_practice_scene_record",
                columns: new[] { "CardId", "SceneSeq", "SceneDifficulty" });

            migrationBuilder.CreateIndex(
                name: "IX_exvs2ob_practice_summary_record_CardId",
                table: "exvs2ob_practice_summary_record",
                column: "CardId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "exvs2ob_practice_scene_record");

            migrationBuilder.DropTable(
                name: "exvs2ob_practice_summary_record");
        }
    }
}
