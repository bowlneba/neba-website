using FluentValidation;

using Hangfire;

using Microsoft.AspNetCore.Mvc;

namespace Neba.Api.Legacy.Registrations;

internal static class DeleteRegistrationEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapDeleteRegistration()
        {
            app.MapPost("/registrations/delete", (
                DeleteRegistrationRequest request,
                [FromServices] IValidator<DeleteRegistrationRequest> validator,
                [FromServices] IBackgroundJobClient jobs) =>
            {
                var validation = validator.Validate(request);
                if (!validation.IsValid)
                {
                    return Results.ValidationProblem(validation.ToDictionary());
                }

                jobs.Enqueue<RegistrationSyncJob>(job => job.DeleteAsync(request.CheckInId, CancellationToken.None));

                return Results.Accepted();
            });
        }
    }
}

internal sealed record DeleteRegistrationRequest(int CheckInId);

internal sealed class DeleteRegistrationRequestValidator
    : AbstractValidator<DeleteRegistrationRequest>
{
    public DeleteRegistrationRequestValidator()
    {
        RuleFor(request => request.CheckInId)
            .GreaterThan(0);
    }
}
