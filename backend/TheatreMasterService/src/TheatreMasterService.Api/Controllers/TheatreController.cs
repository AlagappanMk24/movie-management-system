using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheatreMasterService.Application.Abstractions.Services;
using TheatreMasterService.Application.DTOs.Request;
using TheatreMasterService.Domain.Entities;

namespace TheatreMasterService.Api.Controllers
{
    /// <summary>
    /// Manages API endpoints for theatre complex operations, locations, and details.
    /// </summary>
    [Route("/api/[controller]")]
    [ApiController]
    public class TheatreController(ITheatreService theatreService, ILogger<TheatreController> logger) : ControllerBase
    {
        private readonly ITheatreService _theatreservice = theatreService;
        private readonly ILogger<TheatreController> _logger = logger;

        /// <summary>
        /// Retrieves all theatre complexes.
        /// </summary>
        /// <returns>A collection of theatres.</returns>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<Theatre>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetTheatre()
        {
            var theatres = await _theatreservice.GetTheatresAsync();
            return Ok(new
            {
                success = true,
                message = "Theatres retrieved successfully.",
                data = theatres
            });
        }

        /// <summary>
        /// Retrieves a specific theatre by identifier.
        /// </summary>
        /// <param name="id">The theatre identifier.</param>
        /// <returns>The matching theatre object.</returns>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(Theatre), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetTheatreById(Guid id)
        {
            var theatre = await _theatreservice.GetTheatreByIdAsync(id);
            if (theatre == null)
            {
                return NotFound(new { success = false, message = $"Theatre with ID {id} was not found." });
            }

            return Ok(new
            {
                success = true,
                message = "Theatre retrieved successfully.",
                data = theatre
            });
        }

        /// <summary>
        /// Creates a new theatre complex record. (Admin role required)
        /// </summary>
        /// <param name="theatre">The theatre entity payload.</param>
        /// <returns>The created theatre.</returns>
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(Theatre), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> AddTheatre([FromBody] TheatreCreateUpdateDto dto)
        {
            var createdTheatre = await _theatreservice.CreateTheatreAsync(dto);

            return CreatedAtAction(nameof(GetTheatreById), new { id = createdTheatre.Id }, new
            {
                success = true,
                message = "Theatre created successfully.",
                data = createdTheatre
            });
        }

        /// <summary>
        /// Updates an existing theatre complex. (Admin role required)
        /// </summary>
        /// <param name="id">The theatre identifier.</param>
        /// <param name="theatre">The updated theatre payload.</param>
        /// <returns>True if update was successful.</returns>
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateTheatre(Guid id, [FromBody] TheatreCreateUpdateDto dto)
        {
            var updatedTheatre = await _theatreservice.UpdateTheatreAsync(id, dto);

            if (updatedTheatre == null)
            {
                return NotFound(new { success = false, message = $"Theatre with ID {id} was not found for update." });
            }

            return Ok(new
            {
                success = true,
                message = "Theatre updated successfully.",
                data = updatedTheatre
            });
        }

        /// <summary>
        /// Deletes a theatre complex by identifier. (Admin role required)
        /// </summary>
        /// <param name="id">The theatre identifier.</param>
        /// <returns>True if deletion was successful.</returns>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteTheatre(Guid id)
        {
            var result = await _theatreservice.DeleteTheatreAsync(id);
            if (!result)
            {
                return NotFound(new { success = false, message = $"Theatre with ID {id} was not found for deletion." });
            }

            return Ok(new
            {
                success = true,
                message = "Theatre deleted successfully."
            });
        }
    }
}