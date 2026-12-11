using DonationHub.Application.Behaviours;
using DonationHub.Application.Factories;
using DonationHub.Application.Features.Auth.Register;
using DonationHub.Application.Interfaces;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace DonationHub.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {

        services.AddSingleton<IModelFactory, ModelFactory>();

        // FluentValidation
        services.AddValidatorsFromAssemblyContaining<RegisterCommandValidator>(
            includeInternalTypes: true);


        // MediatR + Validation Behavior
        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssemblyContaining<RegisterHandler>();

            configuration.AddOpenBehavior(typeof(ValdiationBehavior<,>));
        });

        return services;
    }
}
