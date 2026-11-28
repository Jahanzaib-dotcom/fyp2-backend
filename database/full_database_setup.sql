-- ====================================================================================
-- FYP 2 - SMART VISITOR SYSTEM
-- Complete Database Schema Setup (All 15 Tables)
-- ====================================================================================
-- This script safely drops existing tables (in foreign key order) and recreates
-- all 15 tables with exact data types, constraints, and relationships.
-- ====================================================================================

CREATE DATABASE IF NOT EXISTS `FYP2`
  DEFAULT CHARACTER SET utf8mb4
  COLLATE utf8mb4_0900_ai_ci;

USE `FYP2`;

SET @OLD_FOREIGN_KEY_CHECKS = @@FOREIGN_KEY_CHECKS;
SET FOREIGN_KEY_CHECKS = 0;

-- ------------------------------------------------------------------------------------
-- Drop Existing Tables (Reverse Dependency Order)
-- ------------------------------------------------------------------------------------
DROP TABLE IF EXISTS `Rating`;
DROP TABLE IF EXISTS `Notification`;
DROP TABLE IF EXISTS `Payment`;
DROP TABLE IF EXISTS `OutOfStation`;
DROP TABLE IF EXISTS `Alternate`;
DROP TABLE IF EXISTS `Attendance`;
DROP TABLE IF EXISTS `Subscription`;
DROP TABLE IF EXISTS `ServiceRequest`;
DROP TABLE IF EXISTS `ProviderPrice`;
DROP TABLE IF EXISTS `Product`;
DROP TABLE IF EXISTS `Shift`;
DROP TABLE IF EXISTS `ServiceProvider`;
DROP TABLE IF EXISTS `Service`;
DROP TABLE IF EXISTS `Address`;
DROP TABLE IF EXISTS `User`;

