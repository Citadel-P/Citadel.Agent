using Citadel.Agent.Networks.V1;
using FluentValidation;
using Hosting.Common;
using Hosting.Common.ErrorTypes;
using Hosting.DockerClient;
using LightResults;
using Mediator;
using Refit;
using Hosting.DockerClient.Extensions;
using static Hosting.Common.Validators;

namespace Application.Features.Networks.Commands;

public sealed record CreateNetwork(CreateNetworkRequest CreateNetworkMessage) : ICommand<Result<CreateNetworkResponse>>
{
    internal class Validator : AbstractValidator<CreateNetwork>
    {
        private static readonly string[] networkTypes = ["bridge", "macvlan", "ipvlan", "overlay"];
        private static readonly string[] scopeTypes = ["swarm", "local"];

        public Validator() 
            => RuleFor(s => s.CreateNetworkMessage).SetValidator(new CreateNetworkMessageValidator());
        
        internal sealed class CreateNetworkMessageValidator : AbstractValidator<CreateNetworkRequest>
        {
            public CreateNetworkMessageValidator()
            {
                RuleFor(s => s.Name).ValidNameIdentifier();
                When(s => s.Driver is not null, () =>
                {
                    RuleFor(s => s.Driver)
                    .Must(static driver => networkTypes.Contains(driver))
                    .WithMessage($"Driver must be one of the following: {string.Join(", ", networkTypes)}");
                });
                When(s => s.Scope is not null, () =>
                {
                    RuleFor(s => s.Scope)
                    .Must(static scope => scopeTypes.Contains(scope))
                    .WithMessage($"Scope must be one of the following: {string.Join(", ", scopeTypes)}");
                });
                When(s => s.Attachable is not null && s.Attachable.Value, () =>
                {
                    RuleFor(s => s)
                        .Must(s => s.Driver == "overlay")
                        .WithMessage("The Attachable option is only relevant for overlay networks, and is not relevant for other network types.");
                });
                When(s => s.Internal is not null && s.Internal.Value, () =>
                {
                    RuleFor(s => s)
                        .Must(s => s.Driver == "bridge" || s.Driver == "overlay")
                        .WithMessage("The Internal option is only applicable to bridge and overlay networks.");
                });
                When(s => s.Ipam is not null, () => 
                {
                    RuleFor(s => s.Ipam).SetValidator(new IPAMValidator());
                });
                When(s => s.Options is not null, () =>
                {
                    RuleForEach(s => s.Options).SetValidator(new KeyPairValidator());
                });
                When(s => s.Labels is not null, () =>
                {
                    RuleForEach(s => s.Labels).SetValidator(new KeyPairValidator());
                });
                When(s => s.EnableIPv4 is not null || s.EnableIPv6 is not null, () =>
                {
                    RuleFor(s => s)
                    .Must(s => s.EnableIPv4.Value || s.EnableIPv6.Value)
                    .WithMessage("At least one of EnableIPv4 or EnableIPv6 must be enabled.");
                });
            }
        }

        internal sealed class IPAMValidator : AbstractValidator<IPAMMessage>
        {
            public IPAMValidator()
            {
                When(s => s.Driver is not null, () =>
                {
                    RuleFor(x => x.Driver).NotEmpty().MinimumLength(3);
                });
                RuleForEach(x => x.Config).SetValidator(new IPAMConfigValidator());
            }
        }

        internal sealed class IPAMConfigValidator : AbstractValidator<IPAMConfigMessage>
        {
            public IPAMConfigValidator()
            {
                When(s => !string.IsNullOrEmpty(s.Gateway), () =>
                {
                    RuleFor(x => x.Gateway).ValidGatewayAddress();
                });
                When(s => !string.IsNullOrEmpty(s.IpRange), () =>
                {
                    RuleFor(x => x.IpRange).ValidIpRangeOrSubnet();
                });
                When(s => !string.IsNullOrEmpty(s.Subnet), () =>
                {
                    RuleFor(x => x.Subnet).ValidIpRangeOrSubnet("Subnet must be a valid CIDR notation (e.g., 172.20.0.0/16)");
                });

                When(s => !string.IsNullOrEmpty(s.Gateway), () =>
                {
                    RuleFor(x => x).Custom((config, context) =>
                    {
                        if (!IsGatewayInSubnet(config.Gateway, config.Subnet))
                        {
                            context.AddFailure("Gateway", "The Gateway must be within the specified Subnet.");
                        }
                    });
                });

            }
        }
    }
}

internal sealed class CreateNetworkHandler(IDockerClient dockerClient) : ICommandHandler<CreateNetwork, Result<CreateNetworkResponse>>
{
    public async ValueTask<Result<CreateNetworkResponse>> Handle(CreateNetwork command, CancellationToken cancellationToken)
    {
        try
        {
            var message = command.CreateNetworkMessage;
            NetworkCreateRequest request = new()
            {
                Name = message.Name,
                Driver = message.Driver,
                Scope = message.Scope,
                Internal = message.Internal,
                Attachable = message.Attachable,
                Ingress = message.Ingress,
                EnableIPv6 = message.EnableIPv6,
                EnableIPv4 = message.EnableIPv4,
                ConfigOnly = message.ConfigOnly,
                ConfigFrom = message.ConfigFrom != null ? new ConfigReference() { Network = message.ConfigFrom.Network } : null,
                IPAM = message.Ipam is null ? null : new IPAM
                {
                    Driver = message.Ipam.Driver,
                    Config = [.. message.Ipam.Config
                        .Where(c => !(string.IsNullOrEmpty(c.Gateway) && string.IsNullOrEmpty(c.IpRange) && string.IsNullOrEmpty(c.Subnet)))
                        .Select(config => new IPAMConfig()
                        {
                            Gateway = string.IsNullOrEmpty(config.Gateway) ? null : config.Gateway,
                            IPRange = string.IsNullOrEmpty(config.IpRange) ? null : config.IpRange,
                            Subnet = string.IsNullOrEmpty(config.Subnet) ? null : config.Subnet
                        })]
                },
                Options = message.Options,
                Labels = message.Labels
            };

            var network = await dockerClient.NetworkCreate(request, cancellationToken);
            return new CreateNetworkResponse()
            {
                Id = network.Id
            };
        }
        catch (ApiException ex)
        {
            return ex.ToError<CreateNetworkResponse>();
        }
        catch (Exception ex)
        {
            return Result.Failure<CreateNetworkResponse>(new InternalServerError(ex.Message));
        }
    }
}