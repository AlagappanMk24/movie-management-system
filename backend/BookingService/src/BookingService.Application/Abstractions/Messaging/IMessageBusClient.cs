using Shared.Contracts.Events;

namespace BookingService.Application.Abstractions.Messaging
{
    /// <summary>
    /// Defines contract methods for publishing asynchronous integration events to the message broker.
    /// </summary>
    public interface IMessageBusClient
    {
        /// <summary>
        /// Publishes a confirmed booking event to the message bus exchange.
        /// </summary>
        /// <param name="bookingConfirmed">The booking confirmation event data transfer object.</param>
        /// <returns>A task representing the asynchronous publish operation.</returns>
        Task PublishConfirmedBookingAsync(BookingConfirmed bookingConfirmed);

        /// <summary>
        /// Publishes an event when additional seats are added to an existing booking.
        /// </summary>
        /// <param name="seatsAdded">The seats-added event data transfer object.</param>
        /// <returns>A task representing the asynchronous publish operation.</returns>
        Task PublishSeatsAddedToBookingAsync(SeatsAddedToBooking seatsAdded);

        /// <summary>
        /// Publishes an event when an existing booking is cancelled and its seats are released.
        /// </summary>
        /// <param name="bookingCancelled">The booking cancellation event data transfer object.</param>
        /// <returns>A task representing the asynchronous publish operation.</returns>
        Task PublishBookingCancelledAsync(BookingCancelled bookingCancelled);

        /// <summary>
        /// Publishes an event when a booking transitions between statuses.
        /// </summary>
        /// <param name="statusChanged">The booking status-changed event data transfer object.</param>
        /// <returns>A task representing the asynchronous publish operation.</returns>
        Task PublishBookingStatusChangedAsync(BookingStatusChanged statusChanged);
    }
}