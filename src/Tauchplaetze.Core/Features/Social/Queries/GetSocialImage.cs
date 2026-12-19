using Tauchplaetze.Core.CrossCutting.UseCases;

namespace Tauchplaetze.Core.Features.Social.Queries;

/// <summary>Ein Bild für Instagram für die Auslieferung unter `/social/{datei}`. <c>null</c>, wenn es das Bild nicht gibt oder der Name ungültig ist.</summary>
public record GetSocialImageQuery(string File);

internal class GetSocialImageHandler(ISocialImageStore images) : IQueryHandler<GetSocialImageQuery, byte[]?>
{
    public async Task<byte[]?> Handle(GetSocialImageQuery query, CancellationToken ct = default) =>
        SocialImageFiles.IsValidName(query.File) ? await images.Load(query.File, ct) : null;
}
