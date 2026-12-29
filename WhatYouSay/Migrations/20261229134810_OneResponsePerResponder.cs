using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhatYouSay.Migrations;

/// <inheritdoc />
public partial class _20261229134810_OneResponsePerResponder : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Withdraws all but each responder's latest response, because the index can't be created
        // over duplicates. The app migrates on startup, so it would not start on a database that has them.
        migrationBuilder.Sql(
            """
            UPDATE "Responses" SET "IsDeleted" = 1
            WHERE "IsDeleted" = 0 AND EXISTS (
                SELECT 1 FROM "Responses" AS "Later"
                WHERE "Later"."TopicId" = "Responses"."TopicId"
                    AND "Later"."AuthTokenHash" = "Responses"."AuthTokenHash"
                    AND "Later"."IsDeleted" = 0
                    AND "Later"."rowid" > "Responses"."rowid");
            """);

        migrationBuilder.CreateIndex(
            name: "IX_Responses_TopicId_AuthTokenHash",
            table: "Responses",
            columns: new[] { "TopicId", "AuthTokenHash" },
            unique: true,
            filter: "\"IsDeleted\" = 0");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Responses_TopicId_AuthTokenHash",
            table: "Responses");
    }
}
