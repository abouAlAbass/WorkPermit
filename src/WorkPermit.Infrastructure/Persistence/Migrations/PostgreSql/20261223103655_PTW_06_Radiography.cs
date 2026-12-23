using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkPermit.Infrastructure.Persistence.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class PTW_06_Radiography : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "permit_radiography",
                columns: table => new
                {
                    permit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_type = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    exclusion_radius_meters = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    off_shift_window = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    radiation_officer_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permit_radiography", x => x.permit_id);
                    table.ForeignKey(
                        name: "FK_permit_radiography_Users_radiation_officer_user_id",
                        column: x => x.radiation_officer_user_id,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_permit_radiography_permits_permit_id",
                        column: x => x.permit_id,
                        principalTable: "permits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_permit_radiography_radiation_officer_user_id",
                table: "permit_radiography",
                column: "radiation_officer_user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "permit_radiography");
        }
    }
}
