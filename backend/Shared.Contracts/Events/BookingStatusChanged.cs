namespace Shared.Contracts.Events
{
    /// <summary>
    /// Represents the event contract published when a booking's status changes.
    /// </summary>
    public class BookingStatusChanged
    {
        /// <summary>Unique identifier of the booking whose status changed.</summary>
        public Guid BookingId { get; set; }

        /// <summary>Show identifier associated with the booking.</summary>
        public Guid ShowId { get; set; }

        /// <summary>Identifier of the user who owns the booking.</summary>
        public Guid UserId { get; set; }

        /// <summary>Title of the movie for the booking.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Scheduled time of day for the show.</summary>
        public TimeSpan ShowTime { get; set; }

        /// <summary>Previous status of the booking before the update.</summary>
        public string OldStatus { get; set; } = string.Empty;

        /// <summary>Updated status of the booking after the change.</summary>
        public string NewStatus { get; set; } = string.Empty;

        /// <summary>Optional explanation or reason for the status change.</summary>
        public string? Reason { get; set; }

        /// <summary>Timestamp when the status change occurred.</summary>
        public DateTime ChangedAt { get; set; }
    }
}