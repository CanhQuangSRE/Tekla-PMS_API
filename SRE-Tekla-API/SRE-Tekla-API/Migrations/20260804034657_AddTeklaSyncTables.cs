using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SRE_Tekla_API.Migrations
{
    /// <inheritdoc />
    public partial class AddTeklaSyncTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Tekla_JointData",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FacilityCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Level1Code = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Level2Code = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Level3Code = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Level4Code = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    JointNo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Component1 = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Component2 = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    LevelDataType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProductNo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TeklaPartID = table.Column<int>(type: "int", nullable: false),
                    TeklaObjectID = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    VisualCheckResult = table.Column<int>(type: "int", nullable: false),
                    WeldingActualFinish = table.Column<int>(type: "int", nullable: false),
                    SyncStatus = table.Column<int>(type: "int", nullable: false),
                    SyncErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tekla_JointData", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tekla_PieceMarkData",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FacilityCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PieceMarkNo = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Level1Code = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Level2Code = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Level3Code = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Level4Code = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TeklaPartID = table.Column<int>(type: "int", nullable: false),
                    TeklaObjectID = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SyncStatus = table.Column<int>(type: "int", nullable: false),
                    SyncErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tekla_PieceMarkData", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tekla_JointData_TeklaObjectID",
                table: "Tekla_JointData",
                column: "TeklaObjectID");

            migrationBuilder.CreateIndex(
                name: "IX_Tekla_JointData_TeklaPartID",
                table: "Tekla_JointData",
                column: "TeklaPartID");

            migrationBuilder.CreateIndex(
                name: "IX_Tekla_PieceMarkData_TeklaObjectID",
                table: "Tekla_PieceMarkData",
                column: "TeklaObjectID");

            migrationBuilder.CreateIndex(
                name: "IX_Tekla_PieceMarkData_TeklaPartID",
                table: "Tekla_PieceMarkData",
                column: "TeklaPartID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Tekla_JointData");

            migrationBuilder.DropTable(
                name: "Tekla_PieceMarkData");
        }
    }
}
