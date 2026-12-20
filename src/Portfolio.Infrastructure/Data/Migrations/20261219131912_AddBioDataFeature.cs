using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261219131912_AddBioDataFeature : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "BioDatas",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<int>(type: "int", nullable: false),
                Gender = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                ThemeKey = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                PhotoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                SecondaryPhotoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                PartnerPreferences = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                IsPublic = table.Column<bool>(type: "bit", nullable: false),
                ShareSlug = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                Career = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Contact = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Family = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Personal = table.Column<string>(type: "nvarchar(max)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BioDatas", x => x.Id);
                table.ForeignKey(
                    name: "FK_BioDatas_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "EducationItems",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                BioDataId = table.Column<int>(type: "int", nullable: false),
                SortOrder = table.Column<int>(type: "int", nullable: false),
                Degree = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Institution = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                Year = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                Score = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EducationItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_EducationItems_BioDatas_BioDataId",
                    column: x => x.BioDataId,
                    principalTable: "BioDatas",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_BioDatas_ShareSlug",
            table: "BioDatas",
            column: "ShareSlug",
            unique: true,
            filter: "[ShareSlug] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_BioDatas_UserId_Gender",
            table: "BioDatas",
            columns: new[] { "UserId", "Gender" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_EducationItems_BioDataId_SortOrder",
            table: "EducationItems",
            columns: new[] { "BioDataId", "SortOrder" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EducationItems");

        migrationBuilder.DropTable(
            name: "BioDatas");
    }
}
