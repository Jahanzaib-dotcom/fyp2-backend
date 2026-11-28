-- ====================================================================================
-- FYP2 Clean Seed Script: Exactly 10 Residents & 9 Providers with Full Clean Ecosystem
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
-- 1. MASTER SERVICES (9 Services)
-- ------------------------------------------------------------------------------------
INSERT INTO `Service` (`service_id`, `service`) VALUES
(1, 'Milk Delivery'),
(2, 'Garbage Collection'),
(3, 'Newspaper Delivery'),
(4, 'Water Delivery'),
(5, 'Housekeeping & Maid'),
(6, 'Laundry & Dry Cleaning'),
(7, 'Car Wash & Detailing'),
(8, 'Security Guard'),
(9, 'Gardening & Lawn Care');

-- ------------------------------------------------------------------------------------
-- 2. USERS: Exactly 10 Residents (IDs 1-10) and Exactly 9 Providers (IDs 11-19)
-- Passwords: Password123 for all accounts
-- ------------------------------------------------------------------------------------

-- 10 RESIDENTS
INSERT INTO `User` (`user_id`, `user_name`, `user_email`, `user_password`, `gender`, `contact_no`, `role`, `user_image`, `alert_radius_meters`, `created_at`) VALUES
(1,  'Ali Jahanzaib',  'jahanzaib.resident@gmail.com', 'Password123', 'Male',   '+923001234567', 'RESIDENT', 'https://images.unsplash.com/photo-1535713875002-d1d0cf377fde?w=400&h=400&fit=crop', 200, NOW()),
(2,  'Bilal Ahmed',    'bilal.resident@gmail.com',     'Password123', 'Male',   '+923012345678', 'RESIDENT', 'https://images.unsplash.com/photo-1570295999919-56ceb5ecca61?w=400&h=400&fit=crop', 200, NOW()),
(3,  'Usman Tariq',    'usman.resident@gmail.com',     'Password123', 'Male',   '+923023456789', 'RESIDENT', 'https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?w=400&h=400&fit=crop', 200, NOW()),
(4,  'Ayesha Khan',    'ayesha.resident@gmail.com',    'Password123', 'Female', '+923034567890', 'RESIDENT', 'https://images.unsplash.com/photo-1494790108377-be9c29b29330?w=400&h=400&fit=crop', 250, NOW()),
(5,  'Zainab Bibi',    'zainab.resident@gmail.com',    'Password123', 'Female', '+923045678901', 'RESIDENT', 'https://images.unsplash.com/photo-1438761681033-6461ffad8d80?w=400&h=400&fit=crop', 200, NOW()),
(6,  'Omer Farooq',    'omer.resident@gmail.com',      'Password123', 'Male',   '+923056789012', 'RESIDENT', 'https://images.unsplash.com/photo-1500648767791-00dcc994a43e?w=400&h=400&fit=crop', 200, NOW()),
(7,  'Fatima Zahra',   'fatima.resident@gmail.com',    'Password123', 'Female', '+923067890123', 'RESIDENT', 'https://images.unsplash.com/photo-1544005313-94ddf0286df2?w=400&h=400&fit=crop', 200, NOW()),
(8,  'Hassan Raza',    'hassan.resident@gmail.com',    'Password123', 'Male',   '+923078901234', 'RESIDENT', 'https://images.unsplash.com/photo-1522075469751-3a6694fb2f61?w=400&h=400&fit=crop', 200, NOW()),
(9,  'Mariam Siddiqui','mariam.resident@gmail.com',    'Password123', 'Female', '+923089012345', 'RESIDENT', 'https://images.unsplash.com/photo-1517841905240-472988babdf9?w=400&h=400&fit=crop', 200, NOW()),
(10, 'Saad Malik',     'saad.resident@gmail.com',      'Password123', 'Male',   '+923090123456', 'RESIDENT', 'https://images.unsplash.com/photo-1519085360753-af0119f7cbe7?w=400&h=400&fit=crop', 200, NOW());

