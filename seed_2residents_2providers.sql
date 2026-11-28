-- ====================================================================================
-- FYP2 Clean Seed Script: EXACTLY 2 Residents & 2 Providers at User's Current Location
-- Both Providers from the SAME service: Milk Delivery (service_id = 1)
-- Location: Latitude 33.65411671, Longitude 73.08904356 (Khushboo Society, Shamsabad)
-- Payments: 100% UNPAID / PENDING (0 Paid records, last_payment_date IS NULL)
-- ====================================================================================

USE `FYP2`;

SET FOREIGN_KEY_CHECKS = 0;
TRUNCATE TABLE `Rating`;
TRUNCATE TABLE `Notification`;
TRUNCATE TABLE `OutOfStation`;
TRUNCATE TABLE `Alternate`;
TRUNCATE TABLE `Payment`;
TRUNCATE TABLE `Attendance`;
TRUNCATE TABLE `Subscription`;
TRUNCATE TABLE `ServiceRequest`;
TRUNCATE TABLE `ProviderPrice`;
TRUNCATE TABLE `Product`;
TRUNCATE TABLE `Shift`;
TRUNCATE TABLE `ServiceProvider`;
TRUNCATE TABLE `Address`;
TRUNCATE TABLE `Service`;
TRUNCATE TABLE `User`;
SET FOREIGN_KEY_CHECKS = 1;

-- ------------------------------------------------------------------------------------
-- 1. MASTER SERVICES (The 3 original services, with Milk Delivery active)
-- ------------------------------------------------------------------------------------
INSERT INTO `Service` (`service_id`, `service`) VALUES
(1, 'Milk Delivery'),
(2, 'Garbage Collector'),
(3, 'Newspaper Boy');

-- ------------------------------------------------------------------------------------
-- 2. PRODUCTS (The 12 Master Products)
-- ------------------------------------------------------------------------------------
INSERT INTO `Product` (`product_id`, `service_id`, `product_name`, `unit`, `language`) VALUES
-- Milk Delivery Products
(1,  1, 'Cow Milk',           'L',     NULL),
(2,  1, 'Goat Milk',          'L',     NULL),
(3,  1, 'Camel Milk',         'L',     NULL),
(4,  1, 'Cheese',             'kg',    NULL),
(5,  1, 'Butter / Ghee',      'kg',    NULL),
-- Garbage Collector
(6,  2, 'Garbage Collection', 'visit', NULL),
-- Newspaper Boy
(7,  3, 'Dawn',               'copy',  'EN'),
(8,  3, 'The News',           'copy',  'EN'),
(9,  3, 'Jang',               'copy',  'UR'),
(10, 3, 'Express',            'copy',  'UR'),
(11, 3, 'Tribune',            'copy',  'EN'),
(12, 3, 'Geo',                'copy',  'UR');

-- ------------------------------------------------------------------------------------
-- 3. USERS: EXACTLY 2 Residents and EXACTLY 2 Providers
-- Passwords: Password123
-- ------------------------------------------------------------------------------------

-- 2 Residents
INSERT INTO `User` (`user_id`, `user_name`, `user_email`, `user_password`, `gender`, `contact_no`, `role`, `user_image`, `alert_radius_meters`, `created_at`) VALUES
(1, 'Ali Jahanzaib', 'jahanzaib.resident@gmail.com', 'Password123', 'Male', '+923001234567', 'RESIDENT', 'https://images.unsplash.com/photo-1535713875002-d1d0cf377fde?w=400&h=400&fit=crop', 200, NOW()),
(2, 'Bilal Ahmed',   'bilal.resident@gmail.com',     'Password123', 'Male', '+923012345678', 'RESIDENT', 'https://images.unsplash.com/photo-1570295999919-56ceb5ecca61?w=400&h=400&fit=crop', 200, NOW());

-- 2 Providers (Both from the SAME service: Milk Delivery)
INSERT INTO `User` (`user_id`, `user_name`, `user_email`, `user_password`, `gender`, `contact_no`, `role`, `user_image`, `alert_radius_meters`, `created_at`) VALUES
(3, 'Muhammad Rashid', 'rashid.milk@gmail.com', 'Password123', 'Male', '+923125551122', 'PROVIDER', 'https://images.unsplash.com/photo-1560250097-0b93528c311a?w=400&h=400&fit=crop', 200, NOW()),
(4, 'Asad Dairy Farm', 'asad.milk@gmail.com',   'Password123', 'Male', '+923112223344', 'PROVIDER', 'https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=400&h=400&fit=crop', 200, NOW());

