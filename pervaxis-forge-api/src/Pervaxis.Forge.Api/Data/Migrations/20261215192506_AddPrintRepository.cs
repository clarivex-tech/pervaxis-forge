using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pervaxis.Forge.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPrintRepository : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BranchProtection",
                table: "generated_services",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DefaultBranch",
                table: "generated_services",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PushedAt",
                table: "generated_services",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RepositoryName",
                table: "generated_services",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RepositoryUrl",
                table: "generated_services",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BranchProtection",
                table: "generated_services");

            migrationBuilder.DropColumn(
                name: "DefaultBranch",
                table: "generated_services");

            migrationBuilder.DropColumn(
                name: "PushedAt",
                table: "generated_services");

            migrationBuilder.DropColumn(
                name: "RepositoryName",
                table: "generated_services");

            migrationBuilder.DropColumn(
                name: "RepositoryUrl",
                table: "generated_services");
        }
    }
}
