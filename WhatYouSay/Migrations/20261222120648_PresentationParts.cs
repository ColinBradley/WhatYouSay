using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhatYouSay.Migrations;

/// <inheritdoc />
public partial class _20261222120648_PresentationParts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Every part starts switched on, for existing topics too.
        migrationBuilder.AddColumn<bool>(
            name: "PresentsHighlight",
            table: "Topics",
            type: "INTEGER",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<bool>(
            name: "PresentsJoinPanel",
            table: "Topics",
            type: "INTEGER",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<bool>(
            name: "PresentsNoteTree",
            table: "Topics",
            type: "INTEGER",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<bool>(
            name: "PresentsOverview",
            table: "Topics",
            type: "INTEGER",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<bool>(
            name: "PresentsResponses",
            table: "Topics",
            type: "INTEGER",
            nullable: false,
            defaultValue: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // DropColumn would rebuild the table, which fails because triggers on other tables update it.
        // SQLite drops a column in place without touching any trigger.
        migrationBuilder.Sql(
            """
            ALTER TABLE "Topics" DROP COLUMN "PresentsHighlight";
            ALTER TABLE "Topics" DROP COLUMN "PresentsJoinPanel";
            ALTER TABLE "Topics" DROP COLUMN "PresentsNoteTree";
            ALTER TABLE "Topics" DROP COLUMN "PresentsOverview";
            ALTER TABLE "Topics" DROP COLUMN "PresentsResponses";
            """);
    }
}
