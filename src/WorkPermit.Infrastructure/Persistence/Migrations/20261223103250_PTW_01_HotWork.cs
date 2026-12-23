using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkPermit.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PTW_01_HotWork : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "permit_hot_work",
                columns: table => new
                {
                    permit_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ignition_source = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    lel_reading_pct = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    fire_watch_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    perimeter_radius_meters = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permit_hot_work", x => x.permit_id);
                    table.ForeignKey(
                        name: "FK_permit_hot_work_Users_fire_watch_user_id",
                        column: x => x.fire_watch_user_id,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_permit_hot_work_permits_permit_id",
                        column: x => x.permit_id,
                        principalTable: "permits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_permit_hot_work_fire_watch_user_id",
                table: "permit_hot_work",
                column: "fire_watch_user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "permit_hot_work");
        }
    }
}
