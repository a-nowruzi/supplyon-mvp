-- O2Ban v0.5.2 unified procurement-feedback upgrade for MariaDB 11.4.
-- Take a verified backup before applying. This migration is additive; no existing rows are deleted.
ALTER TABLE `Suppliers` ADD COLUMN IF NOT EXISTS `Phone` varchar(40) NOT NULL DEFAULT '';
ALTER TABLE `Requirements` ADD COLUMN IF NOT EXISTS `RequestedDate` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6);
ALTER TABLE `Requirements` ADD COLUMN IF NOT EXISTS `RequiredDeliveryDate` datetime(6) NULL;
ALTER TABLE `Requirements` ADD COLUMN IF NOT EXISTS `Brand` varchar(180) NOT NULL DEFAULT '';
UPDATE `Requirements` SET `RequestedDate`=`CreatedAt` WHERE `RequestedDate` > `CreatedAt`;
ALTER TABLE `Offers` ADD COLUMN IF NOT EXISTS `ProductId` int NOT NULL DEFAULT 0;
ALTER TABLE `Offers` ADD COLUMN IF NOT EXISTS `ProductDescription` varchar(1000) NOT NULL DEFAULT '';
ALTER TABLE `Offers` ADD COLUMN IF NOT EXISTS `Unit` varchar(60) NOT NULL DEFAULT 'عدد';
CREATE INDEX IF NOT EXISTS `IX_Offers_ProductId` ON `Offers` (`ProductId`);
UPDATE `Offers` o JOIN `Products` p ON p.`Code` = CASE o.`RfqCode`
  WHEN 'RFQ-DOM-P-001' THEN 'AUT-P-001' WHEN 'RFQ-DOM-P-002' THEN 'AUT-P-002'
  WHEN 'RFQ-DOM-N-001' THEN 'AUT-N-001' WHEN 'RFQ-DOM-N-002' THEN 'AUT-N-004'
  WHEN 'RFQ-FOR-P-001' THEN 'AUT-P-006' WHEN 'RFQ-FOR-P-002' THEN 'AUT-P-008'
  WHEN 'RFQ-FOR-N-001' THEN 'AUT-N-006' WHEN 'RFQ-FOR-N-002' THEN 'AUT-N-010' ELSE '' END
SET o.`ProductId`=p.`Id`, o.`ProductDescription`=p.`TechnicalDescription`, o.`Unit`=p.`Unit`
WHERE o.`ProductId`=0;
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
ALTER TABLE `PurchaseHistory` ADD COLUMN IF NOT EXISTS `Quantity` decimal(18,2) NOT NULL DEFAULT 1;
ALTER TABLE `PurchaseHistory` ADD COLUMN IF NOT EXISTS `Unit` varchar(60) NOT NULL DEFAULT 'عدد';
ALTER TABLE `PurchaseHistory` ADD COLUMN IF NOT EXISTS `Currency` varchar(12) NOT NULL DEFAULT 'IRR';
ALTER TABLE `PurchaseHistory` ADD COLUMN IF NOT EXISTS `ConfirmationReference` varchar(180) NOT NULL DEFAULT '';
ALTER TABLE `PurchaseHistory` ADD COLUMN IF NOT EXISTS `ReferenceNote` varchar(500) NULL;
UPDATE `PurchaseHistory` SET `ConfirmationReference`=LEFT(`ReferenceNote`,180) WHERE `ReferenceNote` IS NOT NULL AND `ConfirmationReference`='';
CREATE TABLE IF NOT EXISTS `SchemaVersions` (`Version` varchar(30) NOT NULL, `AppliedAt` datetime(6) NOT NULL, PRIMARY KEY (`Version`)) CHARACTER SET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
INSERT IGNORE INTO `SchemaVersions` (`Version`,`AppliedAt`) VALUES ('0.5.2',UTC_TIMESTAMP(6));
