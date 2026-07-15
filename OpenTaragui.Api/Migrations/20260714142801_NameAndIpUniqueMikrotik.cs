using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpenTaragui.Api.Migrations
{
    /// <inheritdoc />
    public partial class NameAndIpUniqueMikrotik : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Mikrotiks",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext");

            migrationBuilder.AlterColumn<string>(
                name: "ManagementIp",
                table: "Mikrotiks",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext");

            migrationBuilder.CreateIndex(
                name: "IX_Mikrotiks_ManagementIp",
                table: "Mikrotiks",
                column: "ManagementIp",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Mikrotiks_Name",
                table: "Mikrotiks",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Mikrotiks_ManagementIp",
                table: "Mikrotiks");

            migrationBuilder.DropIndex(
                name: "IX_Mikrotiks_Name",
                table: "Mikrotiks");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Mikrotiks",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(255)");

            migrationBuilder.AlterColumn<string>(
                name: "ManagementIp",
                table: "Mikrotiks",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(255)");
        }
    }
}
