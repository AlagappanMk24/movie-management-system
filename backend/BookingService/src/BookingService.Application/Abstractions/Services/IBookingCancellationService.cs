namespace BookingService.Application.Abstractions.Services
{
    public interface IBookingCancellationService
    {
        /// <summary>
        /// Cancels the booking, releases seats, and publishes the event.<
        /// /summary>
        /// <returns>
        /// True if the booking was cancelled (or was already cancelled); false if not found.
        /// </returns>
        Task<bool> CancelBookingAsync(Guid bookingId);
    }
}