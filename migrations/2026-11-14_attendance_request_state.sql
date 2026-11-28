-- ============================================================================
-- Attendance request state migration
-- Keeps the resident's proposed values separate from the approved delivery
-- values. Run this against an existing FYP2 database before using the
-- request-adjustment / respond-adjustment flow.
-- ============================================================================

ALTER TABLE `Attendance`
  MODIFY COLUMN `visit_status` VARCHAR(20) DEFAULT 'SCHEDULED',
  ADD COLUMN `requested_quantity` DECIMAL(10,2) DEFAULT NULL AFTER `quantity`,
  ADD COLUMN `requested_is_skipped` TINYINT(1) DEFAULT NULL AFTER `requested_quantity`,
  ADD COLUMN `requested_notes` VARCHAR(255) DEFAULT NULL AFTER `requested_is_skipped`,
  ADD COLUMN `requested_at` DATETIME DEFAULT NULL AFTER `requested_notes`;
