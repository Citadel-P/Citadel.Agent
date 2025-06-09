using Citadel.Agent.Images.V1;
using FluentValidation;
using Hosting.Common;
using Hosting.Common.ErrorTypes;
using LightResults;
using Mediator;
using Refit;
using SDK.Helpers;

namespace SDK.Features.Images.Commands;

public sealed record DeleteImages(string[] Ids, bool Force = false, bool NoPrune = false) : ICommand<Result<DeleteImagesReply>>
{
    internal class Validator : AbstractValidator<DeleteImages>
    {
        public Validator()
        {
            RuleForEach(s => s.Ids).ValidHashId();
        }
    }
}

internal sealed class DeleteImagesHandler(IDockerClient dockerClient) : ICommandHandler<DeleteImages, Result<DeleteImagesReply>>
{
    public async ValueTask<Result<DeleteImagesReply>> Handle(DeleteImages command, CancellationToken cancellationToken)
    {
        try
        {
            var result = new DeleteImagesReply();

            // Create tasks for each image deletion
            var deleteTasks = command.Ids.Select(async id =>
            {
                var reply = await dockerClient.ImageDelete(id, command.Force, command.NoPrune, cancellationToken);
                return reply.Map();
            });

            // Wait for all tasks to complete
            var replies = await Task.WhenAll(deleteTasks);
            
            // Add replies to the result
            result.Replies.AddRange(replies.SelectMany(s => s));

            return result;
        }
        catch (ApiException ex)
        {
            return ex.ToError<DeleteImagesReply>();
        }
        catch (Exception ex)
        {
            return Result.Failure<DeleteImagesReply>(new InternalServerError(ex.Message));
        }
    }
}

internal static partial class Mapper
{
    public static IEnumerable<DeleteImagesReplyItem> Map(this ICollection<ImageDeleteResponseItem> items)
    {
        return items.Select(s => new DeleteImagesReplyItem()
        {
            Result = 
            {
                new Google.Protobuf.Collections.MapField<string, string>
                {
                    ["Deleted"] = s.Deleted ?? string.Empty,
                    ["Untagged"] = s.Untagged ?? string.Empty
                }
            }
        });
    }
}
