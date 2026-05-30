using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddCertificates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS `Certificates` (
                    `Id` int NOT NULL AUTO_INCREMENT,
                    `ApplicationId` int NOT NULL,
                    `InternshipId` int NOT NULL,
                    `UserId` int NOT NULL,
                    `StudentName` longtext CHARACTER SET utf8mb4 NOT NULL,
                    `InternshipTitle` longtext CHARACTER SET utf8mb4 NOT NULL,
                    `Company` longtext CHARACTER SET utf8mb4 NOT NULL,
                    `Score` int NOT NULL,
                    `TotalQuestions` int NOT NULL,
                    `Rank` int NOT NULL,
                    `VerificationCode` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
                    `IssuedAt` datetime(6) NOT NULL,
                    CONSTRAINT `PK_Certificates` PRIMARY KEY (`Id`),
                    CONSTRAINT `FK_Certificates_Applications_ApplicationId` FOREIGN KEY (`ApplicationId`) REFERENCES `Applications` (`Id`) ON DELETE CASCADE,
                    CONSTRAINT `FK_Certificates_Internships_InternshipId` FOREIGN KEY (`InternshipId`) REFERENCES `Internships` (`Id`) ON DELETE CASCADE,
                    CONSTRAINT `FK_Certificates_Users_UserId` FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`) ON DELETE CASCADE
                ) CHARACTER SET=utf8mb4;
                """);

            CreateIndexIfMissing(
                migrationBuilder,
                "IX_Certificates_ApplicationId",
                "CREATE UNIQUE INDEX `IX_Certificates_ApplicationId` ON `Certificates` (`ApplicationId`);");

            CreateIndexIfMissing(
                migrationBuilder,
                "IX_Certificates_InternshipId",
                "CREATE INDEX `IX_Certificates_InternshipId` ON `Certificates` (`InternshipId`);");

            CreateIndexIfMissing(
                migrationBuilder,
                "IX_Certificates_UserId",
                "CREATE INDEX `IX_Certificates_UserId` ON `Certificates` (`UserId`);");

            CreateIndexIfMissing(
                migrationBuilder,
                "IX_Certificates_VerificationCode",
                "CREATE UNIQUE INDEX `IX_Certificates_VerificationCode` ON `Certificates` (`VerificationCode`);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS `Certificates`;");
        }

        private static void CreateIndexIfMissing(
            MigrationBuilder migrationBuilder,
            string indexName,
            string createIndexSql)
        {
            migrationBuilder.Sql($"""
                SET @index_exists = (
                    SELECT COUNT(1)
                    FROM INFORMATION_SCHEMA.STATISTICS
                    WHERE TABLE_SCHEMA = DATABASE()
                      AND LOWER(TABLE_NAME) = LOWER('Certificates')
                      AND LOWER(INDEX_NAME) = LOWER('{indexName}')
                );
                SET @create_index_sql = IF(@index_exists = 0, '{createIndexSql.Replace("'", "''")}', 'SELECT 1;');
                PREPARE create_index_statement FROM @create_index_sql;
                EXECUTE create_index_statement;
                DEALLOCATE PREPARE create_index_statement;
                """);
        }
    }
}
