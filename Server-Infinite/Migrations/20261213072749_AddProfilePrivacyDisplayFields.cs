using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServerInfinite.Migrations
{
    /// <inheritdoc />
    public partial class AddProfilePrivacyDisplayFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "OpenFriendInfo",
                table: "exvs2ob_player_profile",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<uint>(
                name: "RecordDisplayMode",
                table: "exvs2ob_player_profile",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0u);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OpenFriendInfo",
                table: "exvs2ob_player_profile");

            migrationBuilder.DropColumn(
                name: "RecordDisplayMode",
                table: "exvs2ob_player_profile");
        }
    }
}
