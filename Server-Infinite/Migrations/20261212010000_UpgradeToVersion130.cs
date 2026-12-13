using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ServerInfinite.Persistence;

namespace ServerInfinite.Migrations;

// Keep the ID already recorded by preview builds to avoid adding the column twice.
[DbContext(typeof(ServerDbContext))]
[Migration("20261212010000_AddReplaySettings")]
public sealed class UpgradeToVersion130 : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ReplaySettingsJson",
            table: "exvs2ob_customize_profile",
            type: "TEXT",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("ALTER TABLE exvs2ob_customize_profile DROP COLUMN ReplaySettingsJson;");
    }
}
