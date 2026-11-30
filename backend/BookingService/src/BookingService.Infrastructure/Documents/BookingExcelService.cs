using BookingService.Application.Abstractions.Caching;
using BookingService.Application.Abstractions.Documents;
using BookingService.Application.Abstractions.Messaging;
using BookingService.Application.Abstractions.Persistence;
using BookingService.Application.Abstractions.Services;
using BookingService.Application.DTOs.Excel;
using BookingService.Domain.Entities;
using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using Shared.Contracts.Events;

namespace BookingService.Infrastructure.Documents
{
    public class BookingExcelService(
        IBookingRepository bookingRepository,
        IBookingSeatRepository seatRepository,
        IMicroServiceGateway gateway,
        ICacheService cache,
        IMessageBusClient messageBusClient,
        ILogger<BookingExcelService> logger) : IBookingExcelService
    {
        public async Task<ExcelUploadResultDto> UploadAndBulkInsertSeatsAsync(Stream fileStream)
        {
            var result = new ExcelUploadResultDto();

            using var workbook = new XLWorkbook(fileStream);
            var worksheet = workbook.Worksheet(1);

            // Skip header row, iterate rows
            var rows = worksheet.RowsUsed().Skip(1).ToList();
            result.TotalRows = rows.Count;

            if (rows.Count == 0)
            {
                result.Errors.Add("The uploaded Excel file is empty or only contains headers.");
                return result;
            }

            // Parse and group by BookingId + ShowId
            var parsedRows = new List<BookingSeatExcelDto>();
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var rowNumber = i + 2; // Excel row number (1-based, +1 for header)

                try
                {
                    var bookingId = Guid.Parse(row.Cell(1).GetString().Trim());
                    var showId = Guid.Parse(row.Cell(2).GetString().Trim());
                    var seatNo = row.Cell(3).GetString().Trim().ToUpperInvariant();

                    if (string.IsNullOrEmpty(seatNo))
                    {
                        result.Errors.Add($"Row {rowNumber}: SeatNo is empty.");
                        continue;
                    }

                    parsedRows.Add(new BookingSeatExcelDto
                    {
                        BookingId = bookingId,
                        ShowId = showId,
                        SeatNo = seatNo
                    });
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"Row {rowNumber}: Invalid data - {ex.Message}");
                }
            }

            // Group by (BookingId, ShowId)
            var grouped = parsedRows.GroupBy(r => new { r.BookingId, r.ShowId });

            foreach (var group in grouped)
            {
                var bookingId = group.Key.BookingId;
                var showId = group.Key.ShowId;
                var seats = group.Select(r => r.SeatNo).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

                var locked = new List<string>();
                try
                {
                    // 1. Validate booking exists
                    var booking = await bookingRepository.GetBookingByIdAsync(bookingId);
                    if (booking == null)
                    {
                        result.Errors.Add($"BookingId {bookingId}: Not found.");
                        result.FailedSeats += seats.Count;
                        continue;
                    }

                    // 2. Validate show exists via layout
                    var layout = await gateway.GetScreenLayoutAsync(showId);
                    var validSeats = layout.SeatNumbers.ToHashSet(StringComparer.OrdinalIgnoreCase);

                    var invalidSeats = seats.Where(s => !validSeats.Contains(s)).ToList();
                    if (invalidSeats.Any())
                    {
                        result.Errors.Add($"BookingId {bookingId}: Invalid seats - {string.Join(", ", invalidSeats)}");
                        result.FailedSeats += invalidSeats.Count;
                        seats = seats.Except(invalidSeats).ToList();
                        if (!seats.Any()) continue;
                    }

                    // 3. Check DB already booked
                    var occupied = await seatRepository.GetOccupiedSeatNosAsync(showId);
                    var alreadyBooked = seats.Where(s => occupied.Contains(s)).ToList();
                    if (alreadyBooked.Any())
                    {
                        result.Errors.Add($"BookingId {bookingId}: Already booked seats - {string.Join(", ", alreadyBooked)}");
                        result.FailedSeats += alreadyBooked.Count;
                        seats = seats.Except(alreadyBooked).ToList();
                        if (!seats.Any()) continue;
                    }

                    // 4. Redis lock all seats
                    foreach (var seatNo in seats)
                    {
                        if (!await cache.TryLockSeatAsync(showId, seatNo, TimeSpan.FromSeconds(100)))
                        {
                            result.Errors.Add($"BookingId {bookingId}: Seat {seatNo} is currently being booked.");
                            result.FailedSeats++;
                            continue;
                        }
                        locked.Add(seatNo);
                    }

                    if (!locked.Any()) continue;

                    // 5. Get show details for price
                    var showDetails = await gateway.GetShowDetailsAsync(showId);

                    // 6. Bulk insert seats
                    var tvpSeats = locked.Select(s => new BookingSeatTvpDto { SeatNo = s, Price = showDetails.Price }).ToList();
                    await seatRepository.BulkInsertSeatsAsync(bookingId, showId, tvpSeats);

                    // 7. Update Booking.SeatCount and TotalAmount
                    booking.SeatCount += locked.Count;
                    booking.TotalAmount += locked.Count * showDetails.Price;
                    booking.Modified = DateTime.UtcNow;
                    await bookingRepository.UpdateBookingAsync(booking);

                    var allSeats = await seatRepository.GetBookedSeatsByBookingIdAsync(bookingId);

                    // 8. Publish event
                    var movie = await gateway.GetMovieAsync(showDetails.MovieId);
                    var parsedTime = TimeSpan.TryParse(showDetails.ShowTime, out var ts) ? ts : TimeSpan.Zero;

                    await messageBusClient.PublishSeatsAddedToBookingAsync(new SeatsAddedToBooking
                    {
                        BookingId = bookingId,
                        ShowId = showId,
                        UserId = booking.UserId,
                        Title = movie.Title,
                        ShowTime = parsedTime,
                        TotalSeatCount = booking.SeatCount,
                        AddedSeats = locked,
                        AllSeats = allSeats
                    });

                    result.SuccessfulSeats += locked.Count;
                    if (!result.AffectedBookingIds.Contains(bookingId))
                        result.AffectedBookingIds.Add(bookingId);

                    logger.LogInformation("Successfully added {Count} seats to BookingId {BookingId}.", locked.Count, bookingId);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error processing seats for BookingId {BookingId}.", bookingId);
                    result.Errors.Add($"BookingId {bookingId}: {ex.Message}");
                    result.FailedSeats += seats.Count;
                }
                finally
                {
                    // Release all locks
                    foreach (var seat in locked)
                        await cache.ReleaseSeatLockAsync(showId, seat);
                }
            }

            return result;
        }
    }
}