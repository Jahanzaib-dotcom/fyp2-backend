-- Schema and synthetic data for a new local demo database.
-- CREATE DATABASE intentionally fails if FYP2_DEMO already exists.
CREATE DATABASE FYP2_DEMO CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
USE FYP2_DEMO;

CREATE TABLE `User` (
  `user_id` int NOT NULL AUTO_INCREMENT,
  `user_name` varchar(100) NOT NULL,
  `user_email` varchar(150) NOT NULL,
  `user_password` varchar(255) NOT NULL,
  `gender` varchar(10) DEFAULT NULL,
  `contact_no` varchar(20) DEFAULT NULL,
  `role` enum('RESIDENT','PROVIDER') NOT NULL,
  `user_image` varchar(255) DEFAULT NULL,
  `created_at` datetime DEFAULT CURRENT_TIMESTAMP,
  `alert_radius_meters` int DEFAULT '200',
  PRIMARY KEY (`user_id`),
  UNIQUE KEY `user_email` (`user_email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `Service` (
  `service_id` int NOT NULL AUTO_INCREMENT,
  `service` varchar(100) NOT NULL,
  PRIMARY KEY (`service_id`),
  UNIQUE KEY `service` (`service`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `Address` (
  `address_id` int NOT NULL AUTO_INCREMENT,
  `user_id` int NOT NULL,
  `latitude` decimal(10,8) NOT NULL,
  `longitude` decimal(11,8) NOT NULL,
  `country` varchar(100) DEFAULT NULL,
  `province` varchar(100) DEFAULT NULL,
  `city` varchar(100) DEFAULT NULL,
  `area` varchar(100) DEFAULT NULL,
  `address_line` varchar(255) DEFAULT NULL,
  `location_type` varchar(50) DEFAULT NULL,
  `created_at` datetime DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`address_id`),
  KEY `user_id` (`user_id`),
  CONSTRAINT `address_ibfk_1` FOREIGN KEY (`user_id`) REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `ServiceProvider` (
  `provider_id` int NOT NULL AUTO_INCREMENT,
  `user_id` int NOT NULL,
  `service_radius_km` int NOT NULL,
  `service_id` int NOT NULL,
  `rating` decimal(2,1) NOT NULL DEFAULT '4.8',
  PRIMARY KEY (`provider_id`),
  UNIQUE KEY `user_id` (`user_id`),
  KEY `fk_service_provider_service` (`service_id`),
  CONSTRAINT `fk_service_provider_service` FOREIGN KEY (`service_id`) REFERENCES `Service` (`service_id`) ON DELETE RESTRICT,
  CONSTRAINT `serviceprovider_ibfk_1` FOREIGN KEY (`user_id`) REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `Shift` (
  `shift_id` int NOT NULL AUTO_INCREMENT,
  `provider_id` int NOT NULL,
  `start_time` time NOT NULL,
  `end_time` time NOT NULL,
  `days` varchar(100) NOT NULL,
  `label` varchar(100) DEFAULT NULL,
  `day` varchar(100) GENERATED ALWAYS AS (`days`) VIRTUAL,
  PRIMARY KEY (`shift_id`),
  KEY `provider_id` (`provider_id`),
  CONSTRAINT `shift_ibfk_1` FOREIGN KEY (`provider_id`) REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `Product` (
  `product_id` int NOT NULL AUTO_INCREMENT,
  `service_id` int NOT NULL,
  `product_name` varchar(100) NOT NULL,
  `unit` varchar(20) NOT NULL,
  `language` varchar(10) DEFAULT NULL,
  `is_active` tinyint(1) NOT NULL DEFAULT '1',
  PRIMARY KEY (`product_id`),
  KEY `fk_product_service` (`service_id`),
  CONSTRAINT `fk_product_service` FOREIGN KEY (`service_id`) REFERENCES `Service` (`service_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `ProviderPrice` (
  `price_id` int NOT NULL AUTO_INCREMENT,
  `provider_id` int NOT NULL,
  `product_id` int NOT NULL,
  `price` decimal(10,2) NOT NULL,
  PRIMARY KEY (`price_id`),
  UNIQUE KEY `uk_provider_product` (`provider_id`,`product_id`),
  KEY `fk_price_product` (`product_id`),
  CONSTRAINT `fk_price_product` FOREIGN KEY (`product_id`) REFERENCES `Product` (`product_id`) ON DELETE RESTRICT,
  CONSTRAINT `fk_price_provider` FOREIGN KEY (`provider_id`) REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `ServiceRequest` (
  `request_id` int NOT NULL AUTO_INCREMENT,
  `resident_id` int NOT NULL,
  `provider_id` int NOT NULL,
  `service_id` int NOT NULL,
  `start_date` date NOT NULL,
  `address_id` int DEFAULT NULL,
  `selected_days` varchar(255) NOT NULL,
  `from_time` time NOT NULL,
  `to_time` time NOT NULL,
  `status` varchar(50) DEFAULT 'PENDING',
  `notes` varchar(500) DEFAULT NULL,
  `created_at` datetime DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`request_id`),
  KEY `resident_id` (`resident_id`),
  KEY `provider_id` (`provider_id`),
  KEY `service_id` (`service_id`),
  CONSTRAINT `servicerequest_ibfk_1` FOREIGN KEY (`resident_id`) REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `servicerequest_ibfk_2` FOREIGN KEY (`provider_id`) REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `servicerequest_ibfk_3` FOREIGN KEY (`service_id`) REFERENCES `Service` (`service_id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `Subscription` (
  `subscription_id` int NOT NULL AUTO_INCREMENT,
  `request_id` int DEFAULT NULL,
  `resident_id` int NOT NULL,
  `provider_id` int NOT NULL,
  `service_id` int NOT NULL,
  `address_id` int DEFAULT NULL,
  `start_date` date NOT NULL,
  `schedule` varchar(100) NOT NULL DEFAULT 'Daily',
  `visit_time` varchar(20) NOT NULL DEFAULT '07:00 AM',
  `visit_end_time` varchar(20) NOT NULL DEFAULT '08:00 AM',
  `daily_rate` decimal(10,2) NOT NULL DEFAULT '200.00',
  `status` enum('ACTIVE','PAUSED','COMPLETED','CANCELLED') NOT NULL DEFAULT 'ACTIVE',
  `created_at` datetime DEFAULT CURRENT_TIMESTAMP,
  `product_details` text,
  `pending_product_details` text,
  `pending_daily_rate` decimal(10,2) DEFAULT NULL,
  `plan_change_status` varchar(30) DEFAULT 'NONE',
  `plan_change_notes` text,
  `plan_change_requested_at` datetime DEFAULT NULL,
  `last_payment_date` date DEFAULT NULL,
  `payment_request_status` varchar(30) DEFAULT 'NONE',
  `payment_requested_amount` decimal(10,2) DEFAULT '0.00',
  `payment_requested_at` datetime DEFAULT NULL,
  PRIMARY KEY (`subscription_id`),
  KEY `fk_sub_request` (`request_id`),
  KEY `fk_sub_resident` (`resident_id`),
  KEY `fk_sub_provider` (`provider_id`),
  KEY `fk_sub_service` (`service_id`),
  CONSTRAINT `fk_sub_provider` FOREIGN KEY (`provider_id`) REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sub_request` FOREIGN KEY (`request_id`) REFERENCES `ServiceRequest` (`request_id`) ON DELETE SET NULL,
  CONSTRAINT `fk_sub_resident` FOREIGN KEY (`resident_id`) REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sub_service` FOREIGN KEY (`service_id`) REFERENCES `Service` (`service_id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `Attendance` (
  `attendance_id` int NOT NULL AUTO_INCREMENT,
  `subscription_id` int NOT NULL,
  `attendance_date` date NOT NULL,
  `status` enum('PRESENT','ABSENT','OUT_OF_STATION','PENDING') NOT NULL DEFAULT 'PENDING',
  `marked_by` enum('PROVIDER','RESIDENT','SYSTEM','NEIGHBOUR') NOT NULL DEFAULT 'SYSTEM',
  `marked_at` datetime DEFAULT CURRENT_TIMESTAMP,
  `visit_status` varchar(20) DEFAULT 'SCHEDULED',
  `is_skipped` tinyint(1) DEFAULT '0',
  `quantity` decimal(10,2) DEFAULT '1.00',
  `requested_quantity` decimal(10,2) DEFAULT NULL,
  `requested_is_skipped` tinyint(1) DEFAULT NULL,
  `requested_notes` varchar(255) DEFAULT NULL,
  `requested_at` datetime DEFAULT NULL,
  `notes` varchar(255) DEFAULT NULL,
  `updated_at` datetime DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  `instructions` text,
  PRIMARY KEY (`attendance_id`),
  UNIQUE KEY `uk_sub_date` (`subscription_id`,`attendance_date`),
  CONSTRAINT `fk_att_subscription` FOREIGN KEY (`subscription_id`) REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `Alternate` (
  `alternate_id` int NOT NULL AUTO_INCREMENT,
  `user_id` int NOT NULL,
  `user_role` enum('RESIDENT','PROVIDER') NOT NULL,
  `name` varchar(100) NOT NULL,
  `phone` varchar(20) NOT NULL,
  `address` varchar(255) DEFAULT NULL,
  `location_note` varchar(100) DEFAULT NULL,
  `alternate_type` enum('NEIGHBOUR','FAMILY','COLLEAGUE','BACKUP') NOT NULL DEFAULT 'NEIGHBOUR',
  `status` enum('ACTIVE','PENDING') NOT NULL DEFAULT 'ACTIVE',
  `created_at` datetime DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`alternate_id`),
  KEY `fk_alt_user` (`user_id`),
  CONSTRAINT `fk_alt_user` FOREIGN KEY (`user_id`) REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `OutOfStation` (
  `oos_id` int NOT NULL AUTO_INCREMENT,
  `user_id` int NOT NULL,
  `user_role` enum('RESIDENT','PROVIDER') NOT NULL,
  `start_date` date NOT NULL,
  `end_date` date NOT NULL,
  `action` enum('PAUSE','ALTERNATE') NOT NULL DEFAULT 'PAUSE',
  `alternate_id` int DEFAULT NULL,
  `alternate_user_id` int DEFAULT NULL,
  `status` varchar(20) NOT NULL DEFAULT 'ACTIVE',
  `created_at` datetime DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`oos_id`),
  KEY `fk_oos_user` (`user_id`),
  KEY `fk_oos_alt` (`alternate_id`),
  CONSTRAINT `fk_oos_alt` FOREIGN KEY (`alternate_id`) REFERENCES `Alternate` (`alternate_id`) ON DELETE SET NULL,
  CONSTRAINT `fk_oos_user` FOREIGN KEY (`user_id`) REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `Payment` (
  `payment_id` int NOT NULL AUTO_INCREMENT,
  `subscription_id` int NOT NULL,
  `billing_month` varchar(7) NOT NULL,
  `present_days` int NOT NULL DEFAULT '0',
  `daily_rate` decimal(10,2) NOT NULL DEFAULT '200.00',
  `total_amount` decimal(10,2) NOT NULL DEFAULT '0.00',
  `status` enum('PAID','PENDING','OVERDUE') NOT NULL DEFAULT 'PENDING',
  `payment_method` enum('CASH','ONLINE') DEFAULT 'CASH',
  `payment_date` date DEFAULT NULL,
  `confirmed_by_provider` tinyint(1) NOT NULL DEFAULT '0',
  `created_at` datetime DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`payment_id`),
  UNIQUE KEY `uk_sub_month` (`subscription_id`,`billing_month`),
  KEY `fk_pay_sub` (`subscription_id`),
  CONSTRAINT `fk_pay_sub` FOREIGN KEY (`subscription_id`) REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `Notification` (
  `notification_id` int NOT NULL AUTO_INCREMENT,
  `user_id` int NOT NULL,
  `title` varchar(100) NOT NULL,
  `message` varchar(500) NOT NULL,
  `type` enum('REQUEST','VISIT','ARRIVAL','COMPLETION','ALTERNATE','OUT_OF_STATION','PAYMENT') NOT NULL DEFAULT 'VISIT',
  `is_read` tinyint(1) NOT NULL DEFAULT '0',
  `created_at` datetime DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`notification_id`),
  KEY `fk_notif_user` (`user_id`),
  CONSTRAINT `fk_notif_user` FOREIGN KEY (`user_id`) REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE `Rating` (
  `rating_id` int NOT NULL AUTO_INCREMENT,
  `subscription_id` int NOT NULL,
  `provider_id` int NOT NULL,
  `resident_user_id` int NOT NULL,
  `rating` decimal(2,1) NOT NULL,
  `review` varchar(255) DEFAULT NULL,
  `created_at` datetime DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`rating_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

INSERT INTO Service (service_id, service) VALUES
  (1, 'Milk Delivery'), (2, 'Garbage Collection'), (3, 'Newspaper Delivery');

INSERT INTO Product (product_id, service_id, product_name, unit, language) VALUES
  (1, 1, 'Cow Milk', 'L', NULL), (24, 1, 'Buffalo Milk', 'L', NULL),
  (2, 1, 'Goat Milk', 'L', NULL), (3, 1, 'Camel Milk', 'L', NULL),
  (4, 1, 'Cheese', 'kg', NULL), (5, 1, 'Butter / Ghee', 'kg', NULL),
  (25, 1, 'Yogurt', 'kg', NULL), (6, 2, 'Garbage Collection', 'month', NULL),
  (26, 2, 'Recyclable Waste', 'bag', NULL), (27, 2, 'Bulk Waste', 'item', NULL),
  (7, 3, 'Dawn', 'copy', 'EN'), (8, 3, 'The News', 'copy', 'EN'),
  (9, 3, 'Jang', 'copy', 'UR'), (10, 3, 'Express', 'copy', 'UR'),
  (11, 3, 'Tribune', 'copy', 'EN'), (12, 3, 'Geo', 'copy', 'UR');

-- The shortcuts use the Ali and Moiz demo accounts. All four accounts are synthetic.
INSERT INTO `User` (user_id, user_name, user_email, user_password, role, gender) VALUES
  (1, 'Ali Demo', 'ali@gmail.com', '12345678', 'RESIDENT', 'Male'),
  (2, 'Anum Demo', 'anum@example.test', '12345678', 'RESIDENT', 'Female'),
  (3, 'Hamza Demo', 'hamza@example.test', '12345678', 'PROVIDER', 'Male'),
  (4, 'Moiz Demo', 'moiz@gmail.com', '12345678', 'PROVIDER', 'Male');

INSERT INTO Address (address_id, user_id, latitude, longitude, country, province, city, area, address_line, location_type) VALUES
  (1, 1, 32.9324, 72.8576, 'Pakistan', 'Punjab', 'Chakwal', 'Demo Block', 'Demo House A', 'Home'),
  (2, 2, 32.9350, 72.8590, 'Pakistan', 'Punjab', 'Chakwal', 'Demo Block', 'Demo House B', 'Home'),
  (3, 3, 32.9340, 72.8580, 'Pakistan', 'Punjab', 'Chakwal', 'Demo Block', 'Demo House C', 'Home'),
  (4, 4, 32.9300, 72.8560, 'Pakistan', 'Punjab', 'Chakwal', 'Demo Block', 'Demo House D', 'Home');

INSERT INTO ServiceProvider (provider_id, user_id, service_radius_km, service_id, rating) VALUES
  (1, 3, 10, 1, 4.8), (2, 4, 10, 1, 4.7);

INSERT INTO ProviderPrice (provider_id, product_id, price) VALUES
  (1, 1, 150), (1, 24, 180), (2, 1, 155), (2, 24, 185);

INSERT INTO Shift (provider_id, start_time, end_time, days, label) VALUES
  (1, '06:00:00', '12:00:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', 'Morning Delivery'),
  (2, '06:00:00', '12:00:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', 'Morning Delivery');

INSERT INTO Subscription
  (subscription_id, resident_id, provider_id, service_id, address_id, start_date, schedule, visit_time, visit_end_time, daily_rate, product_details)
VALUES
  (1, 1, 1, 1, 1, CURRENT_DATE() - INTERVAL 10 DAY, 'Daily', '06:00:00', '09:00:00', 150, 'Cow Milk (1L)'),
  (2, 2, 1, 1, 2, CURRENT_DATE() - INTERVAL 10 DAY, 'Monday,Wednesday,Friday', '08:00:00', '10:00:00', 180, 'Buffalo Milk (1L)'),
  (3, 2, 2, 1, 2, CURRENT_DATE() - INTERVAL 10 DAY, 'Daily', '07:00:00', '09:00:00', 155, 'Cow Milk (1L)');

INSERT INTO Attendance (subscription_id, attendance_date, status, marked_by, visit_status, quantity) VALUES
  (1, CURRENT_DATE() - INTERVAL 1 DAY, 'PRESENT', 'RESIDENT', 'APPROVED', 1),
  (3, CURRENT_DATE() - INTERVAL 1 DAY, 'PRESENT', 'RESIDENT', 'APPROVED', 1);