-- ====================================================================================
-- 1. USER TABLE
-- Stores both Residents and Service Providers with authentication & radius
-- ====================================================================================
CREATE TABLE `User` (
  `user_id` INT NOT NULL AUTO_INCREMENT,
  `user_name` VARCHAR(100) NOT NULL,
  `user_email` VARCHAR(150) NOT NULL,
  `user_password` VARCHAR(255) NOT NULL,
  `gender` VARCHAR(10) DEFAULT NULL,
  `contact_no` VARCHAR(20) DEFAULT NULL,
  `role` ENUM('RESIDENT', 'PROVIDER') NOT NULL,
  `user_image` VARCHAR(255) DEFAULT NULL,
  `alert_radius_meters` INT DEFAULT 200,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`user_id`),
  UNIQUE KEY `uk_user_email` (`user_email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 2. ADDRESS TABLE
-- Physical location, lat/lng coordinates, city and area for geofencing
-- ====================================================================================
CREATE TABLE `Address` (
  `address_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `latitude` DECIMAL(10, 8) NOT NULL,
  `longitude` DECIMAL(11, 8) NOT NULL,
  `country` VARCHAR(100) DEFAULT 'Pakistan',
  `province` VARCHAR(100) DEFAULT 'Punjab',
  `city` VARCHAR(100) DEFAULT 'Chakwal',
  `area` VARCHAR(100) DEFAULT NULL,
  `address_line` VARCHAR(255) DEFAULT NULL,
  `location_type` VARCHAR(50) DEFAULT 'Home',
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`address_id`),
  KEY `idx_address_user` (`user_id`),
  CONSTRAINT `fk_address_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 3. SERVICE TABLE
-- Master categories of daily recurring services (Milk, Newspaper, Garbage, etc.)
-- ====================================================================================
CREATE TABLE `Service` (
  `service_id` INT NOT NULL AUTO_INCREMENT,
  `service` VARCHAR(100) NOT NULL,
  PRIMARY KEY (`service_id`),
  UNIQUE KEY `uk_service_name` (`service`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 4. SERVICE PROVIDER TABLE
-- Provider profile linking a User to their primary Service, radius, and rating
-- ====================================================================================
CREATE TABLE `ServiceProvider` (
  `provider_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `service_id` INT NOT NULL,
  `service_radius_km` INT NOT NULL DEFAULT 5,
  `rating` DECIMAL(2, 1) NOT NULL DEFAULT 4.8,
  PRIMARY KEY (`provider_id`),
  UNIQUE KEY `uk_provider_user` (`user_id`),
  KEY `idx_provider_service` (`service_id`),
  CONSTRAINT `fk_sp_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sp_service` FOREIGN KEY (`service_id`)
    REFERENCES `Service` (`service_id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 5. SHIFT TABLE
-- Operating hours, delivery time windows, and active days for providers
-- ====================================================================================
CREATE TABLE `Shift` (
  `shift_id` INT NOT NULL AUTO_INCREMENT,
  `provider_id` INT NOT NULL,
  `start_time` TIME NOT NULL,
  `end_time` TIME NOT NULL,
  `days` VARCHAR(100) NOT NULL,
  `label` VARCHAR(100) DEFAULT NULL,
  `day` VARCHAR(100) GENERATED ALWAYS AS (`days`) VIRTUAL,
  PRIMARY KEY (`shift_id`),
  KEY `idx_shift_provider` (`provider_id`),
  CONSTRAINT `fk_shift_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 6. PRODUCT TABLE
-- Specific items offered under each service (Cow Milk, Buffalo Milk, Dawn, etc.)
-- ====================================================================================
CREATE TABLE `Product` (
  `product_id` INT NOT NULL AUTO_INCREMENT,
  `service_id` INT NOT NULL,
  `product_name` VARCHAR(100) NOT NULL,
  `unit` VARCHAR(20) NOT NULL, -- 'L', 'kg', 'copy', 'month', 'item'
  `language` VARCHAR(10) DEFAULT NULL, -- 'EN', 'UR' (for newspapers)
  `is_active` TINYINT(1) NOT NULL DEFAULT 1,
  PRIMARY KEY (`product_id`),
  KEY `idx_product_service` (`service_id`),
  CONSTRAINT `fk_product_service` FOREIGN KEY (`service_id`)
    REFERENCES `Service` (`service_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 7. PROVIDER PRICE TABLE
-- Provider custom pricing rate card per product (e.g. Rs. 150/L)
-- ====================================================================================
CREATE TABLE `ProviderPrice` (
  `price_id` INT NOT NULL AUTO_INCREMENT,
  `provider_id` INT NOT NULL,
  `product_id` INT NOT NULL,
  `price` DECIMAL(10, 2) NOT NULL,
  PRIMARY KEY (`price_id`),
  UNIQUE KEY `uk_provider_product` (`provider_id`, `product_id`),
  KEY `idx_price_product` (`product_id`),
  CONSTRAINT `fk_pp_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_pp_product` FOREIGN KEY (`product_id`)
    REFERENCES `Product` (`product_id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 8. SERVICE REQUEST TABLE
-- Resident requests sent to providers (Pending, Accepted, Rejected)
-- ====================================================================================
CREATE TABLE `ServiceRequest` (
  `request_id` INT NOT NULL AUTO_INCREMENT,
  `resident_id` INT NOT NULL,
  `provider_id` INT NOT NULL,
  `service_id` INT NOT NULL,
  `start_date` DATE NOT NULL,
  `address_id` INT DEFAULT NULL,
  `selected_days` VARCHAR(255) NOT NULL DEFAULT 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday',
  `from_time` TIME NOT NULL,
  `to_time` TIME NOT NULL,
  `status` VARCHAR(50) DEFAULT 'PENDING', -- 'PENDING', 'ACCEPTED', 'REJECTED'
  `notes` VARCHAR(500) DEFAULT NULL,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`request_id`),
  KEY `idx_sr_resident` (`resident_id`),
  KEY `idx_sr_provider` (`provider_id`),
  KEY `idx_sr_service` (`service_id`),
  CONSTRAINT `fk_sr_resident` FOREIGN KEY (`resident_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sr_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sr_service` FOREIGN KEY (`service_id`)
    REFERENCES `Service` (`service_id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 9. SUBSCRIPTION TABLE
-- Active contract created when a provider accepts a ServiceRequest
-- ====================================================================================
CREATE TABLE `Subscription` (
  `subscription_id` INT NOT NULL AUTO_INCREMENT,
  `request_id` INT DEFAULT NULL,
  `resident_id` INT NOT NULL,
  `provider_id` INT NOT NULL,
  `service_id` INT NOT NULL,
  `address_id` INT DEFAULT NULL,
  `start_date` DATE NOT NULL,
  `schedule` VARCHAR(100) NOT NULL DEFAULT 'Daily',
  `visit_time` VARCHAR(20) NOT NULL DEFAULT '07:00 AM',
  `visit_end_time` VARCHAR(20) NOT NULL DEFAULT '08:00 AM',
  `daily_rate` DECIMAL(10, 2) NOT NULL DEFAULT 200.00,
  `product_details` TEXT,
  `status` ENUM('ACTIVE', 'PAUSED', 'COMPLETED', 'CANCELLED') NOT NULL DEFAULT 'ACTIVE',
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  -- Recurring Plan Change Negotiation Fields
  `pending_product_details` TEXT,
  `pending_daily_rate` DECIMAL(10, 2) DEFAULT NULL,
  `plan_change_status` VARCHAR(30) DEFAULT 'NONE', -- 'NONE', 'REQUESTED', 'COUNTER_OFFER', 'APPROVED', 'DECLINED'
  `plan_change_notes` TEXT,
  `plan_change_requested_at` DATETIME DEFAULT NULL,
  -- Billing & Payment Ledger State Fields
  `last_payment_date` DATE DEFAULT NULL,
  `payment_request_status` VARCHAR(30) DEFAULT 'NONE', -- 'NONE', 'REQUESTED', 'PAID_PENDING_CONFIRMATION'
  `payment_requested_amount` DECIMAL(10, 2) DEFAULT 0.00,
  `payment_requested_at` DATETIME DEFAULT NULL,
  PRIMARY KEY (`subscription_id`),
  KEY `idx_sub_request` (`request_id`),
  KEY `idx_sub_resident` (`resident_id`),
  KEY `idx_sub_provider` (`provider_id`),
  KEY `idx_sub_service` (`service_id`),
  CONSTRAINT `fk_sub_request` FOREIGN KEY (`request_id`)
    REFERENCES `ServiceRequest` (`request_id`) ON DELETE SET NULL,
  CONSTRAINT `fk_sub_resident` FOREIGN KEY (`resident_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sub_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sub_service` FOREIGN KEY (`service_id`)
    REFERENCES `Service` (`service_id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 10. ATTENDANCE TABLE
-- Daily delivery log, handshake status, and single-day adjustment requests
-- ====================================================================================
CREATE TABLE `Attendance` (
  `attendance_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `attendance_date` DATE NOT NULL,
  `status` ENUM('PRESENT', 'ABSENT', 'OUT_OF_STATION', 'PENDING') NOT NULL DEFAULT 'PENDING',
  `visit_status` VARCHAR(20) DEFAULT 'SCHEDULED', -- 'SCHEDULED', 'ARRIVED', 'ARRIVAL_APPROVED', 'COMPLETED', 'APPROVED', 'REQUESTED', 'COUNTER_OFFER', 'DECLINED'
  `marked_by` ENUM('PROVIDER', 'RESIDENT', 'SYSTEM', 'NEIGHBOUR') NOT NULL DEFAULT 'SYSTEM',
  `marked_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  `is_skipped` TINYINT(1) DEFAULT 0,
  `quantity` DECIMAL(10, 2) DEFAULT 1.00,
  -- Single-Day Resident Modification Request & Counter-Offer Fields
  `requested_quantity` DECIMAL(10, 2) DEFAULT NULL,
  `requested_is_skipped` TINYINT(1) DEFAULT NULL,
  `requested_notes` VARCHAR(255) DEFAULT NULL,
  `requested_at` DATETIME DEFAULT NULL,
  `notes` VARCHAR(255) DEFAULT NULL,
  `instructions` TEXT,
  `updated_at` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`attendance_id`),
  UNIQUE KEY `uk_sub_date` (`subscription_id`, `attendance_date`),
  KEY `idx_att_subscription` (`subscription_id`),
  CONSTRAINT `fk_att_subscription` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 11. ALTERNATE TABLE
-- Trusted neighbours or peer colleagues assigned during out-of-station periods
-- ====================================================================================
CREATE TABLE `Alternate` (
  `alternate_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `user_role` ENUM('RESIDENT', 'PROVIDER') NOT NULL,
  `name` VARCHAR(100) NOT NULL,
  `phone` VARCHAR(20) NOT NULL,
  `address` VARCHAR(255) DEFAULT NULL,
  `location_note` VARCHAR(100) DEFAULT NULL,
  `alternate_type` ENUM('NEIGHBOUR', 'FAMILY', 'COLLEAGUE', 'BACKUP') NOT NULL DEFAULT 'NEIGHBOUR',
  `status` ENUM('ACTIVE', 'PENDING') NOT NULL DEFAULT 'ACTIVE',
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`alternate_id`),
  KEY `idx_alt_user` (`user_id`),
  CONSTRAINT `fk_alt_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 12. OUT OF STATION TABLE
-- Resident vacations or provider leave records (Pause or Redirect delivery)
-- ====================================================================================
CREATE TABLE `OutOfStation` (
  `oos_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `user_role` ENUM('RESIDENT', 'PROVIDER') NOT NULL,
  `start_date` DATE NOT NULL,
  `end_date` DATE NOT NULL,
  `action` ENUM('PAUSE', 'ALTERNATE') NOT NULL DEFAULT 'PAUSE',
  `alternate_id` INT DEFAULT NULL,
  `alternate_user_id` INT DEFAULT NULL,
  `status` VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`oos_id`),
  KEY `idx_oos_user` (`user_id`),
  KEY `idx_oos_alt` (`alternate_id`),
  CONSTRAINT `fk_oos_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_oos_alt` FOREIGN KEY (`alternate_id`)
    REFERENCES `Alternate` (`alternate_id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 13. PAYMENT TABLE
-- Monthly / periodic settlement records for completed visits
-- ====================================================================================
CREATE TABLE `Payment` (
  `payment_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `billing_month` VARCHAR(7) NOT NULL, -- e.g. '2026-11'
  `present_days` INT NOT NULL DEFAULT 0,
  `daily_rate` DECIMAL(10, 2) NOT NULL DEFAULT 200.00,
  `total_amount` DECIMAL(10, 2) NOT NULL DEFAULT 0.00,
  `status` ENUM('PAID', 'PENDING', 'OVERDUE') NOT NULL DEFAULT 'PENDING',
  `payment_method` ENUM('CASH', 'ONLINE') DEFAULT 'CASH',
  `payment_date` DATE DEFAULT NULL,
  `confirmed_by_provider` TINYINT(1) NOT NULL DEFAULT 0,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`payment_id`),
  UNIQUE KEY `uk_sub_month` (`subscription_id`, `billing_month`),
  KEY `idx_pay_sub` (`subscription_id`),
  CONSTRAINT `fk_pay_sub` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 14. NOTIFICATION TABLE
-- In-app notifications sent to residents & providers for arrivals, payments, etc.
-- ====================================================================================
CREATE TABLE `Notification` (
  `notification_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `title` VARCHAR(100) NOT NULL,
  `message` VARCHAR(500) NOT NULL,
  `type` ENUM('REQUEST', 'VISIT', 'ARRIVAL', 'COMPLETION', 'ALTERNATE', 'OUT_OF_STATION', 'PAYMENT') NOT NULL DEFAULT 'VISIT',
  `is_read` TINYINT(1) NOT NULL DEFAULT 0,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`notification_id`),
  KEY `idx_notif_user` (`user_id`),
  CONSTRAINT `fk_notif_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ====================================================================================
-- 15. RATING TABLE
-- Resident ratings and reviews submitted upon service completion
-- ====================================================================================
CREATE TABLE `Rating` (
  `rating_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `provider_id` INT NOT NULL,
  `resident_user_id` INT NOT NULL,
  `rating` DECIMAL(2, 1) NOT NULL,
  `review` VARCHAR(255) DEFAULT NULL,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`rating_id`),
  KEY `idx_rating_sub` (`subscription_id`),
  KEY `idx_rating_prov` (`provider_id`),
  KEY `idx_rating_user` (`resident_user_id`),
  CONSTRAINT `fk_rating_sub` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_rating_prov` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_rating_user` FOREIGN KEY (`resident_user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

SET FOREIGN_KEY_CHECKS = @OLD_FOREIGN_KEY_CHECKS;
-- ====================================================================================
-- FYP 2 - SMART VISITOR SYSTEM
-- Complete Seed Data Script (All 15 Tables)
-- ====================================================================================

USE `FYP2`;

SET FOREIGN_KEY_CHECKS = 0;

-- Clean existing data
TRUNCATE TABLE `Rating`;
TRUNCATE TABLE `Notification`;
TRUNCATE TABLE `Payment`;
TRUNCATE TABLE `OutOfStation`;
TRUNCATE TABLE `Alternate`;
TRUNCATE TABLE `Attendance`;
TRUNCATE TABLE `Subscription`;
TRUNCATE TABLE `ServiceRequest`;
TRUNCATE TABLE `ProviderPrice`;
TRUNCATE TABLE `Product`;
TRUNCATE TABLE `Shift`;
TRUNCATE TABLE `ServiceProvider`;
TRUNCATE TABLE `Service`;
TRUNCATE TABLE `Address`;
TRUNCATE TABLE `User`;

SET FOREIGN_KEY_CHECKS = 1;

-- ====================================================================================
-- 1. MASTER SERVICES
-- ====================================================================================
INSERT INTO `Service` (`service_id`, `service`) VALUES
(1, 'Milk Delivery'),
(2, 'Garbage Collection'),
(3, 'Newspaper Delivery'),
(4, 'Water Delivery'),
(5, 'Housekeeping & Maid'),
(6, 'Laundry & Dry Cleaning');

-- ====================================================================================
-- 2. MASTER PRODUCTS
-- ====================================================================================
INSERT INTO `Product` (`product_id`, `service_id`, `product_name`, `unit`, `language`) VALUES
-- Milk Products
(1,  1, 'Cow Milk', 'L', NULL),
(24, 1, 'Buffalo Milk', 'L', NULL),
(2,  1, 'Goat Milk', 'L', NULL),
(3,  1, 'Camel Milk', 'L', NULL),
(4,  1, 'Cheese', 'kg', NULL),
(5,  1, 'Butter / Ghee', 'kg', NULL),
(25, 1, 'Yogurt', 'kg', NULL),
-- Garbage Products
(6,  2, 'Garbage Collection', 'month', NULL),
(26, 2, 'Recyclable Waste', 'bag', NULL),
(27, 2, 'Bulk Waste', 'item', NULL),
-- Newspaper Products
(7,  3, 'Dawn', 'copy', 'EN'),
(8,  3, 'The News', 'copy', 'EN'),
(9,  3, 'Jang', 'copy', 'UR'),
(10, 3, 'Express', 'copy', 'UR'),
(11, 3, 'Tribune', 'copy', 'EN'),
(12, 3, 'Geo', 'copy', 'UR');

-- ====================================================================================
-- 3. USERS (Residents & Providers)
-- All accounts use password: Password123 or 12345678
-- ====================================================================================
INSERT INTO `User` (`user_id`, `user_name`, `user_email`, `user_password`, `gender`, `contact_no`, `role`, `alert_radius_meters`, `created_at`) VALUES
-- Primary Residents
(1,  'Ali Demo',         'ali@gmail.com',         '12345678',    'Male',   '+923001234567', 'RESIDENT', 200, NOW()),
(2,  'Anum Demo',        'anum@example.test',     '12345678',    'Female', '+923012345678', 'RESIDENT', 200, NOW()),
(3,  'Usman Tariq',      'usman@gmail.com',       '12345678',    'Male',   '+923023456789', 'RESIDENT', 200, NOW()),
(4,  'Ayesha Khan',      'ayesha@gmail.com',      '12345678',    'Female', '+923034567890', 'RESIDENT', 250, NOW()),
-- Primary Providers
(5,  'Hamza Demo',       'hamza@example.test',    '12345678',    'Male',   '+923125551122', 'PROVIDER', 200, NOW()),
(6,  'Moiz Demo',        'moiz@gmail.com',        '12345678',    'Male',   '+923334447788', 'PROVIDER', 200, NOW()),
(7,  'Tariq Sanitation', 'tariq@gmail.com',       '12345678',    'Male',   '+923219988776', 'PROVIDER', 200, NOW()),
(8,  'Naveed Press',     'naveed@gmail.com',      '12345678',    'Male',   '+923456677889', 'PROVIDER', 200, NOW());

-- ====================================================================================
-- 4. ADDRESSES (Coordinates centered in Chakwal / Punjab)
-- ====================================================================================
INSERT INTO `Address` (`address_id`, `user_id`, `latitude`, `longitude`, `country`, `province`, `city`, `area`, `address_line`, `location_type`) VALUES
(1, 1, 32.93240908, 72.85764602, 'Pakistan', 'Punjab', 'Chakwal', 'Sector B', 'House 402, Block A', 'Home'),
(2, 2, 32.93501200, 72.85903400, 'Pakistan', 'Punjab', 'Chakwal', 'Sector B', 'House 405, Block A', 'Home'),
(3, 3, 32.93120000, 72.85610000, 'Pakistan', 'Punjab', 'Chakwal', 'Sector B', 'House 210, Street 4', 'Home'),
(4, 4, 32.93650000, 72.86010000, 'Pakistan', 'Punjab', 'Chakwal', 'Sector B', 'House 512, Street 9', 'Home'),
(5, 5, 32.92500000, 72.84500000, 'Pakistan', 'Punjab', 'Chakwal', 'Dairy Area', 'Farm Outlet 12, Main Road', 'Shop'),
(6, 6, 32.92700000, 72.84700000, 'Pakistan', 'Punjab', 'Chakwal', 'Commercial Hub', 'Shop 4, Market Complex', 'Office'),
(7, 7, 32.92200000, 72.84200000, 'Pakistan', 'Punjab', 'Chakwal', 'Service Yard', 'Unit 8, Municipal Lane', 'Yard'),
(8, 8, 32.92900000, 72.84900000, 'Pakistan', 'Punjab', 'Chakwal', 'Press Area', 'Stall 15, Station Chowk', 'Kiosk');

-- ====================================================================================
-- 5. SERVICE PROVIDERS
-- ====================================================================================
INSERT INTO `ServiceProvider` (`provider_id`, `user_id`, `service_id`, `service_radius_km`, `rating`) VALUES
(1, 5, 1, 10, 4.9), -- Hamza (Milk Delivery)
(2, 6, 1, 10, 4.8), -- Moiz (Milk Delivery)
(3, 7, 2, 8,  4.7), -- Tariq (Garbage Collection)
(4, 8, 3, 12, 4.9); -- Naveed (Newspaper Delivery)

-- ====================================================================================
-- 6. PROVIDER CUSTOM PRICES (Rate Card)
-- ====================================================================================
INSERT INTO `ProviderPrice` (`provider_id`, `product_id`, `price`) VALUES
-- Hamza's Rates
(1, 1,  150.00), -- Cow Milk: Rs. 150/L
(1, 24, 180.00), -- Buffalo Milk: Rs. 180/L
(1, 2,  220.00), -- Goat Milk: Rs. 220/L
(1, 25, 140.00), -- Yogurt: Rs. 140/kg
-- Moiz's Rates
(2, 1,  155.00),
(2, 24, 185.00),
-- Tariq's Rates
(3, 6,  500.00), -- Monthly Garbage: Rs. 500
-- Naveed's Rates
(4, 7,  35.00),  -- Dawn: Rs. 35/copy
(4, 8,  30.00),  -- The News: Rs. 30/copy
(4, 9,  25.00);  -- Jang: Rs. 25/copy

-- ====================================================================================
-- 7. SHIFTS
-- ====================================================================================
INSERT INTO `Shift` (`shift_id`, `provider_id`, `start_time`, `end_time`, `days`, `label`) VALUES
(1, 1, '06:00:00', '12:00:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', 'Morning Delivery Shift'),
(2, 2, '06:30:00', '11:30:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', 'Morning Milk Route'),
(3, 3, '07:00:00', '13:00:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday', 'Daily Waste Collection'),
(4, 4, '05:30:00', '09:30:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', 'Early Morning Papers');

-- ====================================================================================
-- 8. SERVICE REQUESTS
-- ====================================================================================
INSERT INTO `ServiceRequest` (`request_id`, `resident_id`, `provider_id`, `service_id`, `start_date`, `address_id`, `selected_days`, `from_time`, `to_time`, `status`, `notes`) VALUES
(1, 1, 1, 1, CURRENT_DATE() - INTERVAL 15 DAY, 1, 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', '06:00:00', '08:00:00', 'ACCEPTED', 'Deliver at main door, ring once.'),
(2, 2, 1, 1, CURRENT_DATE() - INTERVAL 12 DAY, 2, 'Monday,Wednesday,Friday', '07:00:00', '09:00:00', 'ACCEPTED', 'Keep in milk cooler box outside.'),
(3, 3, 2, 1, CURRENT_DATE() - INTERVAL 8 DAY,  3, 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', '06:30:00', '08:30:00', 'ACCEPTED', 'Leave outside gate.'),
(4, 1, 4, 3, CURRENT_DATE() - INTERVAL 5 DAY,  1, 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', '06:00:00', '07:30:00', 'ACCEPTED', 'Slide under door.');

-- ====================================================================================
-- 9. ACTIVE SUBSCRIPTIONS
-- ====================================================================================
INSERT INTO `Subscription` (
  `subscription_id`, `request_id`, `resident_id`, `provider_id`, `service_id`, `address_id`,
  `start_date`, `schedule`, `visit_time`, `visit_end_time`, `daily_rate`, `product_details`, `status`
) VALUES
(1, 1, 1, 1, 1, 1, CURRENT_DATE() - INTERVAL 15 DAY, 'Daily', '06:00:00', '08:00:00', 150.00, 'Cow Milk (1L Daily)', 'ACTIVE'),
(2, 2, 2, 1, 1, 2, CURRENT_DATE() - INTERVAL 12 DAY, 'Monday,Wednesday,Friday', '07:00:00', '09:00:00', 180.00, 'Buffalo Milk (1L)', 'ACTIVE'),
(3, 3, 3, 2, 1, 3, CURRENT_DATE() - INTERVAL 8 DAY,  'Daily', '06:30:00', '08:30:00', 155.00, 'Cow Milk (1L Daily)', 'ACTIVE'),
(4, 4, 1, 4, 3, 1, CURRENT_DATE() - INTERVAL 5 DAY,  'Daily', '06:00:00', '07:30:00', 35.00,  'Dawn Newspaper (1 copy)', 'ACTIVE');

-- ====================================================================================
-- 10. ATTENDANCE (History & Today's Schedule)
-- ====================================================================================
INSERT INTO `Attendance` (
  `subscription_id`, `attendance_date`, `status`, `visit_status`, `marked_by`, `quantity`, `instructions`
) VALUES
-- Past 5 Days Attendance for Subscription #1 (Ali)
(1, CURRENT_DATE() - INTERVAL 5 DAY, 'PRESENT', 'APPROVED', 'RESIDENT', 1.00, 'Delivered successfully'),
(1, CURRENT_DATE() - INTERVAL 4 DAY, 'PRESENT', 'APPROVED', 'RESIDENT', 1.00, 'Delivered successfully'),
(1, CURRENT_DATE() - INTERVAL 3 DAY, 'PRESENT', 'APPROVED', 'RESIDENT', 1.00, 'Delivered successfully'),
(1, CURRENT_DATE() - INTERVAL 2 DAY, 'PRESENT', 'APPROVED', 'RESIDENT', 1.00, 'Delivered successfully'),
(1, CURRENT_DATE() - INTERVAL 1 DAY, 'PRESENT', 'APPROVED', 'RESIDENT', 1.00, 'Delivered on time'),
-- Today's Scheduled Delivery for Subscription #1
(1, CURRENT_DATE(), 'PENDING', 'SCHEDULED', 'SYSTEM', 1.00, 'Leave on porch'),
-- Today's Scheduled Delivery for Subscription #3
(3, CURRENT_DATE(), 'PENDING', 'SCHEDULED', 'SYSTEM', 1.00, 'Standard morning delivery');

-- ====================================================================================
-- 11. TRUSTED ALTERNATES / NEIGHBOURS
-- ====================================================================================
INSERT INTO `Alternate` (`alternate_id`, `user_id`, `user_role`, `name`, `phone`, `address`, `location_note`, `alternate_type`, `status`) VALUES
(1, 1, 'RESIDENT', 'Dr. Asif Mehmood', '+923005551234', 'Flat 403, Block A, Chakwal', 'Next door neighbor', 'NEIGHBOUR', 'ACTIVE'),
(2, 1, 'RESIDENT', 'Kamran Khan',     '+923019988776', 'Flat 401, Block A, Chakwal', 'Opposite flat',      'NEIGHBOUR', 'ACTIVE'),
(3, 5, 'PROVIDER', 'Moiz Colleague',   '+923334447788', 'Shop 4, Market Complex',      'Backup Milk Partner', 'COLLEAGUE', 'ACTIVE');

-- ====================================================================================
-- 12. OUT OF STATION (Vacation Records)
-- ====================================================================================
INSERT INTO `OutOfStation` (`oos_id`, `user_id`, `user_role`, `start_date`, `end_date`, `action`, `alternate_id`, `status`) VALUES
(1, 2, 'RESIDENT', CURRENT_DATE() + INTERVAL 2 DAY, CURRENT_DATE() + INTERVAL 7 DAY, 'ALTERNATE', 1, 'ACTIVE');

-- ====================================================================================
-- 13. PAYMENTS & LEDGER
-- ====================================================================================
INSERT INTO `Payment` (
  `payment_id`, `subscription_id`, `billing_month`, `present_days`, `daily_rate`, `total_amount`, `status`, `payment_method`, `confirmed_by_provider`
) VALUES
(1, 1, DATE_FORMAT(CURRENT_DATE() - INTERVAL 1 MONTH, '%Y-%m'), 28, 150.00, 4200.00, 'PAID', 'CASH', 1);

-- ====================================================================================
-- 14. IN-APP NOTIFICATIONS
-- ====================================================================================
INSERT INTO `Notification` (`notification_id`, `user_id`, `title`, `message`, `type`, `is_read`, `created_at`) VALUES
(1, 1, 'Delivery Completed ✓', 'Hamza marked your morning milk delivery as completed.', 'COMPLETION', 0, NOW()),
(2, 5, 'New Agreement Active',  'You are now connected with Ali Demo for daily milk delivery.', 'REQUEST', 1, NOW());

-- ====================================================================================
-- 15. RATINGS & REVIEWS
-- ====================================================================================
INSERT INTO `Rating` (`rating_id`, `subscription_id`, `provider_id`, `resident_user_id`, `rating`, `review`, `created_at`) VALUES
(1, 1, 1, 1, 5.0, 'Always fresh milk delivered on time every morning! Highly recommended.', NOW());
