-- ====================================================================================
-- FYP2 - DailyVisitor: Complete, Clean & Super Simple Schema (14 Tables Total)
-- 6 Existing Working Tables + 8 Modular New Tables
-- Covers 100% of Figma Logic & Screens with Zero Redundancy
-- ====================================================================================

USE `FYP2`;

-- ------------------------------------------------------------------------------------
-- STEP 1: Safe additions to existing tables (No tables dropped, no data deleted)
-- ------------------------------------------------------------------------------------
DROP PROCEDURE IF EXISTS AddColumnIfMissing;
DELIMITER //
CREATE PROCEDURE AddColumnIfMissing(
    IN tblName VARCHAR(64),
    IN colName VARCHAR(64),
    IN colDef VARCHAR(255)
)
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME = tblName
          AND COLUMN_NAME = colName
    ) THEN
        SET @sql = CONCAT('ALTER TABLE `', tblName, '` ADD COLUMN `', colName, '` ', colDef);
        PREPARE stmt FROM @sql;
        EXECUTE stmt;
        DEALLOCATE PREPARE stmt;
    END IF;
END //
DELIMITER ;

CALL AddColumnIfMissing('Address', 'address_line', 'VARCHAR(255) DEFAULT NULL AFTER `area`');
CALL AddColumnIfMissing('ServiceProvider', 'rating', 'DECIMAL(2,1) NOT NULL DEFAULT 4.8');
CALL AddColumnIfMissing('ServiceRequest', 'address_id', 'INT DEFAULT NULL AFTER `start_date`');
CALL AddColumnIfMissing('ServiceRequest', 'notes', 'VARCHAR(500) DEFAULT NULL AFTER `status`');

DROP PROCEDURE IF EXISTS AddColumnIfMissing;

-- ------------------------------------------------------------------------------------
-- STEP 2: Product Catalog & Provider Custom Rates
-- ------------------------------------------------------------------------------------