-- 9 PROVIDERS
INSERT INTO `User` (`user_id`, `user_name`, `user_email`, `user_password`, `gender`, `contact_no`, `role`, `user_image`, `alert_radius_meters`, `created_at`) VALUES
(11, 'Muhammad Rashid', 'rashid.milk@gmail.com',    'Password123', 'Male',   '+923125551122', 'PROVIDER', 'https://images.unsplash.com/photo-1560250097-0b93528c311a?w=400&h=400&fit=crop', 200, NOW()),
(12, 'Tariq Mehmood',   'tariq.garbage@gmail.com',  'Password123', 'Male',   '+923334447788', 'PROVIDER', 'https://images.unsplash.com/photo-1506794778202-cad84cf45f1d?w=400&h=400&fit=crop', 200, NOW()),
(13, 'Hamza Naveed',    'hamza.news@gmail.com',     'Password123', 'Male',   '+923456669900', 'PROVIDER', 'https://images.unsplash.com/photo-1472099645785-5658abf4ff4e?w=400&h=400&fit=crop', 200, NOW()),
(14, 'Asad Ullah',      'asad.water@gmail.com',     'Password123', 'Male',   '+923112223344', 'PROVIDER', 'https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=400&h=400&fit=crop', 200, NOW()),
(15, 'Parveen Akhtar',  'parveen.maid@gmail.com',   'Password123', 'Female', '+923223334455', 'PROVIDER', 'https://images.unsplash.com/photo-1580489944761-15a19d654956?w=400&h=400&fit=crop', 200, NOW()),
(16, 'Imran Qureshi',   'imran.laundry@gmail.com',  'Password123', 'Male',   '+923445556677', 'PROVIDER', 'https://images.unsplash.com/photo-1519085360753-af0119f7cbe7?w=400&h=400&fit=crop', 200, NOW()),
(17, 'Waqas Ali',       'waqas.carwash@gmail.com',  'Password123', 'Male',   '+923007778899', 'PROVIDER', 'https://images.unsplash.com/photo-1501196354995-cbb51c65aaea?w=400&h=400&fit=crop', 200, NOW()),
(18, 'Gulzar Ahmed',    'gulzar.security@gmail.com','Password123', 'Male',   '+923331112233', 'PROVIDER', 'https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?w=400&h=400&fit=crop', 200, NOW()),
(19, 'Bashir Khan',     'bashir.gardener@gmail.com','Password123', 'Male',   '+923214445566', 'PROVIDER', 'https://images.unsplash.com/photo-1522075469751-3a6694fb2f61?w=400&h=400&fit=crop', 200, NOW());

-- ------------------------------------------------------------------------------------
-- 3. ADDRESSES (Rawalpindi / Islamabad Society Cluster)
-- ------------------------------------------------------------------------------------

