namespace BookingService.Domain.Enums
{
    /// <summary>
    /// Allowed booking payment/operational statuses.
    /// </summary>
    public static class BookingPaymentStatus
    {
        public const string Pending = "Pending";
        public const string Completed = "Completed";
        public const string Paid = "Paid";
        public const string Cancelled = "Cancelled";
        public const string Refunded = "Refunded";
        public const string Failed = "Failed";

        public static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
        {
            Pending, Completed, Paid, Cancelled, Refunded, Failed
        };

        /// <summary>
        /// Defines which status transitions are legal from a given status.
        /// </summary>
        public static readonly Dictionary<string, HashSet<string>> AllowedTransitions = new(StringComparer.OrdinalIgnoreCase)
        {
            [Pending] = new(StringComparer.OrdinalIgnoreCase) { Completed, Paid, Cancelled, Failed },
            [Completed] = new(StringComparer.OrdinalIgnoreCase) { Refunded, Cancelled },
            [Paid] = new(StringComparer.OrdinalIgnoreCase) { Refunded, Cancelled },
            [Cancelled] = new(StringComparer.OrdinalIgnoreCase) { },           // terminal — no re-activation
            [Refunded] = new(StringComparer.OrdinalIgnoreCase) { },           // terminal
            [Failed] = new(StringComparer.OrdinalIgnoreCase) { Cancelled }
        };
    }
}

//Why?

//Allowed — Rejects unknown strings (e.g., "Whatever" → 400 Bad Request).

//AllowedTransitions — Enforces business rules:

//Pending → Completed ✅

//Cancelled → Completed ❌ (rejected — you cannot un-cancel)

//Completed → Refunded ✅

//Refunded → anything ❌ (terminal)