using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SRE_Tekla_API.Migrations
{
    /// <inheritdoc />
    public partial class AddObjectTypeColumnForTeklaPieceMarkAndJointData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ObjectType",
                table: "Tekla_PieceMarkData",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ObjectType",
                table: "Tekla_JointData",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ObjectType",
                table: "Tekla_PieceMarkData");

            migrationBuilder.DropColumn(
                name: "ObjectType",
                table: "Tekla_JointData");
        }
    }
}
