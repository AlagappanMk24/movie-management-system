namespace BookingService.Application.Abstractions.Jobs
{
    public interface IBookingExpiryJob
    {
        /// <summary>
        /// Schedules a job to auto-cancel the booking after the given delay if it's still Pending.
        /// </summary>
        void ScheduleExpiry(Guid bookingId, TimeSpan delay);

        /// <summary>
        /// The job body executed by Hangfire — checks status and cancels if still Pending.
        /// </summary>
        Task CheckAndCancelIfPendingAsync(Guid bookingId);
    }
}