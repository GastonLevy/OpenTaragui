using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpenTaragui.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddRemoteIdToMikrotikInterface : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RemoteId",
                table: "Interfaces",
                type: "varchar(255)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Interfaces_MikrotikId_RemoteId",
                table: "Interfaces",
                columns: new[] { "MikrotikId", "RemoteId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Interfaces_MikrotikId_RemoteId",
                table: "Interfaces");

            migrationBuilder.DropColumn(
                name: "RemoteId",
                table: "Interfaces");
        }
    }
}
