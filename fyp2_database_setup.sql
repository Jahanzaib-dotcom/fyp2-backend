-- ==========================================================
-- FYP2 Database Setup & Seed Data Script
-- Run this anytime to reset/restore your database offline:
-- Command: mysql -u root -ptest1234 < fyp2_database_setup.sql
-- ==========================================================

CREATE DATABASE IF NOT EXISTS FYP2;
USE FYP2;

SET FOREIGN_KEY_CHECKS = 0;
DROP TABLE IF EXISTS Shift;
DROP TABLE IF EXISTS Address;
DROP TABLE IF EXISTS ServiceProvider;
DROP TABLE IF EXISTS Service;
DROP TABLE IF EXISTS `User`;
SET FOREIGN_KEY_CHECKS = 1;

-- 1. USER TABLE
CREATE TABLE `User` (
    user_id INT AUTO_INCREMENT PRIMARY KEY,
    user_name VARCHAR(100) NOT NULL,
    user_email VARCHAR(150) NOT NULL UNIQUE,
    user_password VARCHAR(255) NOT NULL,
    gender VARCHAR(10),
    contact_no VARCHAR(20),
    role ENUM('RESIDENT','PROVIDER') NOT NULL,
    user_image VARCHAR(255) DEFAULT NULL,
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB;

-- 2. SERVICE TABLE
CREATE TABLE Service (
    service_id INT AUTO_INCREMENT PRIMARY KEY,
    service VARCHAR(100) NOT NULL UNIQUE
) ENGINE=InnoDB;

-- 3. SERVICE PROVIDER TABLE
CREATE TABLE ServiceProvider (
    provider_id INT PRIMARY KEY AUTO_INCREMENT,
    user_id INT UNIQUE NOT NULL,
    service_radius_km INT NOT NULL,
    service_id INT NOT NULL,
    FOREIGN KEY (user_id)
        REFERENCES `User`(user_id)
        ON DELETE CASCADE,
    CONSTRAINT fk_service_provider_service
        FOREIGN KEY (service_id)
        REFERENCES Service(service_id)
        ON DELETE RESTRICT
) ENGINE=InnoDB;

-- 4. SHIFT TABLE
CREATE TABLE Shift (
    shift_id INT PRIMARY KEY AUTO_INCREMENT,
    provider_id INT NOT NULL,
    start_time TIME NOT NULL,
    end_time TIME NOT NULL,
    days VARCHAR(100) NOT NULL,
    day VARCHAR(100) GENERATED ALWAYS AS (days) VIRTUAL,
    label VARCHAR(100),
    FOREIGN KEY (provider_id)
        REFERENCES ServiceProvider(provider_id)
        ON DELETE CASCADE
) ENGINE=InnoDB;

-- 5. ADDRESS TABLE
CREATE TABLE Address (
    address_id INT PRIMARY KEY AUTO_INCREMENT,
    user_id INT NOT NULL,
    latitude DECIMAL(10,8) NOT NULL,
    longitude DECIMAL(11,8) NOT NULL,
    country VARCHAR(100),
    province VARCHAR(100),
    city VARCHAR(100),
    area VARCHAR(100),
    location_type VARCHAR(50),
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (user_id)
        REFERENCES `User`(user_id)
        ON DELETE CASCADE
) ENGINE=InnoDB;

-- ==========================================================
-- SEED DATA (Services, Resident, Providers, Addresses, Shifts)
-- ==========================================================

-- Services
INSERT INTO Service (service_id, service) VALUES
(1, 'Milk Delivery'),
(2, 'Garbage Collector'),
(3, 'Newspaper Boy');

-- Users (1 Resident, 3 Providers)
INSERT INTO `User` (user_id, user_name, user_email, user_password, gender, contact_no, role, user_image, created_at) VALUES
(1, 'Jahanzaib', 'jahanzaib.resident@gmail.com', 'Password123!', 'Male', '+923001234567', 'RESIDENT', NULL, NOW()),
(2, 'Muhammad Rashid', 'rashid.milk@gmail.com', 'Password123!', 'Male', '+923125551122', 'PROVIDER', NULL, NOW()),
(3, 'Tariq Mehmood', 'tariq.garbage@gmail.com', 'Password123!', 'Male', '+923334447788', 'PROVIDER', NULL, NOW()),
(4, 'Hamza Naveed', 'hamza.news@gmail.com', 'Password123!', 'Male', '+923456669900', 'PROVIDER', NULL, NOW());

-- Addresses (Rawalpindi location)
INSERT INTO Address (address_id, user_id, latitude, longitude, country, province, city, area, location_type, created_at) VALUES
(1, 1, 33.65411671, 73.08904356, 'Pakistan', 'Punjab', 'Rawalpindi', 'Gali # 14, Sector # 4, Khushboo Welfare Society, Shamsabad', 'Home', NOW()),
(2, 2, 33.65720000, 73.08650000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Block B, Satellite Town, Near Commercial Market', 'Shop', NOW()),
(3, 3, 33.65150000, 73.09200000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Main Road, Dhok Kala Khan', 'Office', NOW()),
(4, 4, 33.64950000, 73.08450000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Murree Road, Near Arid Agriculture University', 'Distribution Hub', NOW());

-- Service Providers
INSERT INTO ServiceProvider (provider_id, user_id, service_radius_km, service_id) VALUES
(1, 2, 10, 1), -- Muhammad Rashid -> Milk Delivery (10 km radius)
(2, 3, 8, 2),  -- Tariq Mehmood -> Garbage Collector (8 km radius)
(3, 4, 12, 3); -- Hamza Naveed -> Newspaper Boy (12 km radius)

-- Shifts
INSERT INTO Shift (shift_id, provider_id, start_time, end_time, days, label) VALUES
(1, 1, '05:30:00', '08:00:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Early Morning Milk Delivery'),
(2, 1, '17:00:00', '19:30:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Evening Fresh Milk Delivery'),
(3, 2, '08:30:00', '11:30:00', 'Mon,Tue,Wed,Thu,Fri,Sat', 'Morning Waste Collection'),
(4, 3, '06:00:00', '09:00:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Dawn Newspaper Distribution');
