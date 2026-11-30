using Shared.Contracts.Events;

namespace EmailService.Application.Abstractions.Messaging
{
    /// <summary>
    /// Defines workflow orchestration for processing booking-related emails.
    /// </summary>
    public interface IEmailProcessingService
    {
        /// <summary>
        /// Processes a confirmed booking event by downloading the ticket PDF and sending a confirmation email to the user.
        /// </summary>
        /// <param name="bookingEvent">The booking confirmation event.</param>
        Task ProcessBookingConfirmationAsync(BookingConfirmed bookingEvent);

        /// <summary>
        /// Processes an event when additional seats are added to an existing booking.
        /// Downloads the updated ticket and sends a notification email to the user.
        /// </summary>
        /// <param name="seatsAddedEvent">The seats-added event.</param>
        Task ProcessSeatsAddedAsync(SeatsAddedToBooking seatsAddedEvent);

        /// <summary>
        /// Processes a cancelled booking event and sends a cancellation and seat-release notification email to the user.
        /// </summary>
        /// <param name="bookingCancelledEvent">The booking cancellation event.</param>
        Task ProcessBookingCancellationAsync(BookingCancelled bookingCancelledEvent);

        /// <summary>
        /// Processes a booking status-change event and sends a status update notification email to the user.
        /// </summary>
        /// <param name="statusChangedEvent">The booking status-changed event.</param>
        Task ProcessBookingStatusChangeAsync(BookingStatusChanged statusChangedEvent);
    }
}