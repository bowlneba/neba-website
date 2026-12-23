using FluentValidation;

using Hangfire;

using Microsoft.AspNetCore.Mvc;

namespace Neba.Api.Legacy.Registrations;

internal static class NewRegistrationEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapNewRegistration()
        {
            app.MapPost("/registrations/new", (
                NewRegistrationRequest request,
                [FromServices] IValidator<NewRegistrationRequest> validator,
                [FromServices] IBackgroundJobClient jobs) =>
            {
                var validation = validator.Validate(request);
                if (!validation.IsValid)
                {
                    return Results.ValidationProblem(validation.ToDictionary());
                }

                // Not delayed, unlike memberships: lanes must be current while a squad checks in.
                jobs.Enqueue<RegistrationSyncJob>(job => job.UpsertAsync(request.CheckInId, CancellationToken.None));

                return Results.Accepted();
            });
        }
    }
}

internal sealed record NewRegistrationRequest(int CheckInId);

internal sealed class NewRegistrationRequestValidator
    : AbstractValidator<NewRegistrationRequest>
{
    public NewRegistrationRequestValidator()
    {
        RuleFor(request => request.CheckInId)
            .GreaterThan(0);
    }
}
