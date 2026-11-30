using System.ComponentModel.DataAnnotations;

namespace BookingService.Application.DTOs.Requests
{
    public class UpdateBookingStatusRequest
    {
        [Required, StringLength(100)]
        public string PaymentStatus { get; set; } = string.Empty;

        /// <summary>Optional reason for the status change (for audit / email).</summary>
        [StringLength(500)]
        public string? Reason { get; set; }
    }
}