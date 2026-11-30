namespace Shared.Contracts.Events
{
    /// <summary>
    /// Represents the event contract published when additional seats are added to an existing booking.
    /// </summary>
    public class SeatsAddedToBooking
    {
        /// <summary>
        /// Unique identifier of the booking.
        /// </summary>
        public Guid BookingId { get; set; }

        /// <summary>
        /// Unique identifier of the show.
        /// </summary>
        public Guid ShowId { get; set; }

        /// <summary>
        /// Unique identifier of the user who owns the booking.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Title of the movie.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Scheduled start time of the show.
        /// </summary>
        public TimeSpan ShowTime { get; set; }

        /// <summary>
        /// Total number of seats in the booking after the new seats were added.
        /// </summary>
        public int TotalSeatCount { get; set; }

        /// <summary>
        /// List of newly added seat numbers.
        /// </summary>
        public List<string> AddedSeats { get; set; } = [];

        /// <summary>
        /// Complete list of all seats (existing + newly added).
        /// </summary>
        public List<string> AllSeats { get; set; } = [];
    }
}