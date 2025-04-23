using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Agent.Server.Networks;
using FluentValidation;
using Hosting.Common;
using Hosting.Common.ErrorTypes;
using LightResults;
using Mediator;
using Refit;
using SDK.Features.Images.Commands;
using SDK.Helpers;

namespace SDK.Features.Networks.Commands;

public sealed record CreateNetwork(CreateNetworkMessage CreateNetworkMessage) : ICommand<Result<CreateNetworkReply>>
{

    internal class Validator : AbstractValidator<CreateNetwork>
    {
        private static readonly string[] networkTypes = ["bridge", "macvlan", "ipvlan", "overlay"];
        private static readonly string[] scopeTypes = ["swarm", "local"];

        public Validator() 
            => RuleFor(s => s.CreateNetworkMessage).SetValidator(new CreateNetworkMessageValidator());
        
        internal sealed class CreateNetworkMessageValidator : AbstractValidator<CreateNetworkMessage>
        {
            public CreateNetworkMessageValidator()
            {
                RuleFor(s => s.Name).ValidNameIdentifier();
                RuleFor(s => s.Driver)
                    .Must(static driver => networkTypes.Contains(driver))
                    .WithMessage($"Driver must be one of the following: {string.Join(", ", networkTypes)}");
                RuleFor(s => s.Scope)
                    .Must(static scope => scopeTypes.Contains(scope))
                    .WithMessage($"Scope must be one of the following: {string.Join(", ", scopeTypes)}");

                RuleFor(s => s.Ipam).SetValidator(new IPAMValidator());
                RuleForEach(s => s.Options).SetValidator(new KeyPairValidator());
                RuleForEach(s => s.Labels).SetValidator(new KeyPairValidator());
            }
        }

        internal sealed class IPAMValidator : AbstractValidator<IPAMMessage>
        {
            public IPAMValidator()
            {
                RuleFor(x => x.Driver).NotEmpty().MinimumLength(3);
                RuleForEach(x => x.Config).SetValidator(new IPAMConfigValidator());
            }
        }

        internal sealed class IPAMConfigValidator : AbstractValidator<IPAMConfigMessage>
        {
            public IPAMConfigValidator()
            {
                RuleFor(x => x.Gateway).ValidGatewayAddress();
                RuleFor(x => x.IpRange).ValidIpRangeOrSubnet();
                RuleFor(x => x.Subnet).ValidIpRangeOrSubnet("Subnet must be a valid CIDR notation (e.g., 172.20.0.0/16)");

                RuleFor(x => x)
                    .Custom((config, context) =>
                    {
                        if (!Validators.IsGatewayInSubnet(config.Gateway, config.Subnet))
                        {
                            context.AddFailure("Gateway", "The Gateway must be within the specified Subnet.");
                        }
                    });
            }
        }

        internal sealed class KeyPairValidator : AbstractValidator<KeyValuePair<string, string>>
        {
            public KeyPairValidator()
            {
                RuleFor(x => x).Must(pair => IsValidKeyPair(pair.Key, pair.Value))
                    .WithMessage(pair => $"Invalid option: Key='{pair.Key}', Value='{pair.Value}'");
            }

            private static bool IsValidKeyPair(string key, string value)
            {
                return !string.IsNullOrWhiteSpace(key) && key.Length >= 3 &&
                       !string.IsNullOrWhiteSpace(value) && value.Length <= 50;
            }
        }

    }
}

internal sealed class CreateNetworkHandler(IDockerClient dockerClient) : ICommandHandler<CreateNetwork, Result<CreateNetworkReply>>
{
    public async ValueTask<Result<CreateNetworkReply>> Handle(CreateNetwork command, CancellationToken cancellationToken)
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
                IPAM = new IPAM
                {
                    Driver = message.Ipam.Driver,
                    Config = [.. message.Ipam.Config.Select(config => new IPAMConfig()
                {
                    Gateway = config.Gateway,
                    IPRange = config.IpRange,
                    Subnet = config.Subnet
                })]
                },
                Options = message.Options,
                Labels = message.Labels
            };
            var network = await dockerClient.NetworkCreate(request, cancellationToken);
            return new CreateNetworkReply()
            {
                Id = network.Id
            };
        }
        catch (ApiException ex)
        {
            return ex.ToError<CreateNetworkReply>();
        }
        catch (Exception ex)
        {
            return Result.Failure<CreateNetworkReply>(new InternalServerError(ex.Message));
        }
    }
}