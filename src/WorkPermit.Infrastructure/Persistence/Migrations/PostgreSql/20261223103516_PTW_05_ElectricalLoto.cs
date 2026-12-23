using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkPermit.Infrastructure.Persistence.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class PTW_05_ElectricalLoto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "permit_electrical_loto",
                columns: table => new
                {
                    permit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    voltage_level = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    loto_tag_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    voltage_absence_verified = table.Column<bool>(type: "boolean", nullable: false),
                    qualification_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permit_electrical_loto", x => x.permit_id);
                    table.ForeignKey(
                        name: "FK_permit_electrical_loto_permits_permit_id",
                        column: x => x.permit_id,
                        principalTable: "permits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "permit_electrical_loto");
        }
    }
}
