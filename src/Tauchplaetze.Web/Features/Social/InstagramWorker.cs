using System.Globalization;
using Microsoft.Extensions.Localization;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Core.Features.Social.Commands;
using Tauchplaetze.Web.CrossCutting.Jobs;
using Tauchplaetze.Web.Localization;

namespace Tauchplaetze.Web.Features.Social;

/// <summary>Startet täglich zur Zeit aus <see cref="JobSchedules.Instagram"/> den Command `PublishInstagram` mit den deutschen Texten. Enthält keine Fachlogik (ADR-006).</summary>
internal class InstagramWorker(JobRunner runner, TimeProvider time, ILogger<InstagramWorker> logger)
    : DailyWorker(JobName.Instagram, JobSchedules.Instagram, runner, time, logger)
{
    private const string Culture = "de";

    protected override async Task<JobResult> Run(IServiceProvider services, CancellationToken ct)
    {
        var texts = Texts(services.GetRequiredService<IStringLocalizer<ForecastStrings>>());
        var result = await services.GetRequiredService<ICommandHandler<PublishInstagramCommand, PublishInstagramResult>>()
            .Handle(new PublishInstagramCommand(texts), ct);
        return result switch
        {
            { Error: { } error } => JobResult.Failed(error, ("posted", result.Posted)),
            { Posted: 0, Skipped: 0 } => JobResult.Idle,
            _ => JobResult.Done(("posted", result.Posted), ("skipped", result.Skipped)),
        };
    }

    internal static SocialTexts Texts(IStringLocalizer<ForecastStrings> strings)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(Culture);
        try
        {
            return new SocialTexts(
                Culture,
                strings["Social_StoryLabel"],
                strings["Social_WeekendLabel"],
                strings["Social_WeekendDays"],
                strings["Social_WeekendTitle"],
                strings["Social_Water"],
                strings["Profile_Thermocline_Short"],
                strings["Tile_Wind"],
                strings["Wind_Value"],
                strings["Social_Thermocline"],
                strings["Profile_Undetermined"],
                strings["Profile_Mixed"],
                strings["Social_BelowClearer"],
                strings["Social_WeekendDetails"],
                strings["Social_Photo"],
                strings["Social_AllSites"],
                strings["Social_Disclaimer"],
                strings["Social_Caption"],
                strings["Social_CaptionLine"],
                Enum.GetValues<ReasonCode>()
                    .Select(code => (Code: code, Text: strings[$"Reason_{code}_Short"]))
                    .Where(r => !r.Text.ResourceNotFound)
                    .ToDictionary(r => r.Code, r => r.Text.Value));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
