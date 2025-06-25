using Citadel.Agent.Volumes.V1;
using FluentValidation;
using Hosting.DockerClient;
using LightResults;
using Mediator;
using Refit;
using Application.Features.Volumes.Queries;
using Hosting.DockerClient.Extensions;
using static Hosting.Common.Validators;

namespace Application.Features.Volumes.Commands;

public sealed record CreateVolume(CreateVolumeRequest CreateVolumeMessage) : ICommand<Result<VolumeResponse>>
{
    internal class Validator : AbstractValidator<CreateVolume>
    {
        public Validator()
            => RuleFor(s => s.CreateVolumeMessage).SetValidator(new CreateVolumeMessageValidator());

        internal sealed class CreateVolumeMessageValidator : AbstractValidator<CreateVolumeRequest>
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

internal sealed class CreateVolumeHandler(IDockerClient dockerClient) : ICommandHandler<CreateVolume, Result<VolumeResponse>>
{
    public async ValueTask<Result<VolumeResponse>> Handle(CreateVolume command, CancellationToken cancellationToken)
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
            return ex.ToError<VolumeResponse>();
        }
        catch (Exception ex)
        {
            return Result.Failure<VolumeResponse>(ex.Message);
        }
    }
}