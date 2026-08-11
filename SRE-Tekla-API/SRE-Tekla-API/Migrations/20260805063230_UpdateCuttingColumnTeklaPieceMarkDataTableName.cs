using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SRE_Tekla_API.Migrations
{
    /// <inheritdoc />
    public partial class UpdateCuttingColumnTeklaPieceMarkDataTableName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CheckedResult",
                table: "Tekla_PieceMarkData",
                newName: "CuttingCheckedResult");

            migrationBuilder.RenameColumn(
                name: "AcceptedDate",
                table: "Tekla_PieceMarkData",
                newName: "CuttingDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CuttingDate",
                table: "Tekla_PieceMarkData",
                newName: "AcceptedDate");

            migrationBuilder.RenameColumn(
                name: "CuttingCheckedResult",
                table: "Tekla_PieceMarkData",
                newName: "CheckedResult");
        }
    }
}