-- Residents' Addresses (IDs 1-10)
INSERT INTO `Address` (`address_id`, `user_id`, `latitude`, `longitude`, `country`, `province`, `city`, `area`, `address_line`, `location_type`, `created_at`) VALUES
(1,  1,  33.65411671, 73.08904356, 'Pakistan', 'Punjab', 'Rawalpindi', 'Shamsabad',       'House 14, Sector 4, Khushboo Society', 'Home', NOW()),
(2,  2,  33.65520000, 73.08810000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Shamsabad',       'House 22, Sector 3, Khushboo Society', 'Home', NOW()),
(3,  3,  33.65350000, 73.09020000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Satellite Town',  'House 5, Street 8, Block C',           'Home', NOW()),
(4,  4,  33.65600000, 73.08750000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Commercial Mkt',  'Flat 301, Al-Noor Heights',            'Apartment', NOW()),
(5,  5,  33.65280000, 73.09150000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Satellite Town',  'House 48, Block C, Main Road',         'Home', NOW()),
(6,  6,  33.65710000, 73.08620000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Dhok Kala Khan',  'House 12, Street 2, Gulistan Colony',  'Home', NOW()),
(7,  7,  33.65190000, 73.09310000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Shamsabad',       'House 89, Sector 2, Shamsabad',        'Home', NOW()),
(8,  8,  33.65820000, 73.08500000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Murree Road',     'Flat 104, Executive Residency',        'Apartment', NOW()),
(9,  9,  33.65050000, 73.09400000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Satellite Town',  'House 61, Block D, Near Park',         'Home', NOW()),
(10, 10, 33.65900000, 73.08400000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Shamsabad',       'House 34, Street 9, Near Market',      'Home', NOW());

-- Providers' Addresses (IDs 11-19)
INSERT INTO `Address` (`address_id`, `user_id`, `latitude`, `longitude`, `country`, `province`, `city`, `area`, `address_line`, `location_type`, `created_at`) VALUES
(11, 11, 33.65720000, 73.08650000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Satellite Town',  'Dairy Farm # 4, Satellite Town',        'Shop', NOW()),
(12, 12, 33.65150000, 73.09200000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Dhok Kala Khan',  'Sanitary Office, Dhok Kala Khan',       'Office', NOW()),
(13, 13, 33.64950000, 73.08450000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Murree Road',     'Media Distribution Hub, Murree Road',   'Distribution Hub', NOW()),
(14, 14, 33.65800000, 73.08950000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Shamsabad',       'Aqua Pure Filtration Depot, Shamsabad', 'Warehouse', NOW()),
(15, 15, 33.65200000, 73.08700000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Satellite Town',  'Housekeeping Center, Satellite Town',   'Agency', NOW()),
(16, 16, 33.65650000, 73.08550000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Commercial Mkt',  'Crystal Dry Cleaners, Commercial Market','Shop', NOW()),
(17, 17, 33.65450000, 73.09100000, 'Pakistan', 'Punjab', 'Rawalpindi', '6th Road',        'Express Doorstep Car Wash, 6th Road',   'Workshop', NOW()),
(18, 18, 33.65300000, 73.08850000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Shamsabad',       'Falcon Guard Security Post, Main Gate', 'Security Post', NOW()),
(19, 19, 33.65580000, 73.09300000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Shamsabad Park',  'Green Flora Nursery, Park Road',        'Nursery', NOW());

-- ------------------------------------------------------------------------------------
-- 4. SERVICE PROVIDER RECORDS (9 Providers)
-- ------------------------------------------------------------------------------------
INSERT INTO `ServiceProvider` (`provider_id`, `user_id`, `service_radius_km`, `service_id`, `rating`) VALUES
(1, 11, 10, 1, 4.8), -- Muhammad Rashid -> Milk Delivery
(2, 12,  8, 2, 4.5), -- Tariq Mehmood   -> Garbage Collection
(3, 13, 12, 3, 4.7), -- Hamza Naveed    -> Newspaper Delivery
(4, 14, 15, 4, 4.6), -- Asad Ullah      -> Water Delivery
(5, 15,  6, 5, 4.9), -- Parveen Akhtar  -> Housekeeping & Maid
(6, 16, 10, 6, 4.4), -- Imran Qureshi   -> Laundry & Dry Cleaning
(7, 17,  8, 7, 4.7), -- Waqas Ali       -> Car Wash & Detailing
(8, 18,  5, 8, 4.9), -- Gulzar Ahmed    -> Security Guard
(9, 19, 10, 9, 4.6); -- Bashir Khan     -> Gardening & Lawn Care

-- ------------------------------------------------------------------------------------
-- 5. SHIFTS FOR ALL 9 PROVIDERS
-- ------------------------------------------------------------------------------------
INSERT INTO `Shift` (`shift_id`, `provider_id`, `start_time`, `end_time`, `days`, `label`) VALUES
(1,  1, '05:30:00', '08:00:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Morning Milk Delivery'),
(2,  1, '17:00:00', '19:30:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Evening Milk Delivery'),
(3,  2, '08:30:00', '11:30:00', 'Mon,Tue,Wed,Thu,Fri,Sat',     'Morning Waste Collection'),
(4,  3, '06:00:00', '09:00:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Dawn Newspaper Round'),
(5,  4, '09:00:00', '14:00:00', 'Mon,Wed,Fri',                 'Water Tanker & Bottle Refill'),
(6,  5, '09:00:00', '13:00:00', 'Mon,Tue,Wed,Thu,Fri',         'Morning House Cleaning'),
(7,  6, '14:00:00', '18:00:00', 'Tue,Thu,Sat',                 'Afternoon Laundry Pickup/Drop'),
(8,  7, '10:00:00', '16:00:00', 'Fri,Sat,Sun',                 'Doorstep Car Wash Service'),
(9,  8, '20:00:00', '06:00:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Night Security Patrol'),
(10, 9, '07:00:00', '11:00:00', 'Mon,Wed,Sat',                 'Morning Lawn Maintenance');

-- ------------------------------------------------------------------------------------
-- 6. PRODUCT CATALOG & PROVIDER PRICING
-- ------------------------------------------------------------------------------------
INSERT INTO `Product` (`product_id`, `service_id`, `product_name`, `unit`, `language`) VALUES
(1,  1, 'Cow Milk',                'L',     NULL),
(2,  1, 'Buffalo Milk',            'L',     NULL),
(3,  1, 'Cheese',                  'kg',    NULL),
(4,  1, 'Butter / Desi Ghee',      'kg',    NULL),
(5,  2, 'Daily Waste Bag',         'visit', NULL),
(6,  2, 'Recyclables Bin',         'visit', NULL),
(7,  3, 'Dawn',                    'copy',  'EN'),
(8,  3, 'The News',                'copy',  'EN'),
(9,  3, 'Jang',                    'copy',  'UR'),
(10, 3, 'Express',                 'copy',  'UR'),
(11, 4, '19L Mineral Water Bottle','bottle',NULL),
(12, 4, 'Water Tanker (1000 Gal)', 'tanker',NULL),
(13, 5, 'Daily House Mopping',     'visit', NULL),
(14, 5, 'Deep Kitchen Cleaning',   'visit', NULL),
(15, 6, 'Wash & Iron (per cloth)', 'piece', NULL),
(16, 6, 'Suit Dry Clean',          'piece', NULL),
(17, 7, 'Sedan Exterior Foam Wash','visit', NULL),
(18, 7, 'SUV Full Detailing',      'visit', NULL),
(19, 8, 'Night Guard Security',    'shift', NULL),
(20, 9, 'Lawn Mowing & Edging',    'visit', NULL);

-- Provider Prices
INSERT INTO `ProviderPrice` (`price_id`, `provider_id`, `product_id`, `price`) VALUES
(1,  1, 1,  250.00), -- Cow Milk Rs. 250/L
(2,  1, 2,  280.00), -- Buffalo Milk Rs. 280/L
(3,  1, 3,  1200.00),-- Cheese Rs. 1200/kg
(4,  2, 5,  200.00), -- Waste collection Rs. 200/visit
(5,  3, 7,  45.00),  -- Dawn Rs. 45/copy
(6,  3, 9,  35.00),  -- Jang Rs. 35/copy
(7,  4, 11, 180.00), -- 19L bottle Rs. 180
(8,  5, 13, 350.00), -- Maid mopping Rs. 350/visit
(9,  6, 15, 60.00),  -- Laundry per piece Rs. 60
(10, 7, 17, 500.00), -- Car wash Rs. 500
(11, 8, 19, 800.00), -- Security guard Rs. 800/shift
(12, 9, 20, 400.00); -- Gardening Rs. 400/visit

-- ------------------------------------------------------------------------------------
-- 7. SERVICE REQUESTS (History & Active)
-- ------------------------------------------------------------------------------------
INSERT INTO `ServiceRequest` (`request_id`, `resident_id`, `provider_id`, `service_id`, `start_date`, `address_id`, `selected_days`, `from_time`, `to_time`, `status`, `notes`, `created_at`) VALUES
(1, 1, 1, 1, '2026-11-01', 1, 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', '06:00:00', '08:00:00', 'ACCEPTED', 'Please deliver 2L cow milk early morning at door.', NOW()),
(2, 1, 2, 2, '2026-11-01', 1, 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday',        '08:30:00', '10:30:00', 'ACCEPTED', 'Garbage collection daily before 10 AM.', NOW()),
(3, 1, 3, 3, '2026-11-01', 1, 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', '06:30:00', '08:30:00', 'ACCEPTED', 'Daily Dawn newspaper in main gate mailbox.', NOW()),
(4, 1, 4, 4, '2026-11-10', 1, 'Monday,Wednesday,Friday',                                   '10:00:00', '12:00:00', 'ACCEPTED', '19L Water bottle delivered every Wednesday.', NOW()),
(5, 2, 1, 1, '2026-11-05', 2, 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', '06:30:00', '08:00:00', 'ACCEPTED', 'Fresh milk delivery 1.5L daily.', NOW()),
(6, 3, 2, 2, '2026-11-08', 3, 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday',        '09:00:00', '11:00:00', 'ACCEPTED', 'Waste collection service.', NOW()),
(7, 4, 5, 5, '2026-11-12', 4, 'Monday,Tuesday,Wednesday,Thursday,Friday',                 '09:30:00', '12:00:00', 'ACCEPTED', 'Housekeeper daily cleaning.', NOW()),
(8, 1, 7, 7, '2026-11-16', 1, 'Friday,Saturday,Sunday',                                    '10:00:00', '16:00:00', 'PENDING',  'Weekend car wash service request.', NOW());

-- ------------------------------------------------------------------------------------
-- 8. SUBSCRIPTIONS (Clean & Linked)
-- Strict Rule: last_payment_date IS NULL (Resident hasn't paid a single penny yet!)
-- payment_request_status = 'REQUESTED' with calculated unpaid amounts
-- ------------------------------------------------------------------------------------
INSERT INTO `Subscription` (`subscription_id`, `request_id`, `resident_id`, `provider_id`, `service_id`, `address_id`, `start_date`, `schedule`, `visit_time`, `visit_end_time`, `daily_rate`, `status`, `product_details`, `last_payment_date`, `payment_request_status`, `payment_requested_amount`, `payment_requested_at`, `created_at`) VALUES
-- Sub 1: Resident 1 + Provider 1 (Milkman Rashid) -> 5 present days = Rs. 1,250 UNPAID
(1, 1, 1, 1, 1, 1, '2026-11-01', 'Daily', '06:00:00', '08:00:00', 250.00, 'ACTIVE', 'Cow Milk - 2.0L', NULL, 'REQUESTED', 1250.00, NOW(), NOW()),
-- Sub 2: Resident 1 + Provider 2 (Garbage Collector Tariq) -> 3 present days = Rs. 600 UNPAID
(2, 2, 1, 2, 2, 1, '2026-11-01', 'Daily', '08:30:00', '10:30:00', 200.00, 'ACTIVE', 'Daily Waste Collection', NULL, 'REQUESTED', 600.00, NOW(), NOW()),
-- Sub 3: Resident 1 + Provider 3 (Newspaper Hamza) -> 3 present days = Rs. 450 UNPAID
(3, 3, 1, 3, 3, 1, '2026-11-01', 'Daily', '06:30:00', '08:30:00', 150.00, 'ACTIVE', 'Dawn Newspaper', NULL, 'REQUESTED', 450.00, NOW(), NOW()),
-- Sub 4: Resident 1 + Provider 4 (Water Asad) -> 1 present day = Rs. 180 UNPAID
(4, 4, 1, 4, 4, 1, '2026-11-10', 'Mon,Wed,Fri', '10:00:00', '12:00:00', 180.00, 'ACTIVE', '19L Mineral Bottle', NULL, 'REQUESTED', 180.00, NOW(), NOW()),
-- Sub 5: Resident 2 + Provider 1 (Milkman Rashid)
(5, 5, 2, 1, 1, 2, '2026-11-05', 'Daily', '06:30:00', '08:00:00', 250.00, 'ACTIVE', 'Cow Milk - 1.5L', NULL, 'REQUESTED', 750.00, NOW(), NOW()),
-- Sub 6: Resident 3 + Provider 2 (Garbage Tariq)
(6, 6, 3, 2, 2, 3, '2026-11-08', 'Daily', '09:00:00', '11:00:00', 200.00, 'ACTIVE', 'Daily Waste Collection', NULL, 'REQUESTED', 400.00, NOW(), NOW()),
-- Sub 7: Resident 4 + Provider 5 (Maid Parveen)
(7, 7, 4, 5, 5, 4, '2026-11-12', 'Mon,Tue,Wed,Thu,Fri', '09:30:00', '12:00:00', 350.00, 'ACTIVE', 'House Mopping & Dusting', NULL, 'REQUESTED', 700.00, NOW(), NOW());

-- ------------------------------------------------------------------------------------
-- 9. ATTENDANCE & VISITS (Calendar History & Real-Time Flow)
-- ------------------------------------------------------------------------------------

-- Sub 1: Milkman Rashid visiting Resident 1 (Ali Jahanzaib)
-- 5 PRESENT days (Nov 10, 11, 12, 15, 16) = 5 * Rs. 250 = Rs. 1250 total
INSERT INTO `Attendance` (`attendance_id`, `subscription_id`, `attendance_date`, `status`, `marked_by`, `marked_at`, `visit_status`, `is_skipped`, `quantity`, `notes`, `instructions`) VALUES
(1, 1, '2026-11-10', 'PRESENT', 'PROVIDER', '2026-11-10 07:15:00', 'COMPLETED', 0, 2.00, 'Delivered fresh milk', NULL),
(2, 1, '2026-11-11', 'PRESENT', 'PROVIDER', '2026-11-11 07:10:00', 'COMPLETED', 0, 2.00, 'Delivered fresh milk', NULL),
(3, 1, '2026-11-12', 'PRESENT', 'PROVIDER', '2026-11-12 07:20:00', 'COMPLETED', 0, 2.00, 'Delivered fresh milk', NULL),
(4, 1, '2026-11-13', 'PENDING', 'SYSTEM',   NOW(),                 'SCHEDULED', 0, 2.00, NULL, NULL),
(5, 1, '2026-11-14', 'PENDING', 'SYSTEM',   NOW(),                 'SCHEDULED', 0, 2.00, NULL, NULL),
(6, 1, '2026-11-15', 'PRESENT', 'PROVIDER', '2026-11-15 07:05:00', 'COMPLETED', 0, 2.00, 'Delivered fresh milk', NULL),
(7, 1, '2026-11-16', 'PRESENT', 'PROVIDER', '2026-11-16 07:12:00', 'COMPLETED', 0, 2.00, 'Delivered fresh milk', 'Today my keys are below the carpet, please leave inside.'),
(8, 1, '2026-11-17', 'PENDING', 'SYSTEM',   NOW(),                 'SCHEDULED', 0, 2.00, NULL, NULL);

-- Sub 2: Garbage Tariq visiting Resident 1 (Ali Jahanzaib)
-- 3 PRESENT days (Nov 14, 15, 16) = 3 * Rs. 200 = Rs. 600 total
INSERT INTO `Attendance` (`attendance_id`, `subscription_id`, `attendance_date`, `status`, `marked_by`, `marked_at`, `visit_status`, `is_skipped`, `quantity`, `notes`, `instructions`) VALUES
(9,  2, '2026-11-14', 'PRESENT', 'PROVIDER', '2026-11-14 09:15:00', 'COMPLETED', 0, 1.00, 'Waste collected', NULL),
(10, 2, '2026-11-15', 'PRESENT', 'PROVIDER', '2026-11-15 09:10:00', 'COMPLETED', 0, 1.00, 'Waste collected', NULL),
(11, 2, '2026-11-16', 'PRESENT', 'PROVIDER', '2026-11-16 09:20:00', 'COMPLETED', 0, 1.00, 'Waste collected', 'Bins are placed outside gate.'),
(12, 2, '2026-11-17', 'PENDING', 'SYSTEM',   NOW(),                 'SCHEDULED', 0, 1.00, NULL, NULL);

-- Sub 3: Newspaper Hamza visiting Resident 1 (Ali Jahanzaib)
-- 3 PRESENT days (Nov 14, 15, 16) = 3 * Rs. 150 = Rs. 450 total
INSERT INTO `Attendance` (`attendance_id`, `subscription_id`, `attendance_date`, `status`, `marked_by`, `marked_at`, `visit_status`, `is_skipped`, `quantity`, `notes`, `instructions`) VALUES
(13, 3, '2026-11-14', 'PRESENT', 'PROVIDER', '2026-11-14 06:45:00', 'COMPLETED', 0, 1.00, 'Dawn delivered', NULL),
(14, 3, '2026-11-15', 'PRESENT', 'PROVIDER', '2026-11-15 06:50:00', 'COMPLETED', 0, 1.00, 'Dawn delivered', NULL),
(15, 3, '2026-11-16', 'PRESENT', 'PROVIDER', '2026-11-16 06:40:00', 'COMPLETED', 0, 1.00, 'Dawn delivered', 'Slot through gate letterbox.'),
(16, 3, '2026-11-17', 'PENDING', 'SYSTEM',   NOW(),                 'SCHEDULED', 0, 1.00, NULL, NULL);

-- Sub 4: Water Asad visiting Resident 1 (Ali Jahanzaib)
-- 1 PRESENT day (Nov 16) = 1 * Rs. 180 = Rs. 180 total
INSERT INTO `Attendance` (`attendance_id`, `subscription_id`, `attendance_date`, `status`, `marked_by`, `marked_at`, `visit_status`, `is_skipped`, `quantity`, `notes`, `instructions`) VALUES
(17, 4, '2026-11-16', 'PRESENT', 'PROVIDER', '2026-11-16 11:30:00', 'COMPLETED', 0, 1.00, 'Bottle delivered', 'Empty bottle kept outside door.'),
(18, 4, '2026-11-17', 'PENDING', 'SYSTEM',   NOW(),                 'SCHEDULED', 0, 1.00, NULL, NULL);

-- Sub 5: Milkman Rashid visiting Resident 2 (Bilal Ahmed)
INSERT INTO `Attendance` (`attendance_id`, `subscription_id`, `attendance_date`, `status`, `marked_by`, `marked_at`, `visit_status`, `is_skipped`, `quantity`, `notes`, `instructions`) VALUES
(19, 5, '2026-11-14', 'PRESENT', 'PROVIDER', '2026-11-14 07:30:00', 'COMPLETED', 0, 1.50, 'Delivered', NULL),
(20, 5, '2026-11-15', 'PRESENT', 'PROVIDER', '2026-11-15 07:35:00', 'COMPLETED', 0, 1.50, 'Delivered', NULL),
(21, 5, '2026-11-16', 'PRESENT', 'PROVIDER', '2026-11-16 07:40:00', 'COMPLETED', 0, 1.50, 'Delivered', NULL);

-- Sub 6: Garbage Tariq visiting Resident 3 (Usman Tariq)
INSERT INTO `Attendance` (`attendance_id`, `subscription_id`, `attendance_date`, `status`, `marked_by`, `marked_at`, `visit_status`, `is_skipped`, `quantity`, `notes`, `instructions`) VALUES
(22, 6, '2026-11-15', 'PRESENT', 'PROVIDER', '2026-11-15 10:00:00', 'COMPLETED', 0, 1.00, 'Waste collected', NULL),
(23, 6, '2026-11-16', 'PRESENT', 'PROVIDER', '2026-11-16 10:15:00', 'COMPLETED', 0, 1.00, 'Waste collected', NULL);

-- Sub 7: Maid Parveen visiting Resident 4 (Ayesha Khan)
INSERT INTO `Attendance` (`attendance_id`, `subscription_id`, `attendance_date`, `status`, `marked_by`, `marked_at`, `visit_status`, `is_skipped`, `quantity`, `notes`, `instructions`) VALUES
(24, 7, '2026-11-15', 'PRESENT', 'PROVIDER', '2026-11-15 11:00:00', 'COMPLETED', 0, 1.00, 'House cleaned', NULL),
(25, 7, '2026-11-16', 'PRESENT', 'PROVIDER', '2026-11-16 11:15:00', 'COMPLETED', 0, 1.00, 'House cleaned', NULL);

-- ------------------------------------------------------------------------------------
-- 10. PAYMENTS: All Payments PENDING (0 Paid Single Penny)
-- ------------------------------------------------------------------------------------
INSERT INTO `Payment` (`payment_id`, `subscription_id`, `billing_month`, `present_days`, `daily_rate`, `total_amount`, `status`, `payment_method`, `payment_date`, `confirmed_by_provider`, `created_at`) VALUES
(1, 1, '2026-11', 5, 250.00, 1250.00, 'PENDING', 'CASH', NULL, 0, NOW()),
(2, 2, '2026-11', 3, 200.00,  600.00, 'PENDING', 'CASH', NULL, 0, NOW()),
(3, 3, '2026-11', 3, 150.00,  450.00, 'PENDING', 'CASH', NULL, 0, NOW()),
(4, 4, '2026-11', 1, 180.00,  180.00, 'PENDING', 'CASH', NULL, 0, NOW()),
(5, 5, '2026-11', 3, 250.00,  750.00, 'PENDING', 'CASH', NULL, 0, NOW()),
(6, 6, '2026-11', 2, 200.00,  400.00, 'PENDING', 'CASH', NULL, 0, NOW()),
(7, 7, '2026-11', 2, 350.00,  700.00, 'PENDING', 'CASH', NULL, 0, NOW());

-- ------------------------------------------------------------------------------------
-- 11. ALTERNATES & OUT OF STATION
-- ------------------------------------------------------------------------------------
INSERT INTO `Alternate` (`alternate_id`, `user_id`, `user_role`, `name`, `phone`, `address`, `location_note`, `alternate_type`, `status`, `created_at`) VALUES
(1, 1, 'RESIDENT', 'Farhan Akhtar', '+923112233445', 'Flat 403, Khushboo Society', 'Next door neighbor (Right)', 'NEIGHBOUR', 'ACTIVE', NOW()),
(2, 1, 'RESIDENT', 'Kamran Khan',   '+923223344556', 'House 15, Sector 4',        'Brother',                    'FAMILY',    'ACTIVE', NOW()),
(3, 11,'PROVIDER', 'Sajid Mehmood', '+923335557788', 'Dairy Farm # 4',           'Backup milk delivery partner','COLLEAGUE', 'ACTIVE', NOW());

INSERT INTO `OutOfStation` (`oos_id`, `user_id`, `user_role`, `start_date`, `end_date`, `action`, `alternate_id`, `status`, `created_at`) VALUES
(1, 1, 'RESIDENT', '2026-11-25', '2026-11-30', 'ALTERNATE', 1, 'ACTIVE', NOW());

-- ------------------------------------------------------------------------------------
-- 12. RATINGS
-- ------------------------------------------------------------------------------------
INSERT INTO `Rating` (`rating_id`, `subscription_id`, `provider_id`, `resident_user_id`, `rating`, `review`, `created_at`) VALUES
(1, 1, 1, 1, 4.8, 'Very punctual milk delivery, high quality fresh milk.', NOW()),
(2, 2, 2, 1, 4.5, 'Cleans the bin area properly and on time.', NOW()),
(3, 3, 3, 1, 4.7, 'Always arrives early morning with crisp newspapers.', NOW());

-- ------------------------------------------------------------------------------------
-- 13. NOTIFICATIONS
-- ------------------------------------------------------------------------------------
INSERT INTO `Notification` (`notification_id`, `user_id`, `title`, `message`, `type`, `is_read`, `created_at`) VALUES
(1, 1, 'Welcome to SmartEntry', 'Your resident profile is active. You have 4 active subscriptions.', 'VISIT', 1, NOW()),
(2, 1, 'Payment Requested: Rs. 1,250', 'Muhammad Rashid (Milk Delivery) has requested payment for 5 completed service days.', 'PAYMENT', 0, NOW()),
(3, 1, 'Payment Requested: Rs. 600', 'Tariq Mehmood (Garbage Collection) has requested payment for 3 completed service days.', 'PAYMENT', 0, NOW()),
(4, 1, 'Payment Requested: Rs. 450', 'Hamza Naveed (Newspaper Delivery) has requested payment for 3 completed service days.', 'PAYMENT', 0, NOW()),
(5, 11, 'Welcome Muhammad Rashid', 'You have active morning delivery shifts and 2 resident clients.', 'VISIT', 0, NOW());

