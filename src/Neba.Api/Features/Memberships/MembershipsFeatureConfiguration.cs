namespace Neba.Api.Features.Memberships;

internal static class MembershipsFeatureConfiguration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddMemberships()
        {
            services.AddScoped<MembershipYearReader>();

            return services;
        }
    }
}
