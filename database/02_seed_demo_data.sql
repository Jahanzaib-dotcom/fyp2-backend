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
