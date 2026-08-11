using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SRE_Tekla_API.Migrations
{
    /// <inheritdoc />
    public partial class AddPmsInspectionColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AcceptedDate",
                table: "Tekla_PieceMarkData",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CheckedResult",
                table: "Tekla_PieceMarkData",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FinalCheckResult",
                table: "Tekla_JointData",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FinalDate",
                table: "Tekla_JointData",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FitupCheckResult",
                table: "Tekla_JointData",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FitupDate",
                table: "Tekla_JointData",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NDTCheckResult",
                table: "Tekla_JointData",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NDTDate",
                table: "Tekla_JointData",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AcceptedDate",
                table: "Tekla_PieceMarkData");

            migrationBuilder.DropColumn(
                name: "CheckedResult",
                table: "Tekla_PieceMarkData");

            migrationBuilder.DropColumn(
                name: "FinalCheckResult",
                table: "Tekla_JointData");

            migrationBuilder.DropColumn(
                name: "FinalDate",
                table: "Tekla_JointData");

            migrationBuilder.DropColumn(
                name: "FitupCheckResult",
                table: "Tekla_JointData");

            migrationBuilder.DropColumn(
                name: "FitupDate",
                table: "Tekla_JointData");

            migrationBuilder.DropColumn(
                name: "NDTCheckResult",
                table: "Tekla_JointData");

            migrationBuilder.DropColumn(
                name: "NDTDate",
                table: "Tekla_JointData");
        }
    }
}
