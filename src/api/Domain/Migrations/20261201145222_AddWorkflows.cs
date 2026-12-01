using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LowlandTech.TinyTools.Api.Domain.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkflows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TinyTools_Workflows",
                schema: "tinytools",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TinyTools_Workflows", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TinyTools_WorkflowVersions",
                schema: "tinytools",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkflowId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Definition = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TinyTools_WorkflowVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TinyTools_WorkflowVersions_TinyTools_Workflows_WorkflowId",
                        column: x => x.WorkflowId,
                        principalSchema: "tinytools",
                        principalTable: "TinyTools_Workflows",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TinyTools_WorkflowVersions_WorkflowId",
                schema: "tinytools",
                table: "TinyTools_WorkflowVersions",
                column: "WorkflowId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TinyTools_WorkflowVersions",
                schema: "tinytools");

            migrationBuilder.DropTable(
                name: "TinyTools_Workflows",
                schema: "tinytools");
        }
    }
}
