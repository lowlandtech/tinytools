using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LowlandTech.TinyTools.Api.Domain.Migrations
{
    /// <inheritdoc />
    public partial class AddTemplateLabelGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TinyTools_TemplateLabelGroups",
                schema: "tinytools",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<string>(type: "text", nullable: false),
                    Exclusive = table.Column<bool>(type: "boolean", nullable: false),
                    Formula = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TinyTools_TemplateLabelGroups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TinyTools_TemplateLabels",
                schema: "tinytools",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Color = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<double>(type: "double precision", nullable: false),
                    GroupId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TinyTools_TemplateLabels", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TinyTools_TemplateLabels_TinyTools_TemplateLabelGroups_Grou~",
                        column: x => x.GroupId,
                        principalSchema: "tinytools",
                        principalTable: "TinyTools_TemplateLabelGroups",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TinyTools_TemplateTemplateLabel",
                schema: "tinytools",
                columns: table => new
                {
                    LabelsId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplatesId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TinyTools_TemplateTemplateLabel", x => new { x.LabelsId, x.TemplatesId });
                    table.ForeignKey(
                        name: "FK_TinyTools_TemplateTemplateLabel_TinyTools_TemplateLabels_La~",
                        column: x => x.LabelsId,
                        principalSchema: "tinytools",
                        principalTable: "TinyTools_TemplateLabels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TinyTools_TemplateTemplateLabel_TinyTools_Templates_Templat~",
                        column: x => x.TemplatesId,
                        principalSchema: "tinytools",
                        principalTable: "TinyTools_Templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TinyTools_TemplateLabels_GroupId",
                schema: "tinytools",
                table: "TinyTools_TemplateLabels",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_TinyTools_TemplateTemplateLabel_TemplatesId",
                schema: "tinytools",
                table: "TinyTools_TemplateTemplateLabel",
                column: "TemplatesId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TinyTools_TemplateTemplateLabel",
                schema: "tinytools");

            migrationBuilder.DropTable(
                name: "TinyTools_TemplateLabels",
                schema: "tinytools");

            migrationBuilder.DropTable(
                name: "TinyTools_TemplateLabelGroups",
                schema: "tinytools");
        }
    }
}
