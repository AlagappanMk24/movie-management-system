using BookingService.Application.DTOs.Excel;
using BookingService.Domain.Entities;
using System.Data;

namespace BookingService.Application.Abstractions.Persistence
{
    /// <summary>
    /// Defines repository operations for seat reservations and bulk insertions.
    /// </summary>
    public interface IBookingSeatRepository
    {
        /// <summary>
        /// Bulk inserts booked seats using SQL Table-Valued Parameters.
        /// </summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="showId">The show identifier.</param>
        /// <param name="seats">The list of seat TVP DTO records.</param>
        Task BulkInsertSeatsAsync(Guid bookingId, Guid showId, List<BookingSeatTvpDto> seats);

        /// <summary>
        /// Retrieves a list of booked seat numbers associated with a specific booking identifier.
        /// </summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>A list of seat numbers as strings.</returns>
        Task<List<string>> GetBookedSeatsByBookingIdAsync(Guid bookingId);
        /// <summary>
        /// Retrieves the set of seat numbers currently occupied for a specific show.
        /// </summary>
        /// <param name="showId">The show identifier.</param>
        /// <returns>A set of occupied seat numbers for the show.</returns>
        Task<HashSet<string>> GetOccupiedSeatNosAsync(Guid showId);

        /// <summary>
        /// Retrieves all seat assignment records associated with a specific booking identifier.
        /// </summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>A list of <see cref="BookingSeat"/> entities for the booking.</returns>
        Task<List<BookingSeat>> GetSeatsByBookingIdAsync(Guid bookingId);

        /// <summary>
        /// Inserts seat records for a booking within an existing database connection and transaction.
        /// </summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="showId">The show identifier.</param>
        /// <param name="seats">The collection of <see cref="BookingSeat"/> records to insert.</param>
        /// <param name="conn">The active database connection.</param>
        /// <param name="tx">The active database transaction.</param>
        /// <returns>A task representing the asynchronous insert operation.</returns>
        Task InsertSeatsAsync(Guid bookingId, Guid showId, IEnumerable<BookingSeat> seats, IDbConnection conn, IDbTransaction tx);

        /// <summary>
        /// Marks all seat assignments for a booking as soft-deleted so the seats become available again.
        /// </summary>
        /// <param name="bookingId">The booking identifier whose seats should be released.</param>
        /// <returns>A task representing the asynchronous soft-delete operation.</returns>
        Task SoftDeleteSeatsByBookingIdAsync(Guid bookingId);
    }
}