-- 12 Master Products across the 3 services
CREATE TABLE IF NOT EXISTS `Product` (
  `product_id` INT NOT NULL AUTO_INCREMENT,
  `service_id` INT NOT NULL,
  `product_name` VARCHAR(100) NOT NULL,
  `unit` VARCHAR(20) NOT NULL,            -- 'L', 'kg', 'copy', 'visit'
  `language` VARCHAR(10) DEFAULT NULL,    -- 'EN', 'UR' (for newspapers)
  PRIMARY KEY (`product_id`),
  KEY `fk_product_service` (`service_id`),
  CONSTRAINT `fk_product_service` FOREIGN KEY (`service_id`)
    REFERENCES `Service` (`service_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Provider custom pricing per product (Rate card)
CREATE TABLE IF NOT EXISTS `ProviderPrice` (
  `price_id` INT NOT NULL AUTO_INCREMENT,
  `provider_id` INT NOT NULL,
  `product_id` INT NOT NULL,
  `price` DECIMAL(10,2) NOT NULL,         -- e.g. Rs. 110/L milk, Rs. 35/copy newspaper
  PRIMARY KEY (`price_id`),
  UNIQUE KEY `uk_provider_product` (`provider_id`, `product_id`),
  KEY `fk_price_product` (`product_id`),
  CONSTRAINT `fk_price_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_price_product` FOREIGN KEY (`product_id`)
    REFERENCES `Product` (`product_id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ------------------------------------------------------------------------------------
-- STEP 3: Active Subscriptions
-- ------------------------------------------------------------------------------------

-- When provider accepts ServiceRequest, this active contract is created
CREATE TABLE IF NOT EXISTS `Subscription` (
  `subscription_id` INT NOT NULL AUTO_INCREMENT,
  `request_id` INT DEFAULT NULL,
  `resident_id` INT NOT NULL,
  `provider_id` INT NOT NULL,
  `service_id` INT NOT NULL,
  `product_details` VARCHAR(255) NOT NULL DEFAULT 'Daily Service',  -- e.g. "Cow Milk 2L" or "Dawn 1 copy"
  `schedule` VARCHAR(100) NOT NULL DEFAULT 'Daily',                 -- 'Daily', 'Mon-Sat', 'Mon,Wed,Fri'
  `visit_time` VARCHAR(20) NOT NULL DEFAULT '07:00 AM',
  `visit_end_time` VARCHAR(20) NOT NULL DEFAULT '08:00 AM',
  `daily_rate` DECIMAL(10,2) NOT NULL DEFAULT 200.00,               -- Rate per Present day
  `status` ENUM('ACTIVE', 'PAUSED', 'COMPLETED') NOT NULL DEFAULT 'ACTIVE',
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`subscription_id`),
  KEY `fk_sub_resident` (`resident_id`),
  KEY `fk_sub_provider` (`provider_id`),
  CONSTRAINT `fk_sub_resident` FOREIGN KEY (`resident_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sub_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ------------------------------------------------------------------------------------
-- STEP 4: Attendance & Daily Deliveries
-- Handles:
--   1. Calendar-wise attendance (Green Present, Red Absent, Blue Out of Station)
--   2. Real-time visit workflow (Upcoming -> Arrived -> Approved -> Completed)
--   3. Resident daily quantity edit or skip for a specific day
-- ------------------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS `Attendance` (
  `attendance_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `attendance_date` DATE NOT NULL,
  `status` ENUM('PRESENT', 'ABSENT', 'OUT_OF_STATION', 'PENDING') NOT NULL DEFAULT 'PENDING',
  `marked_by` ENUM('PROVIDER', 'RESIDENT', 'SYSTEM') NOT NULL DEFAULT 'SYSTEM',
  `marked_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  `visit_status` VARCHAR(20) DEFAULT 'SCHEDULED',
  `is_skipped` TINYINT(1) NOT NULL DEFAULT 0,
  `quantity` DECIMAL(10,2) DEFAULT NULL,
  `requested_quantity` DECIMAL(10,2) DEFAULT NULL,
  `requested_is_skipped` TINYINT(1) DEFAULT NULL,
  `requested_notes` VARCHAR(255) DEFAULT NULL,
  `requested_at` DATETIME DEFAULT NULL,
  `notes` VARCHAR(255) DEFAULT NULL,
  `updated_at` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`attendance_id`),
  UNIQUE KEY `uk_sub_date` (`subscription_id`, `attendance_date`),
  KEY `fk_att_sub` (`subscription_id`),
  CONSTRAINT `fk_att_sub` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ------------------------------------------------------------------------------------
-- STEP 5: Alternates (For BOTH Resident Neighbours & Visitor Backup Colleagues)
-- ------------------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS `Alternate` (
  `alternate_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,                                              -- Resident or Provider
  `user_role` ENUM('RESIDENT', 'PROVIDER') NOT NULL,
  `name` VARCHAR(100) NOT NULL,
  `phone` VARCHAR(20) NOT NULL,
  `address` VARCHAR(255) DEFAULT NULL,
  `location_note` VARCHAR(100) DEFAULT NULL,                          -- e.g. "Next door (right)"
  `alternate_type` ENUM('NEIGHBOUR', 'FAMILY', 'COLLEAGUE', 'BACKUP') NOT NULL DEFAULT 'NEIGHBOUR',
  `status` ENUM('ACTIVE', 'PENDING') NOT NULL DEFAULT 'ACTIVE',
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`alternate_id`),
  KEY `fk_alt_user` (`user_id`),
  CONSTRAINT `fk_alt_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ------------------------------------------------------------------------------------
-- STEP 6: Out Of Station (For BOTH Resident Vacations & Visitor Leave)
-- ------------------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS `OutOfStation` (
  `oos_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `user_role` ENUM('RESIDENT', 'PROVIDER') NOT NULL,
  `start_date` DATE NOT NULL,
  `end_date` DATE NOT NULL,
  `action` ENUM('PAUSE', 'ALTERNATE') NOT NULL DEFAULT 'PAUSE',
  `alternate_id` INT DEFAULT NULL,
  `status` VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`oos_id`),
  KEY `fk_oos_user` (`user_id`),
  KEY `fk_oos_alt` (`alternate_id`),
  CONSTRAINT `fk_oos_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_oos_alt` FOREIGN KEY (`alternate_id`)
    REFERENCES `Alternate` (`alternate_id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ------------------------------------------------------------------------------------
-- STEP 7: Monthly Billing / Payments (Present Days × Daily Rate)
-- ------------------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS `Payment` (
  `payment_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `billing_month` VARCHAR(7) NOT NULL,                               -- e.g. '2026-02'
  `present_days` INT NOT NULL DEFAULT 0,
  `daily_rate` DECIMAL(10,2) NOT NULL DEFAULT 200.00,
  `total_amount` DECIMAL(10,2) NOT NULL DEFAULT 0.00,                -- present_days * daily_rate
  `status` ENUM('PAID', 'PENDING', 'OVERDUE') NOT NULL DEFAULT 'PENDING',
  `payment_method` ENUM('CASH', 'ONLINE') DEFAULT 'CASH',
  `payment_date` DATE DEFAULT NULL,
  `confirmed_by_provider` TINYINT(1) NOT NULL DEFAULT 0,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`payment_id`),
  UNIQUE KEY `uk_sub_month` (`subscription_id`, `billing_month`),
  KEY `fk_pay_sub` (`subscription_id`),
  CONSTRAINT `fk_pay_sub` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ------------------------------------------------------------------------------------
-- STEP 8: In-App Notifications
-- ------------------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS `Notification` (
  `notification_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `title` VARCHAR(100) NOT NULL,
  `message` VARCHAR(500) NOT NULL,
  `is_read` TINYINT(1) NOT NULL DEFAULT 0,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`notification_id`),
  KEY `fk_notif_user` (`user_id`),
  CONSTRAINT `fk_notif_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- ------------------------------------------------------------------------------------
-- STEP 9: Seed Product Catalog
-- ------------------------------------------------------------------------------------

INSERT IGNORE INTO `Product` (`product_id`, `service_id`, `product_name`, `unit`, `language`) VALUES
(1,  1, 'Cow Milk',           'L',     NULL),
(2,  1, 'Goat Milk',          'L',     NULL),
(3,  1, 'Camel Milk',         'L',     NULL),
(4,  1, 'Cheese',             'kg',    NULL),
(5,  1, 'Butter / Ghee',      'kg',    NULL),
(6,  2, 'Garbage Collection', 'visit', NULL),
(7,  3, 'Dawn',               'copy',  'EN'),
(8,  3, 'The News',           'copy',  'EN'),
(9,  3, 'Jang',               'copy',  'UR'),
(10, 3, 'Express',            'copy',  'UR'),
(11, 3, 'Tribune',            'copy',  'EN'),
(12, 3, 'Geo',                'copy',  'UR'),
(13, 5, 'Cow Milk',           'L',     NULL),
(14, 5, 'Goat Milk',          'L',     NULL),
(15, 5, 'Camel Milk',         'L',     NULL),
(16, 5, 'Cheese',             'kg',    NULL),
(17, 5, 'Butter / Ghee',      'kg',    NULL),
(18, 6, 'Dawn',               'copy',  'EN'),
(19, 6, 'The News',           'copy',  'EN'),
(20, 6, 'Jang',               'copy',  'UR'),
(21, 6, 'Express',            'copy',  'UR'),
(22, 6, 'Tribune',            'copy',  'EN'),
(23, 6, 'Geo',                'copy',  'UR');
