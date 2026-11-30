using BookingService.Application.Abstractions.Caching;
using BookingService.Application.Abstractions.Jobs;
using BookingService.Application.Abstractions.Messaging;
using BookingService.Application.Abstractions.Persistence;
using BookingService.Application.Abstractions.Services;
using BookingService.Application.DTOs.Analytics;
using BookingService.Application.DTOs.Excel;
using BookingService.Application.DTOs.Requests;
using BookingService.Application.DTOs.Responses;
using BookingService.Domain.Entities;
using BookingService.Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Shared.Contracts.Events;
using System.Data;

namespace BookingService.Application.Services
{
    /// <inheritdoc />
    public class BookingService(
        IBookingRepository bookingRepository,
        IBookingSeatRepository seatRepository,
        IMicroServiceGateway gateway,
        IMessageBusClient messageBusClient,
        ICacheService cache,
         IBookingCancellationService cancellationService,
            IBookingExpiryJob expiryJob,
        ILogger<BookingService> logger) : IBookingService
    {
        private readonly IBookingRepository _bookingRepository = bookingRepository;
        private readonly IBookingSeatRepository _seatRepository = seatRepository;
        private readonly IMicroServiceGateway _gateway = gateway;
        private readonly IMessageBusClient _messageBusClient = messageBusClient;
        private readonly ICacheService _cache = cache;
        private readonly IBookingCancellationService _cancellationService = cancellationService;
        private readonly IBookingExpiryJob _expiryJob = expiryJob;
        private readonly ILogger<BookingService> _logger = logger;

        /// <inheritdoc />
        public async Task<IEnumerable<BookingResponse>> GetBookingsAsync()
        {
            _logger.LogInformation("Fetching all bookings.");
            var bookings = await _cache.GetOrSetAsync(
                "all_bookings",
                () => _bookingRepository.GetBookingAsync(),
                TimeSpan.FromMinutes(10)) ?? [];

            return bookings.ToResponses();
        }

        /// <inheritdoc />
        public async Task<BookingResponse?> GetBookingByIdAsync(Guid bookingId)
        {
            var booking = await _cache.GetOrSetAsync(
                $"booking_{bookingId}",
                () => _bookingRepository.GetBookingByIdAsync(bookingId),
                TimeSpan.FromMinutes(10));

            return booking?.ToResponse();
        }

        /// <inheritdoc />
        public async Task<IEnumerable<BookingResponse>> GetBookingsByUserIdAsync(Guid userId) =>
            (await _bookingRepository.GetBookingByUserIdAsync(userId)).ToResponses();

        /// <inheritdoc />
        public async Task<IEnumerable<BookingResponse>> GetBookingsByShowIdAsync(Guid showId) =>
         (await _bookingRepository.GetBookingByShowIdAsync(showId)).ToResponses();

        /// <inheritdoc />
        public async Task<IEnumerable<BookingResponse>> GetBookingsByMovieIdAsync(Guid movieId)
        {
            var shows = await _gateway.GetShowsByMovieIdAsync(movieId);
            if (shows.Count == 0)
                return [];

            var bookings = new List<Booking>();
            foreach (var show in shows)
            {
                var showBookings = await _bookingRepository.GetBookingByShowIdAsync(show.ShowId);
                bookings.AddRange(showBookings);
            }

            return bookings.ToResponses();
        }

        /// <inheritdoc />
        public async Task<int> GetBookedSeatCountByShowAsync(Guid showId) =>
            await _bookingRepository.GetBookedSeatCountByShowAsync(showId);

        /// <inheritdoc />
        public async Task<List<string>> GetBookedSeatsAsync(Guid bookingId) =>
            await _seatRepository.GetBookedSeatsByBookingIdAsync(bookingId);

        /// <inheritdoc />
        public async Task<BookingResponse> CreateBookingAsync(CreateBookingRequest request)
        {
            // 1. Validate
            if (!await _gateway.UserExists(request.UserId))
                throw new InvalidOperationException($"User {request.UserId} does not exist.");
            if (!await _gateway.GetShow(request.ShowId))
                throw new InvalidOperationException($"Show {request.ShowId} does not exist.");

            // 2. Fetch metadata
            var showDetails = await _gateway.GetShowDetailsAsync(request.ShowId);
            var movie = await _gateway.GetMovieAsync(showDetails.MovieId);
            var layout = await _gateway.GetScreenLayoutAsync(request.ShowId);

            // 3. Figure out which seats to allocate
            var occupied = await _seatRepository.GetOccupiedSeatNosAsync(request.ShowId);
            var seats = AllocateSeats(layout, occupied, request.SeatCount);
            if (seats.Count < request.SeatCount)
                throw new InvalidOperationException(
                    $"Only {seats.Count} seat(s) available, requested {request.SeatCount}.");

            // 4. Redis-lock each picked seat (prevents race window before DB commit)
            var locked = new List<string>();
            try
            {
                foreach (var seatNo in seats)
                {
                    if (!await _cache.TryLockSeatAsync(request.ShowId, seatNo, TimeSpan.FromSeconds(100)))
                        throw new InvalidOperationException($"Seat {seatNo} was just taken. Please retry.");
                    locked.Add(seatNo);
                }

                // 5. Persist Bookings + BookingSeats atomically
                var now = DateTime.UtcNow;
                var booking = new Booking
                {
                    UserId = request.UserId,
                    ShowId = request.ShowId,
                    SeatCount = seats.Count,
                    PaymentMethod = request.PaymentMethod,
                    PaymentStatus = BookingStatus.Pending,
                    TotalAmount = seats.Count * showDetails.Price,
                    Created = now,
                    Modified = now
                };

                var created = await _bookingRepository.CreateBookingWithSeatsAsync(
                    booking,
                    seats.Select(s => new BookingSeat
                    {
                        ShowId = request.ShowId,
                        SeatNo = s,
                        Price = showDetails.Price,
                        Created = now,
                        Modified = now
                    }).ToList());

                _expiryJob.ScheduleExpiry(created.Id, TimeSpan.FromMinutes(2));

                // 6. Publish event (booking is already committed → MQ failure must not 500)
                //try
                //{
                //    var showTime = TimeSpan.TryParse(showDetails.ShowTime, out var ts) ? ts : TimeSpan.Zero;
                //    await PublishBookingEventAsync(created, movie.Title, showTime);
                //}
                //catch (Exception ex)
                //{
                //    _logger.LogError(ex, "Booking {BookingId} created but MQ publish failed.", created.Id);
                //}

                // 7. Return booking WITH its seats
                var bookedSeats = await _seatRepository.GetSeatsByBookingIdAsync(created.Id);
                return created.ToResponse(bookedSeats);
            }
            catch
            {
                // Release any locks we took — otherwise the seats are stuck for 100s
                foreach (var seat in locked)
                    await _cache.ReleaseSeatLockAsync(request.ShowId, seat);
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<BookingResponse> CreateBookingWithSeatsAsync(CreateBookingWithSeatsRequest request)
        {
            // Remove any duplicate seat numbers from the request
            var distinctSeats = request.SeatNos.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (distinctSeats.Count != request.SeatNos.Count)
            {
                throw new InvalidOperationException("Duplicate seat numbers are not allowed in the same request.");
            }

            // 1. Get show details (price, movie, time, etc.)
            var showDetails = await _gateway.GetShowDetailsAsync(request.ShowId);

            // 2. Get the screen layout to check if the requested seats actually exist
            var layout = await _gateway.GetScreenLayoutAsync(request.ShowId);
            var validSeats = layout.SeatNumbers.ToHashSet(StringComparer.OrdinalIgnoreCase);

            // Find any seat numbers that are not valid for this screen
            var invalidSeats = request.SeatNos.Where(s => !validSeats.Contains(s)).ToList();
            if (invalidSeats.Any())
            {
                throw new InvalidOperationException(
                    $"Invalid seat number(s): {string.Join(", ", invalidSeats)}. Please select valid seats.");
            }

            // 3. Check if any of the requested seats are already booked in the database
            var occupied = await _seatRepository.GetOccupiedSeatNosAsync(request.ShowId);
            var alreadyBooked = request.SeatNos.Where(s => occupied.Contains(s)).ToList();

            if (alreadyBooked.Any())
            {
                throw new InvalidOperationException($"Seats {string.Join(", ", alreadyBooked)} are already reserved or occupied.");
            }

            // 4. Try to lock all requested seats in Redis (to prevent double booking)
            var locked = new List<string>();
            try
            {
                foreach (var seatNo in request.SeatNos)
                {
                    // Attempt to lock the seat for 100 seconds
                    if (!await _cache.TryLockSeatAsync(request.ShowId, seatNo, TimeSpan.FromSeconds(100)))
                    {
                        // If locking fails, release all seats we already locked in this request
                        foreach (var lockedSeat in locked)
                            await _cache.ReleaseSeatLockAsync(request.ShowId, lockedSeat);

                        throw new InvalidOperationException($"Seat {seatNo} is currently being booked by another user. Please try again.");
                    }
                    // Keep track of successfully locked seats
                    locked.Add(seatNo);
                }

                // 5. Create the booking and booking seats in a single database transaction
                var now = DateTime.UtcNow;
                var booking = new Booking
                {
                    ShowId = request.ShowId,
                    UserId = request.UserId,
                    SeatCount = request.SeatNos.Count,
                    TotalAmount = request.SeatNos.Count * showDetails.Price,
                    PaymentStatus = BookingStatus.Pending,
                    PaymentMethod = "UPI",
                    Created = DateTime.Now,
                    Modified = DateTime.Now
                };

                var createdBooking = await _bookingRepository.CreateBookingWithSeatsAsync(
                     booking,
                     request.SeatNos.Select(no => new BookingSeat
                     {
                         ShowId = request.ShowId,
                         SeatNo = no,
                         Price = showDetails.Price,
                         Created = now,
                         Modified = now
                     }).ToList());

                //_expiryJob.ScheduleExpiry(createdBooking.Id, TimeSpan.FromMinutes(15));
                _expiryJob.ScheduleExpiry(createdBooking.Id, TimeSpan.FromMinutes(2));

                // 6. Publish a "BookingConfirmed" event so other services (like EmailService) can react
                var movie = await _gateway.GetMovieAsync(showDetails.MovieId);
                var parsedShowTime = TimeSpan.TryParse(showDetails.ShowTime, out var ts) ? ts : TimeSpan.Zero;

                //await PublishBookingEventAsync(createdBooking, movie.Title, parsedShowTime);

                // After publishing event, fetch and return the full booking response
                var bookedSeats = await _seatRepository.GetSeatsByBookingIdAsync(createdBooking.Id);
                return createdBooking.ToResponse(bookedSeats);
            }
            catch (Exception ex)
            {
                // If anything fails, release all the locks we took
                foreach (var seat in locked)
                    await _cache.ReleaseSeatLockAsync(request.ShowId, seat);

                // Special handling for database unique constraint violation (race condition)
                if (ex is SqlException sqlEx && sqlEx.Number == 2601)
                {
                    throw new InvalidOperationException("One or more selected seats were just booked by another user. Please choose different seats.");
                }
                // Re-throw any other exception
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<BookingResponse> BulkBookSeatsAsync(Guid bookingId, Guid showId, List<string> seatNos)
        {
            // 1. Validate booking exists
            var booking = await _bookingRepository.GetBookingByIdAsync(bookingId)
                ?? throw new KeyNotFoundException($"Booking {bookingId} not found.");

            // 2. Validate Duplicate Seats in request
            var distinctSeats = seatNos.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (distinctSeats.Count != seatNos.Count)
            {
                throw new InvalidOperationException("Duplicate seat numbers are not allowed in the same request.");
            }

            // 3. Validate seat numbers against Screen Layout
            var layout = await _gateway.GetScreenLayoutAsync(showId);
            var validSeats = layout.SeatNumbers.ToHashSet(StringComparer.OrdinalIgnoreCase);

            var invalidSeats = seatNos.Where(s => !validSeats.Contains(s)).ToList();
            if (invalidSeats.Any())
            {
                throw new InvalidOperationException($"Invalid seat number(s): {string.Join(", ", invalidSeats)}. Please select valid seats.");
            }

            // 4. FAIL FAST: Check if any requested seat is ALREADY booked in the DB
            var occupied = await _seatRepository.GetOccupiedSeatNosAsync(showId);
            var alreadyBooked = seatNos.Where(s => occupied.Contains(s)).ToList();

            if (alreadyBooked.Any())
            {
                throw new InvalidOperationException($"Seat(s) {string.Join(", ", alreadyBooked)} are already reserved or occupied.");
            }

            // 5. Lock all seats in Redis
            var locked = new List<string>();
            try
            {
                foreach (var seatNo in seatNos)
                {
                    if (!await _cache.TryLockSeatAsync(showId, seatNo, TimeSpan.FromSeconds(100)))
                    {
                        foreach (var lockedSeat in locked)
                            await _cache.ReleaseSeatLockAsync(showId, lockedSeat);

                        throw new InvalidOperationException($"Seat {seatNo} is currently being booked by another user. Please try again.");
                    }
                    locked.Add(seatNo);
                }

                // 6. Insert seats using TVP
                var showDetails = await _gateway.GetShowDetailsAsync(showId);
                var seats = seatNos.Select(no => new BookingSeatTvpDto
                {
                    SeatNo = no,
                    Price = showDetails.Price
                }).ToList();

                await _seatRepository.BulkInsertSeatsAsync(bookingId, showId, seats);

                // 7. Update SeatCount and TotalAmount
                booking.SeatCount += seatNos.Count;
                booking.TotalAmount += seatNos.Count * showDetails.Price;
                booking.Modified = DateTime.UtcNow;
                await _bookingRepository.UpdateBookingAsync(booking);

                // 8. Fetch ALL seats (existing + new) from DB
                var allSeats = await _seatRepository.GetBookedSeatsByBookingIdAsync(bookingId);

                var sortedAllSeats = SeatSorter.SortSeats(allSeats);
                var sortedAddedSeats = SeatSorter.SortSeats(seatNos);

                // 9. Publish event with AllSeats
                var movie = await _gateway.GetMovieAsync(showDetails.MovieId);
                var parsedShowTime = TimeSpan.TryParse(showDetails.ShowTime, out var ts) ? ts : TimeSpan.Zero;

                var eventMessage = new SeatsAddedToBooking
                {
                    BookingId = booking.Id,
                    ShowId = booking.ShowId,
                    UserId = booking.UserId,
                    Title = movie.Title,
                    ShowTime = parsedShowTime,
                    TotalSeatCount = booking.SeatCount,
                    AddedSeats = sortedAddedSeats,
                    AllSeats = sortedAllSeats
                };

                _logger.LogInformation("Publishing SeatsAddedToBooking event for BookingId: {BookingId}", eventMessage.BookingId);
                await _messageBusClient.PublishSeatsAddedToBookingAsync(eventMessage);

                var bookedSeats = await _seatRepository.GetSeatsByBookingIdAsync(bookingId);
                return booking.ToResponse(bookedSeats);
            }
            catch(Exception ex)
            {
                // Release all locks on failure
                foreach (var seat in locked)
                    await _cache.ReleaseSeatLockAsync(showId, seat);

                // Catch DB unique constraint violation as a fallback (Race condition)
                if (ex is Microsoft.Data.SqlClient.SqlException sqlEx && sqlEx.Number == 2601)
                {
                    throw new InvalidOperationException("One or more selected seats were just booked by another user. Please choose different seats.");
                }
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<bool> CancelBookingAsync(Guid bookingId) =>
            await _cancellationService.CancelBookingAsync(bookingId);

        /// <inheritdoc />
        public async Task<BookingResponse> UpdateBookingStatusAsync(Guid bookingId, string newStatus, string? reason = null)
        {
            // 1. Validate booking exists
            var booking = await _bookingRepository.GetBookingByIdAsync(bookingId);
            if (booking == null)
                throw new KeyNotFoundException($"Booking {bookingId} not found.");

            // 2. Validate status is known
            if (!BookingStatus.Allowed.Contains(newStatus))
            {
                throw new InvalidOperationException(
                    $"Invalid status '{newStatus}'. Allowed values: {string.Join(", ", BookingStatus.Allowed)}.");
            }

            var oldStatus = booking.PaymentStatus ?? BookingStatus.Pending;

            // 3. If status unchanged → no-op (idempotent)
            if (string.Equals(oldStatus, newStatus, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation("Booking {BookingId} status already '{Status}', no change needed.",
                    bookingId, newStatus);
                return booking.ToResponse(await _seatRepository.GetSeatsByBookingIdAsync(bookingId));
            }

            // 4. Validate transition
            if (!BookingStatus.AllowedTransitions.TryGetValue(oldStatus, out var allowed)
                || !allowed.Contains(newStatus))
            {
                throw new InvalidOperationException(
                    $"Cannot change status from '{oldStatus}' to '{newStatus}'.");
            }

            // 5. If new status = Cancelled → release seats so they're re-bookable
            if (string.Equals(newStatus, BookingStatus.Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                await _seatRepository.SoftDeleteSeatsByBookingIdAsync(bookingId);
                _logger.LogInformation("Released all seats for Booking {BookingId} (cancelled).", bookingId);
            }

            // 6. Persist status change
            booking.PaymentStatus = newStatus;
            booking.Modified = DateTime.UtcNow;
            await _bookingRepository.UpdateBookingAsync(booking);

            // 7. If new status = Completed/Paid → publish BookingConfirmed event
            if (string.Equals(newStatus, BookingStatus.Completed, StringComparison.OrdinalIgnoreCase)
             || string.Equals(newStatus, BookingStatus.Paid, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var showDetails = await _gateway.GetShowDetailsAsync(booking.ShowId);
                    var movie = await _gateway.GetMovieAsync(showDetails.MovieId);
                    var showTime = TimeSpan.TryParse(showDetails.ShowTime, out var ts) ? ts : TimeSpan.Zero;

                    await PublishBookingEventAsync(booking, movie.Title, showTime);  // Publish BookingConfirmed
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Booking {BookingId} status updated to {Status} but BookingConfirmed publish failed.",
                        booking.Id, newStatus);
                }
            }

            // 8. Publish BookingStatusChanged event (for all transitions)
            try
            {
                var showDetails = await _gateway.GetShowDetailsAsync(booking.ShowId);
                var movie = await _gateway.GetMovieAsync(showDetails.MovieId);
                var showTime = TimeSpan.TryParse(showDetails.ShowTime, out var ts) ? ts : TimeSpan.Zero;

                var eventMessage = new BookingStatusChanged
                {
                    BookingId = booking.Id,
                    ShowId = booking.ShowId,
                    UserId = booking.UserId,
                    Title = movie.Title,
                    ShowTime = showTime,
                    OldStatus = oldStatus,
                    NewStatus = newStatus,
                    Reason = reason,
                    ChangedAt = DateTime.UtcNow
                };

                _logger.LogInformation("Publishing BookingStatusChanged event for BookingId: {BookingId}", booking.Id);
                await _messageBusClient.PublishBookingStatusChangedAsync(eventMessage);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Booking {BookingId} status updated but BookingStatusChanged publish failed.", booking.Id);
            }

            // 9. Return updated booking with seats
            var seats = await _seatRepository.GetSeatsByBookingIdAsync(bookingId);
            return booking.ToResponse(seats);
        }

        /// <inheritdoc />
        public async Task<List<MovieCollectionDto>> GetMovieWiseCollectionAsync()
        {
            const string cacheKey = "movie_collection";
            return await _cache.GetOrSetAsync(cacheKey, async () =>
            {
                var bookings = await _bookingRepository.GetCompletedBookingsAsync();
                var result = new Dictionary<string, int>();

                foreach (var booking in bookings)
                {
                    try
                    {
                        var showDetails = await _gateway.GetShowDetailsAsync(booking.ShowId);
                        var movie = await _gateway.GetMovieAsync(showDetails.MovieId);

                        if (movie == null)
                            continue;

                        if (result.ContainsKey(movie.Title))
                            result[movie.Title] += booking.TotalAmount;
                        else
                            result[movie.Title] = booking.TotalAmount;
                    }
                    catch
                    {
                        continue;
                    }
                }

                return result.Select(kvp => new MovieCollectionDto
                {
                    Title = kvp.Key,
                    MovieCollection = kvp.Value
                })
                .OrderByDescending(x => x.MovieCollection)
                .ToList();
            }, TimeSpan.FromMinutes(10)) ?? [];
        }
        private static List<string> AllocateSeats(ScreenLayoutDto layout, HashSet<string> occupied, int count)
        {
            var result = new List<string>(count);
            for (var r = 0; r < layout.Rows && result.Count < count; r++)
            {
                var rowLabel = ((char)('A' + r)).ToString();
                for (var c = 1; c <= layout.SeatsPerRow && result.Count < count; c++)
                {
                    var seatNo = $"{rowLabel}{c}";
                    if (!occupied.Contains(seatNo))
                        result.Add(seatNo);
                }
            }
            return result;
        }
        private async Task PublishBookingEventAsync(Booking booking, string movieTitle, TimeSpan showTime)
        {
            var eventMessage = new BookingConfirmed
            {
                BookingId = booking.Id,
                ShowId = booking.ShowId,
                SeatCount = booking.SeatCount,
                Title = movieTitle,
                ShowTime = showTime,
                UserId = booking.UserId
            };

            _logger.LogInformation("Publishing booking confirmed event for BookingId: {BookingId}", eventMessage.BookingId);
            await _messageBusClient.PublishConfirmedBookingAsync(eventMessage);
        }
    }
}