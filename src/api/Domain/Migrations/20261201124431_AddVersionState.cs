using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LowlandTech.TinyTools.Api.Domain.Migrations
{
    /// <inheritdoc />
    public partial class AddVersionState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "State",
                schema: "tinytools",
                table: "TinyTools_TemplateVersions",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "State",
                schema: "tinytools",
                table: "TinyTools_TemplateVersions");
        }
    }
}
