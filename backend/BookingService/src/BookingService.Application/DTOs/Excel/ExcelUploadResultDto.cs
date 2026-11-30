namespace BookingService.Application.DTOs.Excel
{
    public class ExcelUploadResultDto
    {
        public int TotalRows { get; set; }
        public int SuccessfulSeats { get; set; }
        public int FailedSeats { get; set; }
        public List<string> Errors { get; set; } = [];
        public List<Guid> AffectedBookingIds { get; set; } = [];
    }
}