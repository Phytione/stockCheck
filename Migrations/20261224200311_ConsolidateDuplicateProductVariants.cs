using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FloStockSalesAPI.Migrations
{
    /// <inheritdoc />
    public partial class ConsolidateDuplicateProductVariants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                WITH grouped AS
                (
                    SELECT Name, Brand, Category, Size, Price,
                           SUM(Stock) AS TotalStock,
                           MIN(Id) AS KeepId
                    FROM Products
                    GROUP BY Name, Brand, Category, Size, Price
                    HAVING COUNT(*) > 1
                )
                UPDATE p
                SET p.Stock = g.TotalStock
                FROM Products p
                INNER JOIN grouped g
                    ON p.Id = g.KeepId;

                WITH duplicates AS
                (
                    SELECT Id,
                           ROW_NUMBER() OVER
                           (
                               PARTITION BY Name, Brand, Category, Size, Price
                               ORDER BY Id
                           ) AS VariantNumber
                    FROM Products
                )
                DELETE FROM Products
                WHERE Id IN (SELECT Id FROM duplicates WHERE VariantNumber > 1);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
