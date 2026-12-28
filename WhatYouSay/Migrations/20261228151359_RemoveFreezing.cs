using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhatYouSay.Migrations;

/// <inheritdoc />
public partial class _20261228151359_RemoveFreezing : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // DropColumn would rebuild the table, which loses the triggers that move the input revision.
        // SQLite drops a column in place without touching any trigger.
        migrationBuilder.Sql("""ALTER TABLE "Responses" DROP COLUMN "IsFrozen";""");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsFrozen",
            table: "Responses",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);
    }
}
