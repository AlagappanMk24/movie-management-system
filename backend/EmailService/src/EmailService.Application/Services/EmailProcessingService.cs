using EmailService.Application.Abstractions.Messaging;
using EmailService.Application.Abstractions.Services;
using Microsoft.Extensions.Logging;
using Shared.Contracts.Events;

namespace EmailService.Application.Services
{
    /// <inheritdoc />
    public class EmailProcessingService(
        IMicroServiceGateway gateway,
        IEmailSender emailSender,
        ILogger<EmailProcessingService> logger) : IEmailProcessingService
    {
        private readonly IMicroServiceGateway _gateway = gateway;
        private readonly IEmailSender _emailSender = emailSender;
        private readonly ILogger<EmailProcessingService> _logger = logger;

        /// <inheritdoc />
        public async Task ProcessBookingConfirmationAsync(BookingConfirmed bookingEvent)
        {
            _logger.LogInformation("Processing email confirmation for Booking ID: {BookingId}", bookingEvent.BookingId);

            // 1. Get the user details (username and email)
            var user = await _gateway.GetUserAsync(bookingEvent.UserId);
            if (user == null || string.IsNullOrEmpty(user.Email))
            {
                _logger.LogWarning("User or Email not found for User ID {UserId}", bookingEvent.UserId);
                return;
            }

            // 2. Download the ticket PDF from Booking Service
            var pdfBytes = await _gateway.DownloadTicketAsync(bookingEvent.BookingId);

            var userName = !string.IsNullOrWhiteSpace(user.UserName) ? user.UserName : "there";

            // 3. Build the email subject and body
            var subject = $"🎟️ Booking Confirmed – {bookingEvent.Title}";

            var body = $@"
        <!DOCTYPE html>
        <html>
        <head>
          <meta charset='UTF-8'>
          <meta name='viewport' content='width=device-width, initial-scale=1.0'>
          <style>
            body {{
              font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
              background-color: #f3f4f6;
              margin: 0;
              padding: 20px 0;
              color: #1f2937;
            }}
            .container {{
              max-width: 600px;
              margin: 0 auto;
              background: #ffffff;
              border-radius: 16px;
              overflow: hidden;
              box-shadow: 0 10px 25px rgba(0,0,0,0.05);
            }}
            .header {{
              background: linear-gradient(135deg, #4c1d95, #7c3aed);
              color: #ffffff;
              padding: 35px 20px;
              text-align: center;
            }}
            .header h1 {{
              margin: 0;
              font-size: 26px;
              font-weight: 600;
              letter-spacing: 0.5px;
            }}
            .header p {{
              margin: 10px 0 0;
              font-size: 15px;
              opacity: 0.9;
            }}
            .content {{
              padding: 35px 30px;
            }}
            .greeting {{
              font-size: 16px;
              margin-bottom: 15px;
            }}
            .ticket-card {{
              background-color: #ffffff;
              border: 1px solid #e5e7eb;
              border-radius: 12px;
              padding: 25px;
              margin: 25px 0;
              box-shadow: 0 4px 6px rgba(0,0,0,0.02);
            }}
            .ticket-row {{
              display: flex;
              justify-content: space-between;
              margin-bottom: 16px;
              font-size: 15px;
              line-height: 1.5;
              border-bottom: 1px solid #f3f4f6;
              padding-bottom: 12px;
            }}
            .ticket-row:last-child {{
              margin-bottom: 0;
              border-bottom: none;
              padding-bottom: 0;
            }}
            .label {{
              color: #6b7280;
              font-weight: 500;
              width: 140px;
              flex-shrink: 0;
            }}
            .value {{
              font-weight: 600;
              color: #111827;
              text-align: right;
              flex-grow: 1;
            }}
            .seat-badge {{
              display: inline-block;
              background-color: #f5f3ff;
              color: #6d28d9;
              border: 1px solid #ddd6fe;
              padding: 4px 10px;
              border-radius: 6px;
              font-size: 13px;
              font-weight: 600;
              margin: 2px;
            }}
            .footer {{
              background-color: #f9fafb;
              text-align: center;
              padding: 25px;
              font-size: 13px;
              color: #6b7280;
              line-height: 1.6;
              border-top: 1px solid #e5e7eb;
            }}
          </style>
        </head>
        <body>
          <div class='container'>
            <!-- Header -->
            <div class='header'>
              <h1>Booking Confirmed!</h1>
              <p>Your tickets are ready</p>
            </div>

            <!-- Content -->
            <div class='content'>
              <p class='greeting'>Hi <strong>{userName}</strong>,</p>
              <p>We're excited to confirm your booking for <strong>{bookingEvent.Title}</strong>. Your e-ticket is attached to this email.</p>

              <!-- Ticket Details Card -->
              <div class='ticket-card'>
                <div class='ticket-row'>
                  <span class='label'>Movie</span>
                  <span class='value'>{bookingEvent.Title}</span>
                </div>
                <div class='ticket-row'>
                  <span class='label'>Show Time</span>
                  <span class='value'>{bookingEvent.ShowTime}</span>
                </div>
                <div class='ticket-row'>
                  <span class='label'>Total Seats</span>
                  <span class='value'>{bookingEvent.SeatCount}</span>
                </div>
                <div class='ticket-row'>
                  <span class='label'>Booking ID</span>
                  <span class='value' style='font-size: 13px; color: #6b7280;'>{bookingEvent.BookingId}</span>
                </div>
              </div>

              <p style='text-align: center; margin: 30px 0 10px; color: #4b5563;'>
                Please present the attached PDF ticket at the entrance.
              </p>
            </div>

            <!-- Footer -->
            <div class='footer'>
              <p style='margin: 0 0 8px;'>Thank you for choosing <strong>Movie Master</strong></p>
              <p style='margin: 0;'>This is an automated message. Please do not reply.</p>
            </div>
          </div>
        </body>
        </html>";

            // 4. Send the email with the ticket attached
            await _emailSender.SendAsync(user.Email, subject, body, pdfBytes);
            _logger.LogInformation("Successfully sent confirmation email to {Email}", user.Email);
        }

        /// <inheritdoc />
        public async Task ProcessSeatsAddedAsync(SeatsAddedToBooking seatsAddedEvent)
        {
            _logger.LogInformation("Processing seats added email for Booking ID: {BookingId}", seatsAddedEvent.BookingId);

            // 1. Get the user details (username and email)
            var user = await _gateway.GetUserAsync(seatsAddedEvent.UserId);
            if (user == null || string.IsNullOrEmpty(user.Email))
            {
                _logger.LogWarning("User or Email not found for User ID {UserId}", seatsAddedEvent.UserId);
                return;
            }

            // 2. Download the updated ticket PDF
            var pdfBytes = await _gateway.DownloadTicketAsync(seatsAddedEvent.BookingId);

            // 3. Build the email content
            var userName = !string.IsNullOrWhiteSpace(user.UserName) ? user.UserName : "there";

            // Sort seats and generate HTML badges for them
            var sortedAllSeats = SeatSorter.SortSeats(seatsAddedEvent.AllSeats);
            var sortedAddedSeats = SeatSorter.SortSeats(seatsAddedEvent.AddedSeats);

            var existingSeats = sortedAllSeats.Except(sortedAddedSeats, StringComparer.OrdinalIgnoreCase).ToList();

            // Generate Badge HTML for seats
            string GenerateSeatBadges(List<string> seats, string badgeColorClass)
            {
                if (!seats.Any()) return "<span style='color: #6b7280; font-style: italic;'>None</span>";

                return string.Join("", seats.Select(s =>
                    $"<span class='seat-badge {badgeColorClass}'>{s}</span>"));
            }

            var existingSeatsHtml = GenerateSeatBadges(existingSeats, "badge-existing");
            var addedSeatsHtml = GenerateSeatBadges(sortedAddedSeats, "badge-new");

            var subject = $"Seats Added to Your Booking – {seatsAddedEvent.Title}";

            var body = $@"
                <!DOCTYPE html>
                <html>
                <head>
                  <meta charset='UTF-8'>
                  <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                  <style>
                    body {{
                      font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
                      background-color: #f3f4f6;
                      margin: 0;
                      padding: 20px 0;
                      color: #1f2937;
                    }}
                    .container {{
                      max-width: 600px;
                      margin: 0 auto;
                      background: #ffffff;
                      border-radius: 16px;
                      overflow: hidden;
                      box-shadow: 0 10px 25px rgba(0,0,0,0.05);
                    }}
                    .header {{
                      background: linear-gradient(135deg, #0f766e, #14b8a6);
                      color: #ffffff;
                      padding: 35px 20px;
                      text-align: center;
                    }}
                    .header h1 {{
                      margin: 0;
                      font-size: 26px;
                      font-weight: 600;
                      letter-spacing: 0.5px;
                    }}
                    .header p {{
                      margin: 10px 0 0;
                      font-size: 15px;
                      opacity: 0.9;
                    }}
                    .content {{
                      padding: 35px 30px;
                    }}
                    .greeting {{
                      font-size: 16px;
                      margin-bottom: 15px;
                    }}
                    .ticket-card {{
                      background-color: #ffffff;
                      border: 1px solid #e5e7eb;
                      border-radius: 12px;
                      padding: 25px;
                      margin: 25px 0;
                      box-shadow: 0 4px 6px rgba(0,0,0,0.02);
                    }}
                    .ticket-row {{
                      display: flex;
                      justify-content: space-between;
                      margin-bottom: 16px;
                      font-size: 15px;
                      line-height: 1.5;
                      border-bottom: 1px solid #f3f4f6;
                      padding-bottom: 12px;
                    }}
                    .ticket-row:last-child {{
                      margin-bottom: 0;
                      border-bottom: none;
                      padding-bottom: 0;
                    }}
                    .label {{
                      color: #6b7280;
                      font-weight: 500;
                      width: 140px;
                      flex-shrink: 0;
                    }}
                    .value {{
                      font-weight: 600;
                      color: #111827;
                      text-align: right;
                      flex-grow: 1;
                    }}
                    .seat-badge {{
                      display: inline-block;
                      padding: 4px 10px;
                      border-radius: 6px;
                      font-size: 13px;
                      font-weight: 600;
                      margin: 2px;
                    }}
                    .badge-existing {{
                      background-color: #f3f4f6;
                      color: #4b5563;
                      border: 1px solid #e5e7eb;
                    }}
                    .badge-new {{
                      background-color: #ccfbf1;
                      color: #0f766e;
                      border: 1px solid #99f6e4;
                    }}
                    .footer {{
                      background-color: #f9fafb;
                      text-align: center;
                      padding: 25px;
                      font-size: 13px;
                      color: #6b7280;
                      line-height: 1.6;
                      border-top: 1px solid #e5e7eb;
                    }}
                    .btn {{
                      display: inline-block;
                      background-color: #0f766e;
                      color: #ffffff !important;
                      text-decoration: none;
                      padding: 12px 28px;
                      border-radius: 8px;
                      font-weight: 600;
                      margin-top: 20px;
                    }}
                  </style>
                </head>
                <body>
                  <div class='container'>
                    <!-- Header -->
                    <div class='header'>
                      <h1>Seats Successfully Added</h1>
                      <p>Your booking has been updated</p>
                    </div>

                    <!-- Content -->
                    <div class='content'>
                      <p class='greeting'>Hi <strong>{userName}</strong>,</p>
                      <p>Great news! We've successfully added your new seats to the booking for <strong>{seatsAddedEvent.Title}</strong>.</p>

                      <!-- Ticket Details Card -->
                      <div class='ticket-card'>
                        <div class='ticket-row'>
                          <span class='label'>Movie</span>
                          <span class='value'>{seatsAddedEvent.Title}</span>
                        </div>
                        <div class='ticket-row'>
                          <span class='label'>Show Time</span>
                          <span class='value'>{seatsAddedEvent.ShowTime}</span>
                        </div>
                        <div class='ticket-row'>
                          <span class='label'>Existing Seats</span>
                          <span class='value'>{existingSeatsHtml}</span>
                        </div>
                        <div class='ticket-row'>
                          <span class='label'>Newly Added</span>
                          <span class='value'>{addedSeatsHtml}</span>
                        </div>
                        <div class='ticket-row'>
                          <span class='label'>Total Seats</span>
                          <span class='value'>{seatsAddedEvent.TotalSeatCount}</span>
                        </div>
                        <div class='ticket-row'>
                          <span class='label'>Booking ID</span>
                          <span class='value' style='font-size: 13px; color: #6b7280;'>{seatsAddedEvent.BookingId}</span>
                        </div>
                      </div>

                      <p style='text-align: center; margin: 30px 0 10px; color: #4b5563;'>
                        Your updated e-ticket PDF is attached to this email.
                      </p>
                    </div>

                    <!-- Footer -->
                    <div class='footer'>
                      <p style='margin: 0 0 8px;'>Thank you for choosing <strong>Movie Master</strong></p>
                      <p style='margin: 0;'>This is an automated message. Please do not reply.</p>
                    </div>
                  </div>
                </body>
                </html>";

            // 4. Send the email with the updated ticket
            await _emailSender.SendAsync(user.Email, subject, body, pdfBytes);
            _logger.LogInformation("Successfully sent seats added email to {Email}", user.Email);
        }

        /// <inheritdoc />
        public async Task ProcessBookingCancellationAsync(BookingCancelled bookingCancelledEvent)
        {
            _logger.LogInformation("Processing cancellation email for Booking ID: {BookingId}", bookingCancelledEvent.BookingId);

            var user = await _gateway.GetUserAsync(bookingCancelledEvent.UserId);
            if (user == null || string.IsNullOrEmpty(user.Email))
            {
                _logger.LogWarning("User or Email not found for User ID {UserId}", bookingCancelledEvent.UserId);
                return;
            }

            var userName = !string.IsNullOrWhiteSpace(user.UserName) ? user.UserName : "there";
            var releasedSeatsStr = string.Join(", ", bookingCancelledEvent.ReleasedSeats);

            var subject = $"❌ Booking Cancelled – {bookingCancelledEvent.Title}";

            var body = $@"
        <!DOCTYPE html>
        <html>
        <head>
          <meta charset='UTF-8'>
          <meta name='viewport' content='width=device-width, initial-scale=1.0'>
          <style>
            body {{
              font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
              background-color: #f3f4f6;
              margin: 0;
              padding: 20px 0;
              color: #1f2937;
            }}
            .container {{
              max-width: 600px;
              margin: 0 auto;
              background: #ffffff;
              border-radius: 16px;
              overflow: hidden;
              box-shadow: 0 10px 25px rgba(0,0,0,0.05);
            }}
            .header {{
              background: linear-gradient(135deg, #991b1b, #ef4444);
              color: #ffffff;
              padding: 35px 20px;
              text-align: center;
            }}
            .header h1 {{
              margin: 0;
              font-size: 26px;
              font-weight: 600;
            }}
            .header p {{
              margin: 10px 0 0;
              font-size: 15px;
              opacity: 0.9;
            }}
            .content {{
              padding: 35px 30px;
            }}
            .greeting {{
              font-size: 16px;
              margin-bottom: 15px;
            }}
            .ticket-card {{
              background-color: #ffffff;
              border: 1px solid #fecaca;
              border-radius: 12px;
              padding: 25px;
              margin: 25px 0;
              box-shadow: 0 4px 6px rgba(0,0,0,0.02);
            }}
            .ticket-row {{
              display: flex;
              justify-content: space-between;
              margin-bottom: 16px;
              font-size: 15px;
              line-height: 1.5;
              border-bottom: 1px solid #f3f4f6;
              padding-bottom: 12px;
            }}
            .ticket-row:last-child {{
              margin-bottom: 0;
              border-bottom: none;
              padding-bottom: 0;
            }}
            .label {{
              color: #6b7280;
              font-weight: 500;
              width: 140px;
              flex-shrink: 0;
            }}
            .value {{
              font-weight: 600;
              color: #111827;
              text-align: right;
              flex-grow: 1;
            }}
            .seat-badge {{
              display: inline-block;
              background-color: #fee2e2;
              color: #991b1b;
              border: 1px solid #fecaca;
              padding: 4px 10px;
              border-radius: 6px;
              font-size: 13px;
              font-weight: 600;
              margin: 2px;
            }}
            .footer {{
              background-color: #f9fafb;
              text-align: center;
              padding: 25px;
              font-size: 13px;
              color: #6b7280;
              line-height: 1.6;
              border-top: 1px solid #e5e7eb;
            }}
          </style>
        </head>
        <body>
          <div class='container'>
            <div class='header'>
              <h1>Booking Cancelled</h1>
              <p>Your tickets have been cancelled</p>
            </div>

            <div class='content'>
              <p class='greeting'>Hi <strong>{userName}</strong>,</p>
              <p>Your booking for <strong>{bookingCancelledEvent.Title}</strong> has been cancelled. The seats have been released and are now available for others to book.</p>

              <div class='ticket-card'>
                <div class='ticket-row'>
                  <span class='label'>Movie</span>
                  <span class='value'>{bookingCancelledEvent.Title}</span>
                </div>
                <div class='ticket-row'>
                  <span class='label'>Show Time</span>
                  <span class='value'>{bookingCancelledEvent.ShowTime}</span>
                </div>
                <div class='ticket-row'>
                  <span class='label'>Released Seats</span>
                  <span class='value'>
                    {string.Join("", bookingCancelledEvent.ReleasedSeats.Select(s => $"<span class='seat-badge'>{s}</span>"))}
                  </span>
                </div>
                <div class='ticket-row'>
                  <span class='label'>Cancelled At</span>
                  <span class='value'>{bookingCancelledEvent.CancelledAt:dd MMM yyyy, hh:mm tt}</span>
                </div>
                <div class='ticket-row'>
                  <span class='label'>Booking ID</span>
                  <span class='value' style='font-size: 13px; color: #6b7280;'>{bookingCancelledEvent.BookingId}</span>
                </div>
              </div>

              <p style='text-align: center; margin: 30px 0 10px; color: #4b5563;'>
                If you made a payment, a refund will be processed shortly as per our policy.
              </p>
            </div>

            <div class='footer'>
              <p style='margin: 0 0 8px;'>Thank you for choosing <strong>Movie Master</strong></p>
              <p style='margin: 0;'>This is an automated message. Please do not reply.</p>
            </div>
          </div>
        </body>
        </html>";

            await _emailSender.SendAsync(user.Email, subject, body, pdfBytes: null); // no PDF on cancel
            _logger.LogInformation("Successfully sent cancellation email to {Email}", user.Email);
        }

        /// <inheritdoc />
        public async Task ProcessBookingStatusChangeAsync(BookingStatusChanged statusChangedEvent)
        {
            _logger.LogInformation(
                "Processing status-change email for Booking {BookingId}: {Old} → {New}",
                statusChangedEvent.BookingId, statusChangedEvent.OldStatus, statusChangedEvent.NewStatus);

            var user = await _gateway.GetUserAsync(statusChangedEvent.UserId);
            if (user == null || string.IsNullOrEmpty(user.Email))
            {
                _logger.LogWarning("User or Email not found for User ID {UserId}", statusChangedEvent.UserId);
                return;
            }

            var userName = !string.IsNullOrWhiteSpace(user.UserName) ? user.UserName : "there";

            // Theme color depends on new status
            var (headerColor1, headerColor2, emoji, headline) = statusChangedEvent.NewStatus.ToLower() switch
            {
                "completed" or "paid" => ("#4c1d95", "#7c3aed", "✅", "Booking Completed"),
                "refunded" => ("#0369a1", "#0284c7", "💸", "Refund Processed"),
                "failed" => ("#991b1b", "#ef4444", "❌", "Payment Failed"),
                "cancelled" => ("#991b1b", "#ef4444", "❌", "Booking Cancelled"),
                _ => ("#0f766e", "#14b8a6", "📢", "Booking Status Updated")
            };

            var subject = $"{emoji} {headline} – {statusChangedEvent.Title}";

            var body = $@"
                <!DOCTYPE html>
                <html>
                <head>
                  <meta charset='UTF-8'>
                  <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                  <style>
                    body {{
                      font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
                      background-color: #f3f4f6;
                      margin: 0;
                      padding: 20px 0;
                      color: #1f2937;
                    }}
                    .container {{
                      max-width: 600px;
                      margin: 0 auto;
                      background: #ffffff;
                      border-radius: 16px;
                      overflow: hidden;
                      box-shadow: 0 10px 25px rgba(0,0,0,0.05);
                    }}
                    .header {{
                      background: linear-gradient(135deg, {headerColor1}, {headerColor2});
                      color: #ffffff;
                      padding: 35px 20px;
                      text-align: center;
                    }}
                    .header h1 {{
                      margin: 0;
                      font-size: 26px;
                      font-weight: 600;
                    }}
                    .content {{ padding: 35px 30px; }}
                    .ticket-card {{
                      background-color: #ffffff;
                      border: 1px solid #e5e7eb;
                      border-radius: 12px;
                      padding: 25px;
                      margin: 25px 0;
                      box-shadow: 0 4px 6px rgba(0,0,0,0.02);
                    }}
                    .ticket-row {{
                      display: flex;
                      justify-content: space-between;
                      margin-bottom: 16px;
                      font-size: 15px;
                      line-height: 1.5;
                      border-bottom: 1px solid #f3f4f6;
                      padding-bottom: 12px;
                    }}
                    .ticket-row:last-child {{ margin-bottom: 0; border-bottom: none; padding-bottom: 0; }}
                    .label {{ color: #6b7280; font-weight: 500; width: 140px; flex-shrink: 0; }}
                    .value {{ font-weight: 600; color: #111827; text-align: right; flex-grow: 1; }}
                    .status-badge {{
                      display: inline-block;
                      background-color: {headerColor1};
                      color: #ffffff;
                      padding: 4px 12px;
                      border-radius: 6px;
                      font-size: 13px;
                      font-weight: 600;
                    }}
                    .footer {{
                      background-color: #f9fafb;
                      text-align: center;
                      padding: 25px;
                      font-size: 13px;
                      color: #6b7280;
                      border-top: 1px solid #e5e7eb;
                    }}
                  </style>
                </head>
                <body>
                  <div class='container'>
                    <div class='header'>
                      <h1>{headline}</h1>
                      <p>Status: {statusChangedEvent.OldStatus} → {statusChangedEvent.NewStatus}</p>
                    </div>

                    <div class='content'>
                      <p>Hi <strong>{userName}</strong>,</p>
                      <p>The status of your booking for <strong>{statusChangedEvent.Title}</strong> has been updated.</p>

                      <div class='ticket-card'>
                        <div class='ticket-row'>
                          <span class='label'>Movie</span>
                          <span class='value'>{statusChangedEvent.Title}</span>
                        </div>
                        <div class='ticket-row'>
                          <span class='label'>Show Time</span>
                          <span class='value'>{statusChangedEvent.ShowTime}</span>
                        </div>
                        <div class='ticket-row'>
                          <span class='label'>New Status</span>
                          <span class='value'><span class='status-badge'>{statusChangedEvent.NewStatus}</span></span>
                        </div>
                        {(string.IsNullOrEmpty(statusChangedEvent.Reason) ? "" : $@"
                        <div class='ticket-row'>
                          <span class='label'>Reason</span>
                          <span class='value'>{statusChangedEvent.Reason}</span>
                        </div>")}
                        <div class='ticket-row'>
                          <span class='label'>Booking ID</span>
                          <span class='value' style='font-size: 13px; color: #6b7280;'>{statusChangedEvent.BookingId}</span>
                        </div>
                      </div>
                    </div>

                    <div class='footer'>
                      <p>Thank you for choosing <strong>Movie Master</strong></p>
                    </div>
                  </div>
                </body>
                </html>";

            await _emailSender.SendAsync(user.Email, subject, body, pdfBytes: null);
            _logger.LogInformation("Successfully sent status-change email to {Email}", user.Email);
        }
    }
}