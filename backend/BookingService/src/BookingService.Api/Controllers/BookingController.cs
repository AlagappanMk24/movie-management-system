using BookingService.Application.Abstractions.Documents;
using BookingService.Application.Abstractions.Services;
using BookingService.Application.DTOs.Analytics;
using BookingService.Application.DTOs.Excel;
using BookingService.Application.DTOs.Requests;
using BookingService.Application.DTOs.Responses;
using BookingService.Domain.Entities;
using BookingService.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Shared.Contracts.Common;
using System.Security.Claims;

namespace BookingService.Api.Controllers
{
    /// <summary>
    /// Controller responsible for managing booking transactions, seat reservations, PDF tickets, and analytics.
    /// </summary>
    [Route("api/booking")]
    [ApiController]
    public class BookingController(
        IBookingService bookingService,
        IBookingExcelService bookingExcelService,
        ITicketPdfService ticketPdfService,
        ILogger<BookingController> logger) : ControllerBase
    {
        #region Configuration Fields
        private readonly IBookingService _bookingService = bookingService;
        private readonly IBookingExcelService _bookingExcelService = bookingExcelService;
        private readonly ITicketPdfService _ticketPdfService = ticketPdfService;
        private readonly ILogger<BookingController> _logger = logger;
        #endregion

        #region Get Bookings
        /// <summary>
        /// Retrieves a list of all system bookings (Admin only).
        /// </summary>
        /// <response code="200">Returns the complete list of bookings.</response>
        /// <response code="401">Unauthorized if authentication token is missing or invalid.</response>
        /// <response code="403">Forbidden if the user lacks Admin privileges.</response>
        /// <response code="500">Internal server error.</response>
        [HttpGet]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(IEnumerable<Booking>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBookings()
        {
            var bookings = await _bookingService.GetBookingsAsync();

            return Ok(new
            {
                success = true,
                message = "Bookings retrieved successfully.",
                data = bookings
            });
        }
        #endregion

        #region Get Booking By ID
        /// <summary>
        /// Retrieves a specific booking record by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the booking.</param>
        /// <response code="200">Returns the matching booking entity.</response>
        /// <response code="404">Returned if the booking does not exist.</response>
        /// <response code="500">Internal server error.</response>
        [HttpGet("{id:guid}")]
        [Authorize]
        [ProducesResponseType(typeof(Booking), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBookingById(Guid id)
        {
            var booking = await _bookingService.GetBookingByIdAsync(id)
                ?? throw new KeyNotFoundException($"Booking with ID {id} was not found.");

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            var isOwner = Guid.TryParse(userIdClaim, out var currentUserId) && booking.UserId == currentUserId;

            if (!isOwner && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return Ok(new
            {
                success = true,
                message = "Booking retrieved successfully.",
                data = booking
            });
        }
        #endregion

        #region Get Bookings By User ID
        /// <summary>
        /// Retrieves all booking records associated with a specific user.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <response code="200">Returns the list of bookings for the user.</response>
        /// <response code="500">Internal server error.</response>
        [HttpGet("user/{userId:guid}")]
        [ProducesResponseType(typeof(ApiResponse<IEnumerable<BookingResponse>>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBookingsByUserId(Guid userId)
        {
            var bookings = await _bookingService.GetBookingsByUserIdAsync(userId);

            return Ok(new
            {
                success = true,
                message = "User bookings retrieved successfully.",
                data = bookings
            });
        }
        #endregion

        #region Get Bookings By Show ID
        /// <summary>
        /// Retrieves all bookings made for a specific movie show.
        /// </summary>
        /// <param name="showId">The show identifier.</param>
        /// <response code="200">Returns the list of bookings for the show.</response>
        /// <response code="500">Internal server error.</response>
        [HttpGet("show/{showId:guid}")]
        [ProducesResponseType(typeof(IEnumerable<Booking>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBookingsByShow(Guid showId)
        {
            var bookings = await _bookingService.GetBookingsByShowIdAsync(showId);

            return Ok(new
            {
                success = true,
                message = "Show bookings retrieved successfully.",
                data = bookings
            });
        }
        #endregion

        #region Get Bookings By Movie ID
        /// <summary>
        /// Retrieves all booking records associated with a specific movie.
        /// </summary>
        /// <param name="movieId">The movie identifier.</param>
        /// <response code="200">Returns the list of bookings for the movie.</response>
        /// <response code="500">Internal server error.</response>
        [HttpGet("movie/{movieId:guid}")]
        [ProducesResponseType(typeof(IEnumerable<Booking>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBookingsByMovie(Guid movieId)
        {
            var bookings = await _bookingService.GetBookingsByMovieIdAsync(movieId);

            return Ok(new
            {
                success = true,
                message = "Movie bookings retrieved successfully.",
                data = bookings
            });
        }
        #endregion

        #region Get Booked Seat Count By Show ID
        /// <summary>
        /// Gets the total count of seats booked for a given show.
        /// </summary>
        /// <param name="showId">The show identifier.</param>
        /// <response code="200">Returns the total booked seat count.</response>
        /// <response code="500">Internal server error.</response>
        [HttpGet("show/{showId:guid}/seatcount")]
        [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBookedSeatCount(Guid showId)
        {
            var count = await _bookingService.GetBookedSeatCountByShowAsync(showId);

            return Ok(new
            {
                success = true,
                message = "Seat count retrieved successfully.",
                data = new SeatCountResponse { ShowId = showId, BookedSeatCount = count }
            });
        }
        #endregion

        #region Get Booked Seats By Booking ID
        /// <summary>
        /// Retrieves the specific seat numbers assigned to a booking.
        /// </summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <response code="200">Returns a list of seat numbers.</response>
        /// <response code="500">Internal server error.</response>
        [HttpGet("{bookingId:guid}/seats")]
        [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBookedSeats(Guid bookingId)
        {
            var seats = await _bookingService.GetBookedSeatsAsync(bookingId);

            return Ok(new
            {
                success = true,
                message = "Booked seats retrieved successfully.",
                data = seats
            });
        }
        #endregion

        #region Movie Wise Collection Analytics
        /// <summary>
        /// Retrieves aggregated box-office collection revenue grouped by movie title.
        /// </summary>
        /// <response code="200">Returns the movie collection revenue list.</response>
        /// <response code="500">Internal server error.</response>
        [HttpGet("movie-collection")]
        [ProducesResponseType(typeof(List<MovieCollectionDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetMovieWiseCollection()
        {
            var collection = await _bookingService.GetMovieWiseCollectionAsync();

            return Ok(new
            {
                success = true,
                message = "Movie collection analytics retrieved successfully.",
                data = collection
            });
        }
        #endregion

        #region Create Booking
        /// <summary>
        /// Creates a new basic booking record.
        /// </summary>
        /// <param name="booking">The booking entity payload.</param>
        /// <response code="201">Returns the newly created booking record.</response>
        /// <response code="400">Returned if request validation fails.</response>
        /// <response code="500">Internal server error.</response>
        [HttpPost]
        [ProducesResponseType(typeof(Booking), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateBooking([FromBody] CreateBookingRequest request)
        {
            var created = await _bookingService.CreateBookingAsync(request);

            return CreatedAtAction(nameof(GetBookingById), new { id = created.Id },
                new ApiResponse<BookingResponse>
                {
                    Success = true,
                    Message = "Booking created successfully.",
                    Data = created
                });
        }
        #endregion

        #region Create Booking With Seats (Transactional)
        /// <summary>
        /// Creates a complete booking along with seat reservations and publishes a confirmation event.
        /// </summary>
        /// <param name="request">The booking request containing show, user, and seat details.</param>
        /// <response code="201">Returns the created booking identifier.</response>
        /// <response code="400">Returned if seat conflict occurs or request is invalid.</response>
        /// <response code="500">Internal server error.</response>
        [HttpPost("create-with-seats")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateBookingWithSeats([FromBody] CreateBookingWithSeatsRequest request)
        {
            var bookingResponse = await _bookingService.CreateBookingWithSeatsAsync(request);
            return StatusCode(StatusCodes.Status201Created, new ApiResponse<BookingResponse>
            {
                Success = true,
                Message = "Booking created successfully with seats.",
                Data = bookingResponse
            });
        }
        #endregion

        #region Bulk Book Seats (TVP)
        /// <summary>
        /// Bulk books and locks seats for an existing booking using Table-Valued Parameters.
        /// </summary>
        /// <param name="request">The bulk seat booking request object.</param>
        /// <response code="200">Seats successfully booked.</response>
        /// <response code="400">Returned if seats are already locked or booked.</response>
        /// <response code="500">Internal server error.</response>
        [HttpPost("bulk-seats")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> BulkBookSeats([FromBody] BulkSeatBookingRequest request)
        {
            var updatedBooking = await _bookingService.BulkBookSeatsAsync(
                request.BookingId,
                request.ShowId,
                request.SeatNos
            );

            return Ok(new
            {
                success = true,
                message = "Seats booked successfully using TVP.",
                Data = updatedBooking
            });
        }
        #endregion

        #region Upload Excel Seats
        /// <summary>
        /// Uploads an Excel spreadsheet to bulk-import and reserve seat allocations.
        /// </summary>
        /// <param name="file">The Excel file stream (.xlsx).</param>
        /// <response code="200">Seats successfully booked from the file.</response>
        /// <response code="400">Returned if file is missing, empty, or format is invalid.</response>
        /// <response code="500">Internal server error.</response>
        [HttpPost("upload-excel")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UploadExcel(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { success = false, message = "No file uploaded or file is empty." });
            }
            if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { success = false, message = "Only .xlsx files are allowed." });
            }

            using var stream = file.OpenReadStream();
            var result = await _bookingExcelService.UploadAndBulkInsertSeatsAsync(stream);

            return Ok(new ApiResponse<ExcelUploadResultDto>
            {
                Success = result.FailedSeats == 0,
                Message = result.FailedSeats == 0
                    ? "All seats booked successfully."
                    : $"{result.SuccessfulSeats} seats booked, {result.FailedSeats} failed.",
                Data = result
            });
        }
        #endregion

        #region Cancel Booking
        /// <summary>
        /// Cancels an existing booking by updating its status.
        /// </summary>
        /// <param name="id">The booking identifier.</param>
        /// <response code="200">Returns true if cancellation succeeded.</response>
        /// <response code="404">Returned if the booking was not found.</response>
        /// <response code="500">Internal server error.</response>
        [HttpPut("cancel/{id:guid}")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CancelBooking(Guid id)
        {
            var success = await _bookingService.CancelBookingAsync(id);
            if (!success)
            {
                return NotFound(new { success = false, message = $"Booking with ID {id} not found." });
            }
            return Ok(new
            {
                success = true,
                message = "Booking cancelled successfully."
            });
        }
        #endregion

        #region Update Booking Status
        /// <summary>
        /// Updates the payment or operational status of a booking. (Admin only)
        /// </summary>
        /// <param name="id">The booking identifier.</param>
        /// <param name="request">The new status and optional reason.</param>
        /// <response code="200">Returns the updated booking details.</response>
        /// <response code="400">Returned if the status is invalid or transition is not allowed.</response>
        /// <response code="404">Returned if the booking was not found.</response>
        /// <response code="500">Internal server error.</response>
        [HttpPut("status/{id:guid}")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateBookingStatus(Guid id, [FromBody] UpdateBookingStatusRequest request)
        {
            var updated = await _bookingService.UpdateBookingStatusAsync(id, request.PaymentStatus, request.Reason);

            return Ok(new ApiResponse<BookingResponse>
            {
                Success = true,
                Message = $"Booking status updated to '{request.PaymentStatus}' successfully.",
                Data = updated
            });
        }
        #endregion

        #region Download Ticket PDF
        /// <summary>
        /// Generates and downloads the PDF ticket document for a specific booking.
        /// </summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <response code="200">Returns the PDF file binary stream.</response>
        /// <response code="404">Returned if booking or related assets were not found.</response>
        /// <response code="500">Internal server error.</response>
        [HttpGet("download/{bookingId:guid}")]
        [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [Authorize]
        public async Task<IActionResult> DownloadTicket(Guid bookingId)
        {
            // 1. Fetch booking to validate ownership and state
            var booking = await _bookingService.GetBookingByIdAsync(bookingId);
            if (booking == null)
            {
                return NotFound(new { success = false, message = $"Booking with ID {bookingId} was not found." });
            }

            // 2. Verify ownership (or Admin)
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            var isOwner = Guid.TryParse(userIdClaim, out var currentUserId) && booking.UserId == currentUserId;

            if (!isOwner && !User.IsInRole("Admin"))
            {
                _logger.LogWarning("User attempted to download ticket for booking {BookingId} they don't own.", bookingId);
                return Forbid();
            }

            // 3. Only allow download for successful payment statuses
            var downloadableStatuses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    BookingPaymentStatus.Completed,
                    BookingPaymentStatus.Paid
                };

            var downloadable = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                BookingPaymentStatus.Completed,
                BookingPaymentStatus.Paid
            };

            if (!downloadable.Contains(booking.PaymentStatus))
                throw new InvalidOperationException(
                    $"Ticket cannot be downloaded for a booking with status '{booking.PaymentStatus}'.");

            // 4. Generate PDF
            var ticket = await _ticketPdfService.BuildTicketPdfModelAsync(bookingId);
            var pdfBytes = _ticketPdfService.GenerateTicketPdf(ticket);

            return File(
                pdfBytes,
                "application/pdf",
                $"Ticket_{bookingId}.pdf"
            );
        }
        #endregion

        #region Get QR Code Image
        /// <summary>
        /// Generates and returns a PNG QR code image for a booking ticket.
        /// </summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <response code="200">Returns the PNG image stream.</response>
        /// <response code="404">Returned if booking was not found.</response>
        /// <response code="500">Internal server error.</response>
        [HttpGet("qr/{bookingId:guid}")]
        [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [Authorize]
        public async Task<IActionResult> GetQrCode(Guid bookingId)
        {
            var booking = await _bookingService.GetBookingByIdAsync(bookingId);
            if (booking == null)
            {
                return NotFound(new { success = false, message = $"Booking with ID {bookingId} was not found." });
            }

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            var isOwner = Guid.TryParse(userIdClaim, out var currentUserId) && booking.UserId == currentUserId;

            if (!isOwner && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            var validStatuses = new[] { "Completed", "Paid" };
            if (!validStatuses.Contains(booking.PaymentStatus, StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    success = false,
                    message = $"QR code is only available for confirmed bookings. Current status: '{booking.PaymentStatus}'."
                });
            }

            var ticket = await _ticketPdfService.BuildTicketPdfModelAsync(bookingId);

            return File(ticket.QrCodeImage, "image/png", $"QR_{bookingId}.png");
        }
        #endregion
    }
}