using Microsoft.EntityFrameworkCore;

namespace O2Ban.ValidationWorkspace.Data;

/// <summary>
/// Additive v0.5 schema bridge. It never drops or renames v0.4 tables/columns.
/// The SQL migration file in Database/Migrations is the operator-facing equivalent.
/// </summary>
public static class V05SchemaInitializer
{
    public static async Task EnsureAsync(AppDb db, CancellationToken cancellationToken = default)
    {
        var statements = new[]
        {
            "ALTER TABLE `Suppliers` ADD COLUMN IF NOT EXISTS `Phone` varchar(40) NOT NULL DEFAULT '';",
            "ALTER TABLE `Requirements` ADD COLUMN IF NOT EXISTS `RequestedDate` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6);",
            "ALTER TABLE `Requirements` ADD COLUMN IF NOT EXISTS `RequiredDeliveryDate` datetime(6) NULL;",
            "ALTER TABLE `Requirements` ADD COLUMN IF NOT EXISTS `Brand` varchar(180) NOT NULL DEFAULT '';",
            "ALTER TABLE `Offers` ADD COLUMN IF NOT EXISTS `ProductId` int NOT NULL DEFAULT 0;",
            "ALTER TABLE `Offers` ADD COLUMN IF NOT EXISTS `ProductDescription` varchar(1000) NOT NULL DEFAULT '';",
            "ALTER TABLE `Offers` ADD COLUMN IF NOT EXISTS `Unit` varchar(60) NOT NULL DEFAULT 'عدد';",
            "CREATE INDEX IF NOT EXISTS `IX_Offers_ProductId` ON `Offers` (`ProductId`);",
            """
            
            UPDATE `Offers` o JOIN `Products` p ON p.`Code` = CASE o.`RfqCode`
            
                WHEN 'RFQ-DOM-P-001' THEN 'AUT-P-001' WHEN 'RFQ-DOM-P-002' THEN 'AUT-P-002'
                WHEN 'RFQ-DOM-N-001' THEN 'AUT-N-001' WHEN 'RFQ-DOM-N-002' THEN 'AUT-N-004'
                WHEN 'RFQ-FOR-P-001' THEN 'AUT-P-006' WHEN 'RFQ-FOR-P-002' THEN 'AUT-P-008'
                WHEN 'RFQ-FOR-N-001' THEN 'AUT-N-006' WHEN 'RFQ-FOR-N-002' THEN 'AUT-N-010' ELSE '' END
               SET o.`ProductId`=p.`Id`, o.`ProductDescription`=p.`TechnicalDescription`, o.`Unit`=p.`Unit`
               WHERE o.`ProductId`=0;
            
            """,
            """
            
            CREATE TABLE IF NOT EXISTS `PurchaseHistory` (
            
              `Id` bigint NOT NULL AUTO_INCREMENT,
              `ProductId` int NOT NULL,
              `SupplierId` int NOT NULL,
              `UnitPrice` decimal(18,2) NOT NULL,
              `Quantity` decimal(18,2) NOT NULL DEFAULT 1,
              `Unit` varchar(60) NOT NULL DEFAULT 'عدد',
              `Currency` varchar(12) NOT NULL DEFAULT 'IRR',
              `PurchasedAt` datetime(6) NOT NULL,
              `ConfirmationReference` varchar(180) NOT NULL DEFAULT '',
              `ReferenceNote` varchar(500) NULL,
              `ConfirmedBy` varchar(180) NOT NULL,
              `ConfirmedAt` datetime(6) NOT NULL,
              PRIMARY KEY (`Id`),
              KEY `IX_PurchaseHistory_ProductId_PurchasedAt` (`ProductId`,`PurchasedAt`),
              CONSTRAINT `FK_PurchaseHistory_Products_ProductId` FOREIGN KEY (`ProductId`) REFERENCES `Products` (`Id`) ON DELETE RESTRICT,
              CONSTRAINT `FK_PurchaseHistory_Suppliers_SupplierId` FOREIGN KEY (`SupplierId`) REFERENCES `Suppliers` (`Id`) ON DELETE RESTRICT
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
            
            """,
            """
            CREATE TABLE IF NOT EXISTS `Organizations` (
              `Id` int NOT NULL AUTO_INCREMENT,
              `Code` varchar(60) NOT NULL,
              `Name` varchar(180) NOT NULL,
              `OrganizationType` varchar(40) NOT NULL DEFAULT 'Buyer',
              `IsActive` tinyint(1) NOT NULL DEFAULT 1,
              `CreatedAt` datetime(6) NOT NULL,
              PRIMARY KEY (`Id`),
              UNIQUE KEY `IX_Organizations_Code` (`Code`)
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
            """,
            """
            CREATE TABLE IF NOT EXISTS `UserOrganizationMemberships` (
              `Id` int NOT NULL AUTO_INCREMENT,
              `UserId` int NOT NULL,
              `OrganizationId` int NOT NULL,
              `RoleCode` varchar(60) NOT NULL,
              `IsDefault` tinyint(1) NOT NULL DEFAULT 0,
              `IsActive` tinyint(1) NOT NULL DEFAULT 1,
              `CreatedAt` datetime(6) NOT NULL,
              PRIMARY KEY (`Id`),
              UNIQUE KEY `IX_UserOrganizationMemberships_UserId_OrganizationId` (`UserId`,`OrganizationId`),
              CONSTRAINT `FK_UserOrganizationMemberships_Users_UserId` FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`) ON DELETE RESTRICT,
              CONSTRAINT `FK_UserOrganizationMemberships_Organizations_OrganizationId` FOREIGN KEY (`OrganizationId`) REFERENCES `Organizations` (`Id`) ON DELETE RESTRICT
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
            """,
            """
            CREATE TABLE IF NOT EXISTS `SupplierProducts` (
              `Id` int NOT NULL AUTO_INCREMENT,
              `SupplierId` int NOT NULL,
              `ProductId` int NOT NULL,
              `RelationshipType` varchar(40) NOT NULL,
              `Notes` varchar(1000) NOT NULL,
              `CreatedAt` datetime(6) NOT NULL,
              PRIMARY KEY (`Id`),
              UNIQUE KEY `IX_SupplierProducts_SupplierId_ProductId` (`SupplierId`,`ProductId`),
              CONSTRAINT `FK_SupplierProducts_Suppliers_SupplierId` FOREIGN KEY (`SupplierId`) REFERENCES `Suppliers` (`Id`) ON DELETE RESTRICT,
              CONSTRAINT `FK_SupplierProducts_Products_ProductId` FOREIGN KEY (`ProductId`) REFERENCES `Products` (`Id`) ON DELETE RESTRICT
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
            """,
            """
            CREATE TABLE IF NOT EXISTS `SupplierCapabilities` (
              `Id` int NOT NULL AUTO_INCREMENT,
              `SupplierId` int NOT NULL,
              `CapabilityType` varchar(60) NOT NULL,
              `Name` varchar(180) NOT NULL,
              `Value` varchar(500) NULL,
              `Unit` varchar(60) NULL,
              `Notes` varchar(1000) NULL,
              `ValidUntil` datetime(6) NULL,
              `CreatedAt` datetime(6) NOT NULL,
              PRIMARY KEY (`Id`),
              KEY `IX_SupplierCapabilities_SupplierId` (`SupplierId`),
              CONSTRAINT `FK_SupplierCapabilities_Suppliers_SupplierId` FOREIGN KEY (`SupplierId`) REFERENCES `Suppliers` (`Id`) ON DELETE RESTRICT
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
            """,
            """
            CREATE TABLE IF NOT EXISTS `EvidenceClaims` (
              `Id` int NOT NULL AUTO_INCREMENT,
              `SupplierId` int NOT NULL,
              `OrganizationId` int NULL,
              `LegacyEvidenceId` int NULL,
              `ClaimType` varchar(60) NOT NULL,
              `Subject` varchar(240) NOT NULL,
              `Value` longtext NOT NULL,
              `Unit` varchar(60) NULL,
              `SourceType` varchar(60) NOT NULL,
              `SourceName` varchar(180) NULL,
              `SourceReference` varchar(500) NULL,
              `Status` varchar(60) NOT NULL,
              `ValidFrom` datetime(6) NULL,
              `ValidUntil` datetime(6) NULL,
              `RevisionNumber` int NOT NULL DEFAULT 1,
              `PreviousClaimId` int NULL,
              `CreatedBy` varchar(180) NOT NULL,
              `CreatedAt` datetime(6) NOT NULL,
              PRIMARY KEY (`Id`),
              KEY `IX_EvidenceClaims_SupplierId_Status` (`SupplierId`,`Status`),
              KEY `IX_EvidenceClaims_LegacyEvidenceId` (`LegacyEvidenceId`),
              CONSTRAINT `FK_EvidenceClaims_Suppliers_SupplierId` FOREIGN KEY (`SupplierId`) REFERENCES `Suppliers` (`Id`) ON DELETE RESTRICT,
              CONSTRAINT `FK_EvidenceClaims_Organizations_OrganizationId` FOREIGN KEY (`OrganizationId`) REFERENCES `Organizations` (`Id`) ON DELETE RESTRICT
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
            """,
            """
            CREATE TABLE IF NOT EXISTS `EvidenceDocuments` (
              `Id` int NOT NULL AUTO_INCREMENT,
              `ClaimId` int NOT NULL,
              `OriginalFileName` varchar(255) NOT NULL,
              `StorageKey` varchar(500) NOT NULL,
              `Sha256` char(64) NOT NULL,
              `MediaType` varchar(180) NOT NULL,
              `FileSizeBytes` bigint NOT NULL,
              `Issuer` varchar(180) NULL,
              `IssuedAt` datetime(6) NULL,
              `ExpiresAt` datetime(6) NULL,
              `Status` varchar(40) NOT NULL,
              `UploadedBy` varchar(180) NOT NULL,
              `CreatedAt` datetime(6) NOT NULL,
              PRIMARY KEY (`Id`),
              KEY `IX_EvidenceDocuments_Sha256` (`Sha256`),
              CONSTRAINT `FK_EvidenceDocuments_EvidenceClaims_ClaimId` FOREIGN KEY (`ClaimId`) REFERENCES `EvidenceClaims` (`Id`) ON DELETE RESTRICT
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
            """,
            """
            CREATE TABLE IF NOT EXISTS `VerificationReviews` (
              `Id` int NOT NULL AUTO_INCREMENT,
              `ClaimId` int NOT NULL,
              `Decision` varchar(60) NOT NULL,
              `VerificationScope` varchar(500) NOT NULL,
              `Reviewer` varchar(180) NOT NULL,
              `Notes` varchar(2000) NOT NULL,
              `ReviewedAt` datetime(6) NOT NULL,
              PRIMARY KEY (`Id`),
              KEY `IX_VerificationReviews_ClaimId_ReviewedAt` (`ClaimId`,`ReviewedAt`),
              CONSTRAINT `FK_VerificationReviews_EvidenceClaims_ClaimId` FOREIGN KEY (`ClaimId`) REFERENCES `EvidenceClaims` (`Id`) ON DELETE RESTRICT
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
            """,
            """
            CREATE TABLE IF NOT EXISTS `AuditEvents` (
              `Id` bigint NOT NULL AUTO_INCREMENT,
              `EntityType` varchar(80) NOT NULL,
              `EntityId` varchar(80) NOT NULL,
              `Action` varchar(80) NOT NULL,
              `Actor` varchar(180) NOT NULL,
              `OrganizationCode` varchar(80) NULL,
              `DetailsJson` longtext NULL,
              `OccurredAt` datetime(6) NOT NULL,
              PRIMARY KEY (`Id`),
              KEY `IX_AuditEvents_EntityType_EntityId_OccurredAt` (`EntityType`,`EntityId`,`OccurredAt`),
              KEY `IX_AuditEvents_OccurredAt` (`OccurredAt`)
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
            """,
            """
            CREATE TABLE IF NOT EXISTS `SchemaVersions` (
              `Version` varchar(30) NOT NULL,
              `AppliedAt` datetime(6) NOT NULL,
              PRIMARY KEY (`Version`)
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
            """,
            """
            INSERT INTO `Organizations` (`Code`,`Name`,`OrganizationType`,`IsActive`,`CreatedAt`)
            VALUES ('PILOT-DEFAULT','محیط آزمایشی مستقل','Pilot',1,UTC_TIMESTAMP(6))
            ON DUPLICATE KEY UPDATE `Code`=`Code`;
            """,
            """
            INSERT IGNORE INTO `UserOrganizationMemberships`
              (`UserId`,`OrganizationId`,`RoleCode`,`IsDefault`,`IsActive`,`CreatedAt`)
            SELECT u.`Id`, o.`Id`, u.`Role`, 1, u.`IsActive`, UTC_TIMESTAMP(6)
            FROM `Users` u CROSS JOIN `Organizations` o
            WHERE o.`Code`='PILOT-DEFAULT';
            """,
            """
            INSERT IGNORE INTO `EvidenceClaims`
              (`SupplierId`,`OrganizationId`,`LegacyEvidenceId`,`ClaimType`,`Subject`,`Value`,`SourceType`,`SourceName`,`Status`,`RevisionNumber`,`CreatedBy`,`CreatedAt`)
            SELECT s.`Id`, o.`Id`, e.`Id`, 'Legacy', 'ادعای واردشده از نسخه قبلی', e.`Claim`,
              'LegacyImported', e.`Source`, 'LegacyImported', 1, 'v0.5-migration', e.`CreatedAt`
            FROM `Evidence` e
            INNER JOIN `Suppliers` s ON s.`Name`=e.`SupplierName`
            LEFT JOIN `Organizations` o ON o.`Code`='PILOT-DEFAULT'
            WHERE NOT EXISTS (SELECT 1 FROM `EvidenceClaims` c WHERE c.`LegacyEvidenceId`=e.`Id`);
            """,
            """
            INSERT IGNORE INTO `SchemaVersions` (`Version`,`AppliedAt`)
            VALUES ('0.5.0',UTC_TIMESTAMP(6));
            """,
            "ALTER TABLE `PurchaseHistory` ADD COLUMN IF NOT EXISTS `Quantity` decimal(18,2) NOT NULL DEFAULT 1;",
            "ALTER TABLE `PurchaseHistory` ADD COLUMN IF NOT EXISTS `Unit` varchar(60) NOT NULL DEFAULT 'عدد';",
            "ALTER TABLE `PurchaseHistory` ADD COLUMN IF NOT EXISTS `Currency` varchar(12) NOT NULL DEFAULT 'IRR';",
            "ALTER TABLE `PurchaseHistory` ADD COLUMN IF NOT EXISTS `ConfirmationReference` varchar(180) NOT NULL DEFAULT '';",
            "ALTER TABLE `PurchaseHistory` ADD COLUMN IF NOT EXISTS `ReferenceNote` varchar(500) NULL;",
            "UPDATE `PurchaseHistory` SET `ConfirmationReference`=LEFT(`ReferenceNote`,180) WHERE `ReferenceNote` IS NOT NULL AND `ConfirmationReference`='';",
            "INSERT IGNORE INTO `SchemaVersions` (`Version`,`AppliedAt`) VALUES ('0.5.1',UTC_TIMESTAMP(6));",
            "INSERT IGNORE INTO `SchemaVersions` (`Version`,`AppliedAt`) VALUES ('0.5.2',UTC_TIMESTAMP(6));"
        };

        foreach (var statement in statements)
            await db.Database.ExecuteSqlRawAsync(statement, cancellationToken);

        // Import records created by the alternate v0.5.1 package (plural table name) once.
        var alternateTableExists = await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS `Value` FROM information_schema.tables WHERE table_schema=DATABASE() AND table_name='PurchaseHistories'")
            .SingleAsync(cancellationToken);
        if (alternateTableExists > 0)
        {
            await db.Database.ExecuteSqlRawAsync("""
                INSERT IGNORE INTO `PurchaseHistory`
                  (`Id`,`ProductId`,`SupplierId`,`UnitPrice`,`Quantity`,`Unit`,`Currency`,`PurchasedAt`,`ConfirmationReference`,`ConfirmedBy`,`ConfirmedAt`)
                SELECT `Id`,`ProductId`,`SupplierId`,`UnitPrice`,`Quantity`,`Unit`,`Currency`,`PurchaseDate`,`ConfirmationReference`,`ConfirmedBy`,`ConfirmedAt`
                FROM `PurchaseHistories`
                WHERE NOT EXISTS (SELECT 1 FROM `PurchaseHistory` p WHERE p.`Id`=`PurchaseHistories`.`Id`)
                """, cancellationToken);
        }

        // Bridge the alternate v0.5.1 column names without referencing columns that may not exist.
        var alternateRequestDateExists = await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS `Value` FROM information_schema.columns WHERE table_schema=DATABASE() AND table_name='Requirements' AND column_name='RequestDate'")
            .SingleAsync(cancellationToken);
        if (alternateRequestDateExists > 0)
        {
            await db.Database.ExecuteSqlRawAsync(
                "UPDATE `Requirements` SET `RequestedDate`=`RequestDate` WHERE `RequestDate` IS NOT NULL",
                cancellationToken);
        }
        else
        {
            await db.Database.ExecuteSqlRawAsync(
                "UPDATE `Requirements` SET `RequestedDate`=`CreatedAt` WHERE `RequestedDate` > `CreatedAt`",
                cancellationToken);
        }

        var alternateProductCodeExists = await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS `Value` FROM information_schema.columns WHERE table_schema=DATABASE() AND table_name='Offers' AND column_name='ProductCode'")
            .SingleAsync(cancellationToken);
        if (alternateProductCodeExists > 0)
        {
            await db.Database.ExecuteSqlRawAsync(
                "UPDATE `Offers` o JOIN `Products` p ON p.`Code`=o.`ProductCode` SET o.`ProductId`=p.`Id`, o.`ProductDescription`=p.`TechnicalDescription`, o.`Unit`=p.`Unit` WHERE o.`ProductId`=0",
                cancellationToken);
        }
    }
}
