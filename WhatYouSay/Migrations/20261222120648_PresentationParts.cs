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
        migrationBuilder.DropColumn(
            name: "PresentsHighlight",
            table: "Topics");

        migrationBuilder.DropColumn(
            name: "PresentsJoinPanel",
            table: "Topics");

        migrationBuilder.DropColumn(
            name: "PresentsNoteTree",
            table: "Topics");

        migrationBuilder.DropColumn(
            name: "PresentsOverview",
            table: "Topics");

        migrationBuilder.DropColumn(
            name: "PresentsResponses",
            table: "Topics");
    }
}
