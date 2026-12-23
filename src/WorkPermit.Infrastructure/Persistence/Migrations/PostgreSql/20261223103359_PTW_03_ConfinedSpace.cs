using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkPermit.Infrastructure.Persistence.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class PTW_03_ConfinedSpace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "permit_confined_space",
                columns: table => new
                {
                    permit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    equipment_tag = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    oxygen_pct = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    h2s_ppm = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    standby_attendant_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    rescue_plan_ref = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permit_confined_space", x => x.permit_id);
                    table.ForeignKey(
                        name: "FK_permit_confined_space_Users_standby_attendant_user_id",
                        column: x => x.standby_attendant_user_id,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_permit_confined_space_permits_permit_id",
                        column: x => x.permit_id,
                        principalTable: "permits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_permit_confined_space_standby_attendant_user_id",
                table: "permit_confined_space",
                column: "standby_attendant_user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "permit_confined_space");
        }
    }
}
