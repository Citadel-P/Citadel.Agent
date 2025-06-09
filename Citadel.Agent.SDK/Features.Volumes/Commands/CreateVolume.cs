using Citadel.Agent.Volumes.V1;
using FluentValidation;
using LightResults;
using Mediator;
using Refit;
using SDK.Features.Volumes.Queries;
using SDK.Helpers;
using static Hosting.Common.Validators;

namespace SDK.Features.Volumes.Commands;

public sealed record CreateVolume(CreateVolumeMessage CreateVolumeMessage) : ICommand<Result<VolumeReply>>
{
    internal class Validator : AbstractValidator<CreateVolume>
    {
        public Validator()
            => RuleFor(s => s.CreateVolumeMessage).SetValidator(new CreateVolumeMessageValidator());

        internal sealed class CreateVolumeMessageValidator : AbstractValidator<CreateVolumeMessage>
        {
            public CreateVolumeMessageValidator()
            {
                RuleFor(s => s.Name).NotNull().NotEmpty();
                When(s => s.Driver is not null, () =>
                {
                    RuleFor(s => s.Driver)
                    .Must(static driver => driver == "local")
                    .WithMessage("Driver must be 'local'.");
                });
                When(s => s.Labels is not null, () =>
                {
                    RuleForEach(s => s.Labels).SetValidator(new KeyPairValidator());
                });
                When(s => s.Options is not null, () =>
                {
                    RuleForEach(s => s.Options).SetValidator(new KeyPairValidator());
                });
            }
        }
    }
}

internal sealed class CreateVolumeHandler(IDockerClient dockerClient) : ICommandHandler<CreateVolume, Result<VolumeReply>>
{
    public async ValueTask<Result<VolumeReply>> Handle(CreateVolume command, CancellationToken cancellationToken)
    {
        try
        {
            var args = new VolumeCreateOptions()
            {
                Name = command.CreateVolumeMessage.Name,
                Driver = command.CreateVolumeMessage.Driver,
                DriverOpts = command.CreateVolumeMessage.Options,
                Labels = command.CreateVolumeMessage.Labels,
            };
            var volume = await dockerClient.VolumeCreate(args, cancellationToken);
            return volume.Map();
        }
        catch (ApiException ex)
        {
            return ex.ToError<VolumeReply>();
        }
        catch (Exception ex)
        {
            return Result.Failure<VolumeReply>(ex.Message);
        }
    }
}