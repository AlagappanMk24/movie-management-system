using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Contracts.Events
{
    /// <summary>
    /// Represents the message contract published when a booking has been successfully confirmed.
    /// </summary>
    public class BookingConfirmed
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
        /// Number of seats that were booked.
        /// </summary>
        public int SeatCount { get; set; }

        /// <summary>
        /// Title of the movie.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Scheduled start time of the show.
        /// </summary>
        public TimeSpan ShowTime { get; set; }

        /// <summary>
        /// Unique identifier of the user who made the booking.
        /// </summary>
        public Guid UserId { get; set; }
    }
}