-- ------------------------------------------------------------------------------------
-- 4. SERVICE PROVIDER RECORDS (Both in Service 1: Milk Delivery)
-- ------------------------------------------------------------------------------------
INSERT INTO `ServiceProvider` (`provider_id`, `user_id`, `service_radius_km`, `service_id`, `rating`) VALUES
(1, 3, 10, 1, 4.8), -- Muhammad Rashid -> Milk Delivery
(2, 4, 10, 1, 4.6); -- Asad Dairy Farm  -> Milk Delivery

-- ------------------------------------------------------------------------------------
-- 5. ADDRESSES: ALL 4 USERS AT USER'S CURRENT LOCATION (Khushboo Society, Shamsabad)
-- Latitude: 33.65411671, Longitude: 73.08904356 (exact coordinates)
-- ------------------------------------------------------------------------------------
INSERT INTO `Address` (`address_id`, `user_id`, `latitude`, `longitude`, `country`, `province`, `city`, `area`, `address_line`, `location_type`, `created_at`) VALUES
-- Resident 1 (Ali Jahanzaib) - Current Home Location
(1, 1, 33.65411671, 73.08904356, 'Pakistan', 'Punjab', 'Rawalpindi', 'Shamsabad', 'House 14, Sector 4, Khushboo Society', 'Home', NOW()),
-- Resident 2 (Bilal Ahmed) - Next Door Neighbor (0.00 km)
(2, 2, 33.65415000, 73.08908000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Shamsabad', 'House 15, Sector 4, Khushboo Society', 'Home', NOW()),
-- Provider 1 (Muhammad Rashid - Milkman) - Local Society Depot (0.01 km)
(3, 3, 33.65418000, 73.08906000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Shamsabad', 'Khushboo Society Milk Depot, Sector 4', 'Shop', NOW()),
-- Provider 2 (Asad Dairy Farm - Milkman) - Local Corner Depot (0.01 km)
(4, 4, 33.65410000, 73.08902000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Shamsabad', 'Fresh Pure Milk Corner, Sector 4',     'Shop', NOW());

-- ------------------------------------------------------------------------------------
-- 6. SHIFTS FOR BOTH MILK PROVIDERS
-- ------------------------------------------------------------------------------------
INSERT INTO `Shift` (`shift_id`, `provider_id`, `start_time`, `end_time`, `days`, `label`) VALUES
(1, 1, '05:30:00', '08:30:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Morning Fresh Milk Round'),
(2, 1, '17:00:00', '19:30:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Evening Milk Delivery'),
(3, 2, '05:00:00', '09:00:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Early Morning Dairy Round'),
(4, 2, '16:30:00', '19:00:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Evening Pure Milk Distribution');

-- ------------------------------------------------------------------------------------
-- 7. PROVIDER PRICES (Products for both Milk Providers)
-- ------------------------------------------------------------------------------------
INSERT INTO `ProviderPrice` (`price_id`, `provider_id`, `product_id`, `price`) VALUES
-- Provider 1 (Muhammad Rashid)
(1, 1, 1,  250.00), -- Cow Milk Rs. 250/L
(2, 1, 2,  280.00), -- Buffalo Milk Rs. 280/L
(3, 1, 3,  350.00), -- Camel Milk Rs. 350/L
(4, 1, 4, 1200.00), -- Cheese Rs. 1200/kg
(5, 1, 5, 1400.00), -- Butter / Ghee Rs. 1400/kg
-- Provider 2 (Asad Dairy Farm)
(6, 2, 1,  240.00), -- Cow Milk Rs. 240/L
(7, 2, 2,  270.00), -- Buffalo Milk Rs. 270/L
(8, 2, 3,  340.00), -- Camel Milk Rs. 340/L
(9, 2, 4, 1150.00), -- Cheese Rs. 1150/kg
(10,2, 5, 1350.00); -- Butter / Ghee Rs. 1350/kg

-- ------------------------------------------------------------------------------------
-- 8. SERVICE REQUESTS
-- ------------------------------------------------------------------------------------
INSERT INTO `ServiceRequest` (`request_id`, `resident_id`, `provider_id`, `service_id`, `start_date`, `address_id`, `selected_days`, `from_time`, `to_time`, `status`, `notes`, `created_at`) VALUES
(1, 1, 1, 1, '2026-11-01', 1, 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', '06:00:00', '08:00:00', 'ACCEPTED', 'Deliver 2L fresh cow milk daily at doorstep.', NOW()),
(2, 2, 2, 1, '2026-11-05', 2, 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', '06:30:00', '08:30:00', 'ACCEPTED', 'Deliver 1.5L buffalo milk daily.', NOW());

-- ------------------------------------------------------------------------------------
-- 9. SUBSCRIPTIONS
-- Resident 1 -> Provider 1 (Milk Delivery)
-- Resident 2 -> Provider 2 (Milk Delivery)
-- Strict Rule: last_payment_date IS NULL (Resident hasn't paid a single penny yet!)
-- ------------------------------------------------------------------------------------
INSERT INTO `Subscription` (`subscription_id`, `request_id`, `resident_id`, `provider_id`, `service_id`, `address_id`, `start_date`, `schedule`, `visit_time`, `visit_end_time`, `daily_rate`, `status`, `product_details`, `last_payment_date`, `payment_request_status`, `payment_requested_amount`, `payment_requested_at`, `created_at`) VALUES
-- Sub 1: Resident 1 + Provider 1 (Muhammad Rashid) -> 5 present days = Rs. 1,250 UNPAID
(1, 1, 1, 1, 1, 1, '2026-11-01', 'Daily', '06:00:00', '08:00:00', 250.00, 'ACTIVE', 'Cow Milk - 2.0L', NULL, 'REQUESTED', 1250.00, NOW(), NOW()),
-- Sub 2: Resident 2 + Provider 2 (Asad Dairy Farm) -> 3 present days = Rs. 720 UNPAID
(2, 2, 2, 2, 1, 2, '2026-11-05', 'Daily', '06:30:00', '08:30:00', 240.00, 'ACTIVE', 'Buffalo Milk - 1.5L', NULL, 'REQUESTED', 720.00, NOW(), NOW());

-- ------------------------------------------------------------------------------------
-- 10. ATTENDANCE & VISITS
-- ------------------------------------------------------------------------------------

-- Sub 1: Milkman Rashid visiting Resident 1 (Ali Jahanzaib)
-- 5 PRESENT days (Nov 10, 11, 12, 15, 16) = 5 * Rs. 250 = Rs. 1,250 total
INSERT INTO `Attendance` (`attendance_id`, `subscription_id`, `attendance_date`, `status`, `marked_by`, `marked_at`, `visit_status`, `is_skipped`, `quantity`, `notes`, `instructions`) VALUES
(1, 1, '2026-11-10', 'PRESENT', 'PROVIDER', '2026-11-10 07:15:00', 'COMPLETED', 0, 2.00, 'Delivered fresh milk', NULL),
(2, 1, '2026-11-11', 'PRESENT', 'PROVIDER', '2026-11-11 07:10:00', 'COMPLETED', 0, 2.00, 'Delivered fresh milk', NULL),
(3, 1, '2026-11-12', 'PRESENT', 'PROVIDER', '2026-11-12 07:20:00', 'COMPLETED', 0, 2.00, 'Delivered fresh milk', NULL),
(4, 1, '2026-11-13', 'PENDING', 'SYSTEM',   NOW(),                 'SCHEDULED', 0, 2.00, NULL, NULL),
(5, 1, '2026-11-14', 'PENDING', 'SYSTEM',   NOW(),                 'SCHEDULED', 0, 2.00, NULL, NULL),
(6, 1, '2026-11-15', 'PRESENT', 'PROVIDER', '2026-11-15 07:05:00', 'COMPLETED', 0, 2.00, 'Delivered fresh milk', NULL),
(7, 1, '2026-11-16', 'PRESENT', 'PROVIDER', '2026-11-16 07:12:00', 'COMPLETED', 0, 2.00, 'Delivered fresh milk', 'Today my keys are below the carpet, please leave inside.'),
(8, 1, '2026-11-17', 'PENDING', 'SYSTEM',   NOW(),                 'SCHEDULED', 0, 2.00, NULL, NULL);

-- Sub 2: Asad Dairy visiting Resident 2 (Bilal Ahmed)
-- 3 PRESENT days (Nov 14, 15, 16) = 3 * Rs. 240 = Rs. 720 total
INSERT INTO `Attendance` (`attendance_id`, `subscription_id`, `attendance_date`, `status`, `marked_by`, `marked_at`, `visit_status`, `is_skipped`, `quantity`, `notes`, `instructions`) VALUES
(9,  2, '2026-11-14', 'PRESENT', 'PROVIDER', '2026-11-14 07:30:00', 'COMPLETED', 0, 1.50, 'Delivered milk', NULL),
(10, 2, '2026-11-15', 'PRESENT', 'PROVIDER', '2026-11-15 07:35:00', 'COMPLETED', 0, 1.50, 'Delivered milk', NULL),
(11, 2, '2026-11-16', 'PRESENT', 'PROVIDER', '2026-11-16 07:40:00', 'COMPLETED', 0, 1.50, 'Delivered milk', 'Left outside door.'),
(12, 2, '2026-11-17', 'PENDING', 'SYSTEM',   NOW(),                 'SCHEDULED', 0, 1.50, NULL, NULL);

-- ------------------------------------------------------------------------------------
-- 11. PAYMENTS: All Payments PENDING (0 Paid Single Penny)
-- ------------------------------------------------------------------------------------
INSERT INTO `Payment` (`payment_id`, `subscription_id`, `billing_month`, `present_days`, `daily_rate`, `total_amount`, `status`, `payment_method`, `payment_date`, `confirmed_by_provider`, `created_at`) VALUES
(1, 1, '2026-11', 5, 250.00, 1250.00, 'PENDING', 'CASH', NULL, 0, NOW()),
(2, 2, '2026-11', 3, 240.00,  720.00, 'PENDING', 'CASH', NULL, 0, NOW());

-- ------------------------------------------------------------------------------------
-- 12. ALTERNATES & OUT OF STATION
-- Resident 1 (Ali Jahanzaib) and Resident 2 (Bilal Ahmed) are next door neighbors!
-- ------------------------------------------------------------------------------------
INSERT INTO `Alternate` (`alternate_id`, `user_id`, `user_role`, `name`, `phone`, `address`, `location_note`, `alternate_type`, `status`, `created_at`) VALUES
(1, 1, 'RESIDENT', 'Bilal Ahmed',   '+923012345678', 'House 15, Sector 4, Khushboo Society', 'Next door neighbor (Right)', 'NEIGHBOUR', 'ACTIVE', NOW()),
(2, 2, 'RESIDENT', 'Ali Jahanzaib', '+923001234567', 'House 14, Sector 4, Khushboo Society', 'Next door neighbor (Left)',  'NEIGHBOUR', 'ACTIVE', NOW()),
(3, 3, 'PROVIDER', 'Asad Dairy',    '+923112223344', 'Khushboo Society Sector 4',            'Backup milk partner',        'COLLEAGUE', 'ACTIVE', NOW());

INSERT INTO `OutOfStation` (`oos_id`, `user_id`, `user_role`, `start_date`, `end_date`, `action`, `alternate_id`, `status`, `created_at`) VALUES
(1, 1, 'RESIDENT', '2026-11-25', '2026-11-30', 'ALTERNATE', 1, 'ACTIVE', NOW());

-- ------------------------------------------------------------------------------------
-- 13. RATINGS
-- ------------------------------------------------------------------------------------
INSERT INTO `Rating` (`rating_id`, `subscription_id`, `provider_id`, `resident_user_id`, `rating`, `review`, `created_at`) VALUES
(1, 1, 1, 1, 4.8, 'Very punctual milk delivery, high quality fresh milk.', NOW()),
(2, 2, 2, 2, 4.6, 'Always delivers fresh milk on time.', NOW());

-- ------------------------------------------------------------------------------------
-- 14. NOTIFICATIONS
-- ------------------------------------------------------------------------------------
INSERT INTO `Notification` (`notification_id`, `user_id`, `title`, `message`, `type`, `is_read`, `created_at`) VALUES
(1, 1, 'Welcome to SmartEntry', 'Your resident profile is active at your current location.', 'VISIT', 1, NOW()),
(2, 1, 'Payment Requested: Rs. 1,250', 'Muhammad Rashid (Milk Delivery) has requested payment for 5 completed service days.', 'PAYMENT', 0, NOW()),
(3, 3, 'Welcome Muhammad Rashid', 'You have active morning milk delivery shifts in your neighborhood.', 'VISIT', 0, NOW());

