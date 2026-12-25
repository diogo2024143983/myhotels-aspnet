using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyHotels.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ImagemHotel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "Image",
                table: "Hotels",
                type: "varbinary(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Image",
                table: "Hotels");
        }
    }
}
