namespace Shared.Contracts.Events
{
    /// <summary>
    /// Represents the event contract published when a booking is cancelled.
    /// </summary>
    public class BookingCancelled
    {
        /// <summary>Unique identifier of the cancelled booking.</summary>
        public Guid BookingId { get; set; }

        /// <summary>Show identifier associated with the booking.</summary>
        public Guid ShowId { get; set; }

        /// <summary>Unique identifier of the user whose booking was cancelled.</summary>
        public Guid UserId { get; set; }

        /// <summary>Title of the movie for the cancelled booking.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Scheduled time of day for the show.</summary>
        public TimeSpan ShowTime { get; set; }

        /// <summary>Number of seats released by the cancellation.</summary>
        public int CancelledSeatCount { get; set; }

        /// <summary>List of seat labels released back to availability.</summary>
        public List<string> ReleasedSeats { get; set; } = [];

        /// <summary>Timestamp when the booking was cancelled.</summary>
        public DateTime CancelledAt { get; set; }
    }
}