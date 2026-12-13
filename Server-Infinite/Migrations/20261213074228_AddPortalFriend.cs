using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServerInfinite.Migrations
{
    /// <inheritdoc />
    public partial class AddPortalFriend : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "exvs2ob_portal_friend",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RequesterCardId = table.Column<int>(type: "INTEGER", nullable: false),
                    TargetCardId = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<uint>(type: "INTEGER", nullable: false),
                    CreateTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTime = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exvs2ob_portal_friend", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_exvs2ob_portal_friend_RequesterCardId_TargetCardId",
                table: "exvs2ob_portal_friend",
                columns: new[] { "RequesterCardId", "TargetCardId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_exvs2ob_portal_friend_TargetCardId",
                table: "exvs2ob_portal_friend",
                column: "TargetCardId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "exvs2ob_portal_friend");
        }
    }
}
