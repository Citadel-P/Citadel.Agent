using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Citadel.Agent.Images.V1;
using FluentValidation;
using Mediator;
using SDK.Services;

namespace SDK.Features.Images.Commands;

public sealed record class PullImageStream(
    string FromImage,
    string FromSrc,
    string Repo,
    string Auth,
    string Tag = null, IEnumerable<string> Changes = null) : IStreamCommand<PullImageResponse>
{
    internal class Validator : AbstractValidator<PullImageStream>
    {
        public Validator()
        {
            RuleFor(s => s.FromImage).NotEmpty().NotNull();
            RuleFor(s => s.FromSrc).NotEmpty().NotNull();
            RuleFor(s => s.Repo).NotEmpty().NotNull();
            RuleFor(s => s.Auth).NotEmpty().NotNull();
        }
    }
}

internal sealed class PullImageStreamHandler(IDockerClient dockerClient, IStreamUtilService streamUtilService) : IStreamCommandHandler<PullImageStream, PullImageResponse>
{

    public async IAsyncEnumerable<PullImageResponse> Handle(PullImageStream command, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var stream = dockerClient.ImageCreate(command.FromImage, command.FromSrc, command.Repo, command.Tag, null, command.Changes, "", null, command.Auth, cancellationToken);
        await foreach (var message in streamUtilService.MonitorStreamForMessagesAsync<JSONMessage>(stream, PullImageJsonContext.Default.JSONMessage, cancellationToken))
        {
            yield return message.Map();
        }
    }
}

internal static partial class Mapper
{
    internal static PullImageResponse Map(this JSONMessage message)
    {
        return new PullImageResponse()
        {
            Id = message.ID,
            From = message.From,
            Progress = message.Progress?.Map(),
            Error = message.Error?.Map(),
            ErrorMessage = message.ErrorMessage,
            Stream = message.Stream,
            Status = message.Status,
            ProgressMessage = message.ProgressMessage,
        };
    }

    internal static JSONProgressReply Map(this JSONProgress progress)
    {
        return new JSONProgressReply()
        {
            Current = progress.Current,
            Start = progress.Start,
            Total = progress.Total,
            Units = progress.Units,
        };
    }

    internal static JSONErrorReply Map(this JSONError message) 
    {
        return new JSONErrorReply()
        {
            Code = message.Code,
            Message = message.Message,
        };
    }
}

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]
[JsonSerializable(typeof(JSONMessage))]
[JsonSerializable(typeof(JSONProgress))]
[JsonSerializable(typeof(JSONError))]
public partial class PullImageJsonContext : JsonSerializerContext
{
}
