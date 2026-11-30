using BookingService.Application.Abstractions.Messaging;
using BookingService.Application.Abstractions.Persistence;
using BookingService.Application.Abstractions.Services;
using BookingService.Domain.Enums;
using Microsoft.Extensions.Logging;
using Shared.Contracts.Events;

namespace BookingService.Application.Services
{
    public class BookingCancellationService(
        IBookingRepository bookingRepository,
        IBookingSeatRepository seatRepository,
        IMicroServiceGateway gateway,
        IMessageBusClient messageBusClient,
        ILogger<BookingCancellationService> logger) : IBookingCancellationService
    {
        private readonly IBookingRepository _bookingRepository = bookingRepository;
        private readonly IBookingSeatRepository _seatRepository = seatRepository;
        private readonly IMicroServiceGateway _gateway = gateway;
        private readonly IMessageBusClient _messageBusClient = messageBusClient;
        private readonly ILogger<BookingCancellationService> _logger = logger;

        /// <inheritdoc />

        public async Task<bool> CancelBookingAsync(Guid bookingId)
        {
            var booking = await _bookingRepository.GetBookingByIdAsync(bookingId);
            if (booking == null) return false;

            // Idempotent – already cancelled
            if (booking.PaymentStatus.Equals(BookingPaymentStatus.Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation("Booking {BookingId} is already cancelled.", bookingId);
                return true;
            }

            // 1. Soft-delete all seats belonging to this booking
            var releasedSeats = await _seatRepository.GetBookedSeatsByBookingIdAsync(bookingId);
            await _seatRepository.SoftDeleteSeatsByBookingIdAsync(bookingId);

            // 2. Update booking status
            booking.PaymentStatus = BookingPaymentStatus.Cancelled;
            booking.Modified = DateTime.UtcNow;
            await _bookingRepository.UpdateBookingAsync(booking);

            // 3. Publish domain event (best-effort – do not fail the cancellation if MQ is down)
            try
            {
                var showDetails = await _gateway.GetShowDetailsAsync(booking.ShowId);
                var movie = await _gateway.GetMovieAsync(showDetails.MovieId);
                var showTime = TimeSpan.TryParse(showDetails.ShowTime, out var ts) ? ts : TimeSpan.Zero;

                var eventMessage = new BookingCancelled
                {
                    BookingId = booking.Id,
                    ShowId = booking.ShowId,
                    UserId = booking.UserId,
                    Title = movie.Title,
                    ShowTime = showTime,
                    CancelledSeatCount = releasedSeats.Count,
                    ReleasedSeats = SeatSorter.SortSeats(releasedSeats),
                    CancelledAt = DateTime.UtcNow
                };

                await _messageBusClient.PublishBookingCancelledAsync(eventMessage);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Booking {BookingId} cancelled but MQ publish failed.", booking.Id);
            }

            return true;
        }
    }
}