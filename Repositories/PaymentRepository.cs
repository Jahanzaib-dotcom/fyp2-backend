using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    public class UnpaidSummaryResult
    {
        public int SubscriptionId { get; set; }
        public int UnpaidDays { get; set; }
        public decimal DailyRate { get; set; }
        public decimal UnpaidAmount { get; set; }
        public DateTime? LastPaymentDate { get; set; }
        public string PaymentRequestStatus { get; set; } = "NONE";
        public decimal PaymentRequestedAmount { get; set; }
        public DateTime? PaymentRequestedAt { get; set; }
    }

    // ============================================================================
    // 💳 PAYMENT REPOSITORY
    // Calculates monthly billing: Total Payment = Present Days × Daily Rate.
    // Handles dues calculation, partial payment settlement, and cash confirmation.
    // ============================================================================
    public class PaymentRepository
    {
        private readonly SqlConnectionFactory _db;

        public PaymentRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Calculates or gets monthly bill (Present Days × Daily Rate).
        // ========================================================================
        public async Task<dynamic?> GetOrCalculateMonthlyPayment(int subscriptionId, string billingMonth)
        {
            using IDbConnection conn = _db.CreateConnection();

            // 1. Check if payment was already recorded and paid
            string existingSql = @"
                SELECT payment_id AS PaymentId, 
                       subscription_id AS SubscriptionId,
                       billing_month AS BillingMonth, 
                       present_days AS PresentDays,
                       daily_rate AS DailyRate, 
                       total_amount AS TotalAmount,
                       status AS Status, 
                       payment_method AS PaymentMethod,
                       payment_date AS PaymentDate, 
                       confirmed_by_provider AS ConfirmedByProvider,
                       created_at AS CreatedAt
                FROM Payment
                WHERE subscription_id = @subscriptionId AND billing_month = @billingMonth;
            ";
            var existing = await conn.QueryFirstOrDefaultAsync(existingSql, new { subscriptionId, billingMonth });
            if (existing != null) return existing;

            // 2. Get daily rate from Subscription table
            string rateSql = "SELECT daily_rate FROM Subscription WHERE subscription_id = @subscriptionId;";
            decimal dailyRate = await conn.ExecuteScalarAsync<decimal>(rateSql, new { subscriptionId });

            // 3. Count days provider was PRESENT this month
            string countSql = @"
                SELECT COUNT(*) 
                FROM Attendance 
                WHERE subscription_id = @subscriptionId 
                  AND status = 'PRESENT' 
                  AND DATE_FORMAT(attendance_date, '%Y-%m') = @billingMonth;
            ";
            int presentDays = await conn.ExecuteScalarAsync<int>(countSql, new { subscriptionId, billingMonth });

            // 4. Calculate total in C#
            decimal totalAmount = presentDays * dailyRate;

            return new
            {
                SubscriptionId = subscriptionId,
                BillingMonth = billingMonth,
                PresentDays = presentDays,
                DailyRate = dailyRate,
                TotalAmount = totalAmount,
                Status = "PENDING",
                PaymentMethod = "CASH",
                ConfirmedByProvider = false
            };
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Confirms payment for a month (Cash or Online).
        // ========================================================================
        public async Task<int> ConfirmPayment(int subscriptionId, string billingMonth, decimal amount, int presentDays, decimal dailyRate, string method)
        {
            return await ProviderConfirmPayment(subscriptionId, "CONFIRM");
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Calculates unpaid balance from present days since last payment date
        // ========================================================================
        public async Task<UnpaidSummaryResult?> GetUnpaidSummary(int subscriptionId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string subSql = @"
                SELECT daily_rate AS DailyRate,
                       last_payment_date AS LastPaymentDate,
                       COALESCE(payment_request_status, 'NONE') AS PaymentRequestStatus,
                       COALESCE(payment_requested_amount, 0.00) AS PaymentRequestedAmount,
                       payment_requested_at AS PaymentRequestedAt
                FROM Subscription
                WHERE subscription_id = @subscriptionId;
            ";
            var sub = await conn.QueryFirstOrDefaultAsync(subSql, new { subscriptionId });
            if (sub == null) return null;

            decimal dailyRate = (decimal)sub.DailyRate;
            DateTime? lastDate = sub.LastPaymentDate != null ? (DateTime?)sub.LastPaymentDate : null;

            // Step 1: Query unbilled attendance rows (excluding skipped days)
            var attendances = (await conn.QueryAsync<dynamic>(@"
                SELECT attendance_date
                FROM Attendance 
                WHERE subscription_id = @subscriptionId 
                  AND status = 'PRESENT'
                  AND (is_skipped IS NULL OR is_skipped = 0)
                  AND (@lastDate IS NULL OR attendance_date > @lastDate);
            ", new { subscriptionId, lastDate })).ToList();

            int unpaidDays = attendances.Count;
            decimal grossUnpaid = unpaidDays * dailyRate;

            // Step 2: Subtract unapplied credit from prior partial/overpayments
            decimal unappliedCredit = await CalculateUnappliedCreditAsync(conn, subscriptionId, lastDate, dailyRate);
            decimal unpaidAmount = Math.Max(0.00m, grossUnpaid - unappliedCredit);

            return new UnpaidSummaryResult
            {
                SubscriptionId = subscriptionId,
                UnpaidDays = unpaidDays,
                DailyRate = dailyRate,
                UnpaidAmount = unpaidAmount,
                LastPaymentDate = lastDate,
                PaymentRequestStatus = (string)sub.PaymentRequestStatus,
                PaymentRequestedAmount = (decimal)sub.PaymentRequestedAmount,
                PaymentRequestedAt = sub.PaymentRequestedAt
            };
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Visitor requests payment from resident
        // ========================================================================
        public async Task<int> RequestPayment(int subscriptionId, decimal amount)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = @"
                UPDATE Subscription 
                SET payment_request_status = 'REQUESTED',
                    payment_requested_amount = @amount,
                    payment_requested_at = NOW()
                WHERE subscription_id = @subscriptionId;
            ";
            return await conn.ExecuteAsync(sql, new { subscriptionId, amount });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Resident marks payment as paid (Pay Now)
        // ========================================================================
        public async Task<int> ResidentPay(int subscriptionId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = @"
                UPDATE Subscription 
                SET payment_request_status = 'PAID_PENDING_CONFIRMATION'
                WHERE subscription_id = @subscriptionId;
            ";
            return await conn.ExecuteAsync(sql, new { subscriptionId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Visitor confirms receipt of payment
        // ========================================================================
        public async Task<int> ProviderConfirmPayment(int subscriptionId, string action)
        {
            using IDbConnection conn = _db.CreateConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();
            string actionUpper = action.ToUpperInvariant();

            try
            {
                if (actionUpper == "CONFIRM" || actionUpper == "APPROVE" || actionUpper == "ACCEPT")
                {
                    string getSub = "SELECT daily_rate, payment_requested_amount, last_payment_date FROM Subscription WHERE subscription_id = @subscriptionId FOR UPDATE;";
                    var subInfo = await conn.QueryFirstOrDefaultAsync(getSub, new { subscriptionId }, tx);
                    if (subInfo == null)
                    {
                        tx.Rollback();
                        return 0;
                    }

                    decimal amount = (decimal)(subInfo.payment_requested_amount ?? 0m);
                    decimal rate = (decimal)(subInfo.daily_rate ?? 0m);
                    DateTime? lastDate = subInfo.last_payment_date != null ? (DateTime?)subInfo.last_payment_date : null;
                    string month = DateTime.Now.ToString("yyyy-MM");

                    var unpaid = await GetUnpaidSummary(subscriptionId);
                    decimal totalUnpaidAmount = unpaid?.UnpaidAmount ?? 0m;
                    int totalUnpaidDays = unpaid?.UnpaidDays ?? 0;

                    if (amount <= 0m && totalUnpaidAmount > 0m)
                    {
                        amount = totalUnpaidAmount;
                        rate = unpaid?.DailyRate ?? rate;
                    }

                    if (amount <= 0m)
                    {
                        tx.Rollback();
                        return 0; // Prevent 0-amount payments from wiping dues
                    }

                    // Calculate days covered and new last payment date
                    decimal priorCredit = await CalculateUnappliedCreditAsync(conn, subscriptionId, lastDate, rate, tx);
                    var (coveredDays, newLastPaymentDate) = await CalculateSettledPaymentDateAsync(
                        conn, subscriptionId, lastDate, rate, amount, priorCredit, totalUnpaidAmount, totalUnpaidDays, tx);

                    // Record payment and update subscription
                    int result = await RecordSettlementPaymentAsync(
                        conn, subscriptionId, month, coveredDays, rate, amount, newLastPaymentDate, tx);

                    tx.Commit();
                    return result;
                }
                else
                {
                    string sql = "UPDATE Subscription SET payment_request_status = 'REQUESTED' WHERE subscription_id = @subscriptionId;";
                    int result = await conn.ExecuteAsync(sql, new { subscriptionId }, tx);
                    tx.Commit();
                    return result;
                }
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        // ========================================================================
        // 🛠️ PRIVATE HELPER METHODS - BILLING & CREDIT CALCULATIONS
        // ========================================================================

        private static async Task<decimal> CalculateUnappliedCreditAsync(
            IDbConnection conn, int subscriptionId, DateTime? lastDate, decimal dailyRate, IDbTransaction? tx = null)
        {
            decimal totalPaidEver = await conn.ExecuteScalarAsync<decimal>(@"
                SELECT COALESCE(SUM(total_amount), 0.00)
                FROM Payment
                WHERE subscription_id = @subscriptionId
                  AND status = 'PAID';
            ", new { subscriptionId }, tx);

            int settledDays = await conn.ExecuteScalarAsync<int>(@"
                SELECT COUNT(1)
                FROM Attendance
                WHERE subscription_id = @subscriptionId
                  AND status = 'PRESENT'
                  AND (is_skipped IS NULL OR is_skipped = 0)
                  AND (@lastDate IS NOT NULL AND attendance_date <= @lastDate);
            ", new { subscriptionId, lastDate }, tx);

            decimal moneyConsumed = settledDays * dailyRate;
            return Math.Max(0.00m, totalPaidEver - moneyConsumed);
        }

        private static async Task<(int coveredDays, DateTime? newLastPaymentDate)> CalculateSettledPaymentDateAsync(
            IDbConnection conn,
            int subscriptionId,
            DateTime? lastDate,
            decimal rate,
            decimal amount,
            decimal priorCredit,
            decimal totalUnpaidAmount,
            int totalUnpaidDays,
            IDbTransaction tx)
        {
            decimal totalAvailable = amount + priorCredit;
            int coveredDays = rate > 0 ? (int)(totalAvailable / rate) : 1;
            DateTime? newLastPaymentDate = lastDate;

            if (amount >= totalUnpaidAmount && totalUnpaidAmount > 0m)
            {
                newLastPaymentDate = DateTime.Today;
                coveredDays = Math.Max(coveredDays, totalUnpaidDays);
            }
            else if (coveredDays >= totalUnpaidDays && totalUnpaidDays > 0)
            {
                newLastPaymentDate = DateTime.Today;
            }
            else if (coveredDays > 0)
            {
                var coveredDate = await conn.ExecuteScalarAsync<DateTime?>(@"
                    SELECT attendance_date 
                    FROM Attendance 
                    WHERE subscription_id = @subscriptionId 
                      AND status = 'PRESENT'
                      AND (is_skipped IS NULL OR is_skipped = 0)
                      AND (@lastDate IS NULL OR attendance_date > @lastDate)
                    ORDER BY attendance_date ASC 
                    LIMIT 1 OFFSET @offset;",
                    new { subscriptionId, lastDate, offset = coveredDays - 1 }, tx);

                if (coveredDate.HasValue)
                {
                    newLastPaymentDate = coveredDate.Value;
                }
            }

            return (coveredDays, newLastPaymentDate);
        }

        private static async Task<int> RecordSettlementPaymentAsync(
            IDbConnection conn,
            int subscriptionId,
            string month,
            int coveredDays,
            decimal rate,
            decimal amount,
            DateTime? newLastPaymentDate,
            IDbTransaction tx)
        {
            string updateSubSql = @"
                UPDATE Subscription 
                SET last_payment_date = @newLastPaymentDate,
                    payment_request_status = 'NONE',
                    payment_requested_amount = 0.00
                WHERE subscription_id = @subscriptionId;
            ";
            await conn.ExecuteAsync(updateSubSql, new { subscriptionId, newLastPaymentDate }, tx);

            string paymentSql = @"
                INSERT INTO Payment 
                    (subscription_id, billing_month, present_days, daily_rate, total_amount, status, payment_method, payment_date, confirmed_by_provider)
                VALUES 
                    (@subscriptionId, @month, @days, @rate, @amount, 'PAID', 'CASH', CURDATE(), 1)
                ON DUPLICATE KEY UPDATE 
                    total_amount = total_amount + VALUES(total_amount),
                    present_days = present_days + VALUES(present_days),
                    daily_rate = VALUES(daily_rate),
                    status = 'PAID',
                    payment_method = 'CASH',
                    payment_date = CURDATE(),
                    confirmed_by_provider = 1;
            ";
            return await conn.ExecuteAsync(paymentSql, new { subscriptionId, month, days = coveredDays, rate, amount }, tx);
        }
    }
}
