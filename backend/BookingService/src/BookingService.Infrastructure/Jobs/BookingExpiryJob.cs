using BookingService.Application.Abstractions.Jobs;
using BookingService.Application.Abstractions.Persistence;
using BookingService.Application.Abstractions.Services;
using BookingService.Domain.Enums;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace BookingService.Infrastructure.Jobs
{
    /// <inheritdoc />
    public class BookingExpiryJob(
        IBookingRepository bookingRepository,
        IBookingCancellationService cancellationService,
        ILogger<BookingExpiryJob> logger) : IBookingExpiryJob
    {
        private readonly IBookingRepository _bookingRepository = bookingRepository;
        private readonly IBookingCancellationService _cancellationService = cancellationService;
        private readonly ILogger<BookingExpiryJob> _logger = logger;

        /// <inheritdoc />
        public void ScheduleExpiry(Guid bookingId, TimeSpan delay)
        {
            BackgroundJob.Schedule<BookingExpiryJob>(
                job => job.CheckAndCancelIfPendingAsync(bookingId),
                delay);

            _logger.LogInformation(
                "Scheduled expiry check for Booking {BookingId} in {Minutes} minutes.",
                bookingId, delay.TotalMinutes);
        }

        /// <inheritdoc />
        public async Task CheckAndCancelIfPendingAsync(Guid bookingId)
        {
            var booking = await _bookingRepository.GetBookingByIdAsync(bookingId);

            // Skip if booking no longer exists or has already progressed beyond Pending
            if (booking == null || !string.Equals(booking.PaymentStatus, BookingPaymentStatus.Pending, StringComparison.OrdinalIgnoreCase))
                return;

            _logger.LogWarning("Expiry job: Booking {BookingId} is still Pending — auto-cancelling.", bookingId);

            await _cancellationService.CancelBookingAsync(bookingId);
        }
    }
}