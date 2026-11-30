using EmailService.Application.Abstractions.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Contracts.Events;
using System.Text;
using System.Text.Json;

namespace EmailService.Api.Consumers
{
    /// <summary>
    /// Background worker that starts automatically with EmailService, listens to RabbitMQ,
    /// and sends confirmation emails when a booking is confirmed or seats are added.
    /// </summary>
    public class BookingEventsConsumer(
        IConfiguration configuration,
        IServiceScopeFactory serviceScopeFactory,
        ILogger<BookingEventsConsumer> logger) : BackgroundService
    {
        private readonly IConfiguration _configuration = configuration;
        private readonly IServiceScopeFactory _serviceScopeFactory = serviceScopeFactory;
        private readonly ILogger<BookingEventsConsumer> _logger = logger;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var factory = new ConnectionFactory
            {
                HostName = _configuration["RabbitMQHost"] ?? "localhost",
                Port = int.Parse(_configuration["RabbitMQPort"] ?? "5672")
            };

            var connection = await factory.CreateConnectionAsync(stoppingToken);
            var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

            await channel.ExchangeDeclareAsync(
                exchange: "trigger",
                durable: true,
                autoDelete: false,
                type: ExchangeType.Fanout,
                cancellationToken: stoppingToken
            );

            // Queue for both events
            var queueDeclareResult = await channel.QueueDeclareAsync(
                queue: "booking.notification",
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: stoppingToken);
            var queueName = queueDeclareResult.QueueName;

            await channel.QueueBindAsync(
                queue: queueName,
                exchange: "trigger",
                routingKey: string.Empty,
                cancellationToken: stoppingToken
            );

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (model, ea) =>
            {
                try
                {
                    byte[] body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);

                    // Try to deserialize into any of the 3 event types
                    BookingConfirmed? bookingConfirmedEvent = null;
                    SeatsAddedToBooking? seatsAddedEvent = null;
                    BookingCancelled? bookingCancelledEvent = null;

                    try { bookingConfirmedEvent = JsonSerializer.Deserialize<BookingConfirmed>(message); }
                    catch (JsonException) { }

                    try { seatsAddedEvent = JsonSerializer.Deserialize<SeatsAddedToBooking>(message); }
                    catch (JsonException) { }

                    try { bookingCancelledEvent = JsonSerializer.Deserialize<BookingCancelled>(message); }
                    catch (JsonException) { }

                    using var scope = _serviceScopeFactory.CreateScope();
                    var emailProcessor = scope.ServiceProvider.GetRequiredService<IEmailProcessingService>();

                    if (bookingCancelledEvent != null && bookingCancelledEvent.CancelledSeatCount > 0)
                    {
                        await emailProcessor.ProcessBookingCancellationAsync(bookingCancelledEvent);
                    }
                    else if (seatsAddedEvent != null && seatsAddedEvent.AddedSeats?.Any() == true)
                    {
                        await emailProcessor.ProcessSeatsAddedAsync(seatsAddedEvent);
                    }
                    else if (bookingConfirmedEvent != null && bookingConfirmedEvent.BookingId != Guid.Empty)
                    {
                        await emailProcessor.ProcessBookingConfirmationAsync(bookingConfirmedEvent);
                    }
                    else
                    {
                        // Ignore BookingStatusChanged (or log it for admin audit)
                        _logger.LogInformation("Received BookingStatusChanged event (ignored for email): {Message}", message);
                        await channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
                        return;
                    }

                    await channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing RabbitMQ message in EmailService.");
                    // Nack and requeue so it's retried
                    await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: true, stoppingToken);
                }
            };

            await channel.BasicConsumeAsync(queue: queueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
    }
}