-- =============================================================================
-- Space Impact Intelligence - MySQL Schema Script
-- Target: MySQL 8.0+ (compatible with Pomelo.EntityFrameworkCore.MySql)
--
-- This section defines the database schema: the Users, ImpactCategories,
-- Technologies, and ImpactRelations tables with their primary keys, NOT NULL
-- columns, the unique Email constraint, the three foreign keys, and the CHECK
-- constraints for Role, ImpactLevel, and CreationYear (1900-current year).
--
-- Tables are created in foreign-key dependency order so that referenced tables
-- exist before the tables that reference them:
--   Users, ImpactCategories  ->  Technologies  ->  ImpactRelations
--
-- Seed/sample data is provided separately (see the INSERT section).
-- =============================================================================

CREATE DATABASE IF NOT EXISTS `spaceimpactdb`
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE `spaceimpactdb`;

-- -----------------------------------------------------------------------------
-- Users
-- Auto-increment PK Id; NOT NULL Name, Email, PasswordHash, Role;
-- unique Email; Role limited to {Administrator, Researcher}.
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `Users` (
    `Id`            INT             NOT NULL AUTO_INCREMENT,
    `Name`          VARCHAR(200)    NOT NULL,
    `Email`         VARCHAR(256)    NOT NULL,
    `PasswordHash`  VARCHAR(255)    NOT NULL,
    `Role`          VARCHAR(20)     NOT NULL,
    CONSTRAINT `PK_Users` PRIMARY KEY (`Id`),
    CONSTRAINT `UQ_Users_Email` UNIQUE (`Email`),
    CONSTRAINT `CK_Users_Role` CHECK (`Role` IN ('Administrator', 'Researcher'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- ImpactCategories
-- Auto-increment PK Id; NOT NULL Name; nullable Description.
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `ImpactCategories` (
    `Id`            INT             NOT NULL AUTO_INCREMENT,
    `Name`          VARCHAR(200)    NOT NULL,
    `Description`   VARCHAR(1000)   NULL,
    CONSTRAINT `PK_ImpactCategories` PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -----------------------------------------------------------------------------
-- Technologies
-- Auto-increment PK Id; NOT NULL Name, CategoryId; nullable Description,
-- SpaceMission; CreationYear constrained to 1900..2026 (current year);
-- CategoryId is a NOT NULL foreign key referencing ImpactCategories.Id.
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `Technologies` (
    `Id`            INT             NOT NULL AUTO_INCREMENT,
    `Name`          VARCHAR(200)    NOT NULL,
    `Description`   VARCHAR(1000)   NULL,
    `SpaceMission`  VARCHAR(200)    NULL,
    `CreationYear`  INT             NOT NULL,
    `CategoryId`    INT             NOT NULL,
    CONSTRAINT `PK_Technologies` PRIMARY KEY (`Id`),
    CONSTRAINT `CK_Technologies_CreationYear` CHECK (`CreationYear` BETWEEN 1900 AND 2026),
    CONSTRAINT `FK_Technologies_ImpactCategories_CategoryId`
        FOREIGN KEY (`CategoryId`) REFERENCES `ImpactCategories` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE INDEX `IX_Technologies_CategoryId` ON `Technologies` (`CategoryId`);

-- -----------------------------------------------------------------------------
-- ImpactRelations
-- Auto-increment PK Id; NOT NULL TechnologyId, CategoryId, ImpactLevel;
-- ImpactLevel limited to {Low, Medium, High};
-- TechnologyId references Technologies.Id; CategoryId references
-- ImpactCategories.Id (both NOT NULL foreign keys).
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS `ImpactRelations` (
    `Id`            INT             NOT NULL AUTO_INCREMENT,
    `TechnologyId`  INT             NOT NULL,
    `CategoryId`    INT             NOT NULL,
    `ImpactLevel`   VARCHAR(10)     NOT NULL,
    CONSTRAINT `PK_ImpactRelations` PRIMARY KEY (`Id`),
    CONSTRAINT `CK_ImpactRelations_ImpactLevel` CHECK (`ImpactLevel` IN ('Low', 'Medium', 'High')),
    CONSTRAINT `FK_ImpactRelations_Technologies_TechnologyId`
        FOREIGN KEY (`TechnologyId`) REFERENCES `Technologies` (`Id`),
    CONSTRAINT `FK_ImpactRelations_ImpactCategories_CategoryId`
        FOREIGN KEY (`CategoryId`) REFERENCES `ImpactCategories` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE INDEX `IX_ImpactRelations_TechnologyId` ON `ImpactRelations` (`TechnologyId`);
CREATE INDEX `IX_ImpactRelations_CategoryId` ON `ImpactRelations` (`CategoryId`);

-- =============================================================================
-- Seed / Sample Data
--
-- Populates every table with at least one row (Requirement 5.9) and inserts
-- exactly the six required ImpactCategories (Requirement 5.10):
--   Health, Agriculture, Logistics, Sustainability, Energy, Telecommunications.
--
-- Rows are inserted in foreign-key dependency order:
--   1) ImpactCategories and Users (no outbound FKs)
--   2) Technologies        (FK -> ImpactCategories)
--   3) ImpactRelations     (FK -> Technologies, ImpactCategories)
--
-- Explicit Id values are used so the ImpactRelations can reference stable
-- TechnologyId / CategoryId values regardless of AUTO_INCREMENT state.
--
-- Sample user credentials (for documentation / local testing only):
--   - Both sample users share the plaintext password: Password123
--   - PasswordHash stores a 60-character BCrypt hash ($2b$ format) of that
--     password. Replace these accounts before any non-local deployment.
-- =============================================================================

-- -----------------------------------------------------------------------------
-- ImpactCategories — exactly the six required sectors (Requirement 5.10)
-- -----------------------------------------------------------------------------
INSERT INTO `ImpactCategories` (`Id`, `Name`, `Description`) VALUES
    (1, 'Health',             'Medical, diagnostic, and public-health applications on Earth.'),
    (2, 'Agriculture',        'Crop monitoring, food production, and farming efficiency.'),
    (3, 'Logistics',          'Transport, supply chain, navigation, and fleet operations.'),
    (4, 'Sustainability',     'Environmental protection, resource reuse, and climate resilience.'),
    (5, 'Energy',             'Power generation, storage, and distribution.'),
    (6, 'Telecommunications', 'Connectivity, broadcasting, and data transmission.');

-- -----------------------------------------------------------------------------
-- Users — one Administrator and one Researcher (Requirement 5.9)
-- Plaintext password for both sample accounts: Password123
-- PasswordHash is a real 60-char BCrypt ($2b$) hash of "Password123".
-- -----------------------------------------------------------------------------
INSERT INTO `Users` (`Id`, `Name`, `Email`, `PasswordHash`, `Role`) VALUES
    (1, 'Sample Administrator', 'admin@spaceimpact.local',      '$2b$11$Y007o5ArdSGpwSoJMGlPteZbx93S7tBSydTS/HXpardkfj31kndHi', 'Administrator'),
    (2, 'Sample Researcher',    'researcher@spaceimpact.local', '$2b$11$qLTw4DJeIKohyqX9MaRqHuyhvLIZ0IzMQTVl8Q5GsGidWkSv/7TwS', 'Researcher');

-- -----------------------------------------------------------------------------
-- Technologies — space-derived technologies referencing valid CategoryIds
-- (Requirement 5.9). CreationYear values fall within 1957..current year.
-- -----------------------------------------------------------------------------
INSERT INTO `Technologies` (`Id`, `Name`, `Description`, `SpaceMission`, `CreationYear`, `CategoryId`) VALUES
    (1, 'Satellite Communication', 'Orbital relay technology enabling global voice and data connectivity.', 'Syncom / Early Bird', 1965, 6),
    (2, 'Water Purification',      'Membrane and filtration systems derived from spacecraft life-support recycling.', 'ISS ECLSS', 2003, 4),
    (3, 'Autonomous Robotics',     'Self-navigating robotic systems adapted from planetary rover guidance.', 'Mars Exploration Rovers', 2004, 3);

-- -----------------------------------------------------------------------------
-- ImpactRelations — technology-to-sector impact weights (Requirement 5.9).
-- ImpactLevel is constrained to {Low, Medium, High}.
-- -----------------------------------------------------------------------------
INSERT INTO `ImpactRelations` (`Id`, `TechnologyId`, `CategoryId`, `ImpactLevel`) VALUES
    -- Satellite Communication: strongest in Telecommunications, supports Logistics.
    (1, 1, 6, 'High'),
    (2, 1, 3, 'Medium'),
    -- Water Purification: strongest in Health, supports Sustainability and Agriculture.
    (3, 2, 1, 'High'),
    (4, 2, 4, 'Medium'),
    (5, 2, 2, 'Low'),
    -- Autonomous Robotics: strongest in Logistics, supports Agriculture.
    (6, 3, 3, 'High'),
    (7, 3, 2, 'Medium');
