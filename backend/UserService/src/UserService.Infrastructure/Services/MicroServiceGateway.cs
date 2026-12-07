using Microsoft.Extensions.Configuration;
using Shared.Contracts.Common;
using System.Net.Http.Json;
using System.Text.Json;
using UserService.Application.Abstractions;

namespace UserService.Infrastructure.Services
{
    /// <summary>
    /// Handles communication with external microservices via HTTP.
    /// </summary>
    public class MicroServiceGateway(HttpClient httpClient, IConfiguration config) : IMicroServiceGateway
    {
        private readonly HttpClient _httpClient = httpClient;
        private readonly IConfiguration _config = config;

        /// <summary>
        /// Checks if a user has any existing bookings by calling the BookingService.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <returns>True if the user has bookings; otherwise, false.</returns>
        public async Task<bool> HasBooking(Guid userId)
        {
            var baseUrl = _config["MicroserviceUrls:BookingService"];

            if (string.IsNullOrEmpty(baseUrl))
                throw new InvalidOperationException("BookingService URL is not configured.");

            var url = $"{baseUrl}/api/booking/user/{userId}";

            var response = await _httpClient.GetAsync(url);

            if (!response.IsSuccessStatusCode)
                return false;

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var payload = await response.Content.ReadFromJsonAsync<ApiResponse<List<object>>>(options);

            return payload?.Success == true && payload.Data is { Count: > 0 };
        }
    }
}