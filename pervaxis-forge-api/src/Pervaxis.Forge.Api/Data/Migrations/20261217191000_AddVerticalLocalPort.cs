/*
 ************************************************************************
 * Copyright (C) 2026 Clarivex Technologies Private Limited
 * All Rights Reserved.
 *
 * NOTICE: All intellectual and technical concepts contained
 * herein are proprietary to Clarivex Technologies Private Limited
 * and may be covered by Indian and Foreign Patents,
 * patents in process, and are protected by trade secret or
 * copyright law. Dissemination of this information or reproduction
 * of this material is strictly forbidden unless prior written
 * permission is obtained from Clarivex Technologies Private Limited.
 *
 * Product:   Pervaxis Platform
 * Website:   https://clarivex.tech
 ************************************************************************
 */

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pervaxis.Forge.Api.Data.Migrations
{
    // Written by hand without a Designer file, so EF did not find it; these attributes register it.
    /// <inheritdoc />
    [Microsoft.EntityFrameworkCore.Infrastructure.DbContext(typeof(ForgeDbContext))]
    [Migration("20261217191000_AddVerticalLocalPort")]
    public partial class AddVerticalLocalPort : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LocalPort",
                table: "verticals",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql(
                """
                WITH numbered AS (
                    SELECT "Id", ROW_NUMBER() OVER (ORDER BY "CreatedAt", "Id") AS "Number"
                    FROM "verticals"
                )
                UPDATE "verticals" AS v
                SET "LocalPort" = 4200 + numbered."Number"
                FROM numbered
                WHERE v."Id" = numbered."Id";
                """);

            migrationBuilder.AlterColumn<int>(
                name: "LocalPort",
                table: "verticals",
                type: "integer",
                nullable: false,
                defaultValue: 4201,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "idx_verticals_local_port",
                table: "verticals",
                column: "LocalPort",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "idx_verticals_local_port",
                table: "verticals");

            migrationBuilder.DropColumn(
                name: "LocalPort",
                table: "verticals");
        }
    }
}
