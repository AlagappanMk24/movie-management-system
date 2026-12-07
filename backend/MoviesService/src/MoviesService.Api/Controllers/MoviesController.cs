using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoviesService.Application.Abstractions;
using MoviesService.Application.DTOs.Request;
using MoviesService.Domain.Entities;

namespace MoviesService.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MoviesController(IMoviesService movieservice) : ControllerBase
    {
        private readonly IMoviesService _movieservice = movieservice;

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetMovies()
        {
            var movies = await _movieservice.GetMoviesAsync();
            return Ok(new
            {
                success = true,
                message = "Movies retrieved successfully.",
                data = movies
            });
        }

        [AllowAnonymous]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetMovieById(Guid id)
        {
            var movie = await _movieservice.GetMoviesByIdAsync(id)
                ?? throw new KeyNotFoundException($"Movie with ID {id} was not found.");

            return Ok(new
            {
                success = true,
                message = "Movie retrieved successfully.",
                data = movie
            });
        }

        [AllowAnonymous]
        [HttpGet("{id:guid}/poster")]
        public async Task<IActionResult> GetMoviePoster(Guid id)
        {
            var request = new GetMoviePosterRequest { MovieId = id };
            var response = await _movieservice.GetMoviePosterAsync(request);
            return File(response.FileBytes, response.ContentType);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AddMovie([FromForm] MovieCreateUpdateDto dto)
        {
            var createdMovie = await _movieservice.CreateMoviesAsync(dto);
            return StatusCode(StatusCodes.Status201Created, new
            {
                success = true,
                message = "Movie created successfully.",
                data = createdMovie
            });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateMovie(Guid id, [FromForm] MovieCreateUpdateDto dto)
        {
            var existingMovie = await _movieservice.GetMoviesByIdAsync(id)
                ?? throw new KeyNotFoundException($"Movie with ID {id} was not found.");

            var updatedMovie = await _movieservice.UpdateMoviesAsync(id, dto)
                ?? throw new InvalidOperationException("Failed to update the movie.");

            return Ok(new
            {
                success = true,
                message = "Movie updated successfully.",
                data = updatedMovie
            });
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteMovie(Guid id)
        {
            var existingMovie = await _movieservice.GetMoviesByIdAsync(id)
                ?? throw new KeyNotFoundException($"Movie with ID {id} was not found.");

            await _movieservice.DeleteMoviesAsync(id);
            return Ok(new { success = true, message = "Movie deleted successfully." });
        }
    }
}