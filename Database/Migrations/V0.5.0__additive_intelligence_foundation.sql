-- O2Ban v0.5.0 additive migration for MariaDB 11.4
-- Run after a verified backup. No v0.4 table or column is dropped or renamed.
-- Legacy Evidence rows are copied into EvidenceClaims with LegacyImported status; originals remain untouched.

CREATE TABLE IF NOT EXISTS `Organizations` (
              `Id` int NOT NULL AUTO_INCREMENT,
              `Code` varchar(60) NOT NULL,
              `Name` varchar(180) NOT NULL,
              `OrganizationType` varchar(40) NOT NULL DEFAULT 'Buyer',
              `IsActive` tinyint(1) NOT NULL DEFAULT 1,
              `CreatedAt` datetime(6) NOT NULL,
              PRIMARY KEY (`Id`),
              UNIQUE KEY `IX_Organizations_Code` (`Code`)
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;;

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
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;;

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
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;;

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
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;;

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
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;;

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
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;;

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
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;;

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
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;;

CREATE TABLE IF NOT EXISTS `SchemaVersions` (
              `Version` varchar(30) NOT NULL,
              `AppliedAt` datetime(6) NOT NULL,
              PRIMARY KEY (`Version`)
            ) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;;

INSERT INTO `Organizations` (`Code`,`Name`,`OrganizationType`,`IsActive`,`CreatedAt`)
            VALUES ('PILOT-DEFAULT','محیط آزمایشی مستقل','Pilot',1,UTC_TIMESTAMP(6))
            ON DUPLICATE KEY UPDATE `Code`=`Code`;;

INSERT IGNORE INTO `UserOrganizationMemberships`
              (`UserId`,`OrganizationId`,`RoleCode`,`IsDefault`,`IsActive`,`CreatedAt`)
            SELECT u.`Id`, o.`Id`, u.`Role`, 1, u.`IsActive`, UTC_TIMESTAMP(6)
            FROM `Users` u CROSS JOIN `Organizations` o
            WHERE o.`Code`='PILOT-DEFAULT';;

INSERT IGNORE INTO `EvidenceClaims`
              (`SupplierId`,`OrganizationId`,`LegacyEvidenceId`,`ClaimType`,`Subject`,`Value`,`SourceType`,`SourceName`,`Status`,`RevisionNumber`,`CreatedBy`,`CreatedAt`)
            SELECT s.`Id`, o.`Id`, e.`Id`, 'Legacy', 'ادعای واردشده از نسخه قبلی', e.`Claim`,
              'LegacyImported', e.`Source`, 'LegacyImported', 1, 'v0.5-migration', e.`CreatedAt`
            FROM `Evidence` e
            INNER JOIN `Suppliers` s ON s.`Name`=e.`SupplierName`
            LEFT JOIN `Organizations` o ON o.`Code`='PILOT-DEFAULT'
            WHERE NOT EXISTS (SELECT 1 FROM `EvidenceClaims` c WHERE c.`LegacyEvidenceId`=e.`Id`);;

INSERT IGNORE INTO `SchemaVersions` (`Version`,`AppliedAt`)
            VALUES ('0.5.0',UTC_TIMESTAMP(6));;

-- Post-migration checks
SELECT `Version`, `AppliedAt` FROM `SchemaVersions` WHERE `Version`='0.5.0';
SELECT COUNT(*) AS `Organizations` FROM `Organizations`;
SELECT COUNT(*) AS `Memberships` FROM `UserOrganizationMemberships`;
SELECT COUNT(*) AS `LegacyClaimsImported` FROM `EvidenceClaims` WHERE `LegacyEvidenceId` IS NOT NULL;
SELECT COUNT(*) AS `LegacyEvidenceWithoutMatchingSupplier`
FROM `Evidence` e
LEFT JOIN `Suppliers` s ON s.`Name`=e.`SupplierName`
WHERE s.`Id` IS NULL;
