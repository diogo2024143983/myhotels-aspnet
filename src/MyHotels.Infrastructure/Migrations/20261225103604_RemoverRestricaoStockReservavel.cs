using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyHotels.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoverRestricaoStockReservavel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Accommodations_AvailableWithStock",
                table: "Accommodations");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_Accommodations_AvailableWithStock",
                table: "Accommodations",
                sql: "[IsAvailableForBooking] = 0 OR [Stock] > 0");
        }
    }
}
