using FluentValidation;

using Hangfire;

using Microsoft.AspNetCore.Mvc;

namespace Neba.Api.Legacy.Registrations;

internal static class UpdateRegistrationEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapUpdateRegistration()
        {
            app.MapPost("/registrations/update", (
                UpdateRegistrationRequest request,
                [FromServices] IValidator<UpdateRegistrationRequest> validator,
                [FromServices] IBackgroundJobClient jobs) =>
            {
                var validation = validator.Validate(request);
                if (!validation.IsValid)
                {
                    return Results.ValidationProblem(validation.ToDictionary());
                }

                jobs.Enqueue<RegistrationSyncJob>(job => job.UpsertAsync(request.CheckInId, CancellationToken.None));

                return Results.Accepted();
            });
        }
    }
}

internal sealed record UpdateRegistrationRequest(int CheckInId);

internal sealed class UpdateRegistrationRequestValidator
    : AbstractValidator<UpdateRegistrationRequest>
{
    public UpdateRegistrationRequestValidator()
    {
        RuleFor(request => request.CheckInId)
            .GreaterThan(0);
    }
}
