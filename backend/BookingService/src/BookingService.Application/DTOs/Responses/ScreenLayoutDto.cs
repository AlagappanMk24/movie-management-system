namespace BookingService.Application.DTOs.Responses
{
    public class ScreenLayoutDto
    {
        public Guid ShowId { get; set; }
        public Guid ScreenId { get; set; }
        public int Rows { get; set; }
        public int SeatsPerRow { get; set; }  // e.g. 10 → A1..A10, B1..B10
        public int TotalSeats { get; set; }

        // ✅ Add this property
        public List<string> SeatNumbers { get; set; } = [];
    }
}