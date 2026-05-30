using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddPendingUserRegistrations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS `PendingUserRegistrations` (
                    `Id` int NOT NULL AUTO_INCREMENT,
                    `Name` longtext CHARACTER SET utf8mb4 NOT NULL,
                    `Email` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
                    `Password` longtext CHARACTER SET utf8mb4 NOT NULL,
                    `OtpCode` longtext CHARACTER SET utf8mb4 NOT NULL,
                    `OtpExpiresAt` datetime(6) NOT NULL,
                    `CreatedAt` datetime(6) NOT NULL,
                    CONSTRAINT `PK_PendingUserRegistrations` PRIMARY KEY (`Id`)
                ) CHARACTER SET=utf8mb4;
                """);

            migrationBuilder.Sql("""
                SET @index_exists = (
                    SELECT COUNT(1)
                    FROM INFORMATION_SCHEMA.STATISTICS
                    WHERE TABLE_SCHEMA = DATABASE()
                      AND LOWER(TABLE_NAME) = LOWER('PendingUserRegistrations')
                      AND LOWER(INDEX_NAME) = LOWER('IX_PendingUserRegistrations_Email')
                );
                SET @create_index_sql = IF(
                    @index_exists = 0,
                    'CREATE UNIQUE INDEX `IX_PendingUserRegistrations_Email` ON `PendingUserRegistrations` (`Email`);',
                    'SELECT 1;'
                );
                PREPARE create_index_statement FROM @create_index_sql;
                EXECUTE create_index_statement;
                DEALLOCATE PREPARE create_index_statement;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS `PendingUserRegistrations`;");
        }
    }
}
