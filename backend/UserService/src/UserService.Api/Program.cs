using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Mvc;
using Shared.Infrastructure.Extensions;
using UserService.Api.Extensions;
using UserService.Application.Extensions;
using UserService.Infrastructure.Extensions;
using UserService.Infrastructure.Persistence.Seed;

var builder = WebApplication.CreateBuilder(args);

// Add controllers with clean routing conventions and validation
builder.Services.AddApiControllers();
builder.Services.AddFluentValidationAutoValidation();

// Modular Clean Architecture Service Registrations
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiJwtAuthentication(builder.Configuration);
builder.Services.AddSwaggerDocumentation();

//// Disable model binding level validation
//builder.Services.Configure<ApiBehaviorOptions>(options =>
//{
//    options.SuppressModelStateInvalidFilter = true;
//});

builder.Services
    .AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .ToDictionary(
                    x => x.Key,
                    x => x.Value!.Errors
                        .Select(e => e.ErrorMessage)
                        .ToArray());

            var response = new
            {
                success = false,
                message = "One or more validation errors occurred.",
                title = "Validation Failed",
                status = StatusCodes.Status400BadRequest,
                traceId = context.HttpContext.TraceIdentifier,
                errors
            };

            return new BadRequestObjectResult(response);
        };
    });

builder.Services.AddSharedExceptionHandling();

var app = builder.Build();

app.UseSharedExceptionHandling();  // BEFORE other middleware

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await AdminSeeder.SeedAsync(app.Services, app.Configuration);

app.Run();