using System.Globalization;
using Microsoft.Extensions.Localization;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Core.Features.Social.Commands;
using Tauchplaetze.Core.Features.Susv;
using Tauchplaetze.Web.CrossCutting.Jobs;
using Tauchplaetze.Web.Localization;

namespace Tauchplaetze.Web.Features.Social;

/// <summary>Startet täglich zu den Zeiten aus <see cref="JobSchedules.Instagram"/> den Command `PublishInstagram` mit den deutschen Texten. Enthält keine Fachlogik (ADR-006).</summary>
internal class InstagramWorker(JobRunner runner, TimeProvider time, ILogger<InstagramWorker> logger)
    : DailyWorker(JobName.Instagram, JobSchedules.Instagram, runner, time, logger)
{
    private const string Culture = "de";

    /// <summary>
    /// Postet gleich nach einer Bestätigung die neuen Einträge des SUSV (Story 013), ohne Story, Ausblick und Echolot.
    /// Läuft gerade ein Lauf, holt der nächste Termin den Eintrag nach.
    /// </summary>
    public void StartSusvNow() => StartNow((services, ct) => Publish(services, onlySusv: true, ct));

    protected override Task<JobResult> Run(IServiceProvider services, CancellationToken ct) => Publish(services, onlySusv: false, ct);

    private static async Task<JobResult> Publish(IServiceProvider services, bool onlySusv, CancellationToken ct)
    {
        var texts = Texts(
            services.GetRequiredService<IStringLocalizer<ForecastStrings>>(),
            services.GetRequiredService<IStringLocalizer<DiveSiteStrings>>(),
            services.GetRequiredService<IStringLocalizer<FillingStationStrings>>());
        var result = await services.GetRequiredService<ICommandHandler<PublishInstagramCommand, PublishInstagramResult>>()
            .Handle(new PublishInstagramCommand(texts, onlySusv), ct);
        return result switch
        {
            { Error: { } error } => JobResult.Failed(error, ("posted", result.Posted)),
            { Posted: 0, Skipped: 0 } => JobResult.Idle,
            _ => JobResult.Done(("posted", result.Posted), ("skipped", result.Skipped)),
        };
    }

    private static readonly SusvTopic[] Projects = [.. Enum.GetValues<SusvTopic>().Where(topic => topic != SusvTopic.Restriction)];

    private static SocialTexts Texts(IStringLocalizer<ForecastStrings> strings, IStringLocalizer<DiveSiteStrings> site, IStringLocalizer<FillingStationStrings> station)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(Culture);
        try
        {
            return new SocialTexts
            {
                Culture = Culture,
                StoryLabel = strings["Social_StoryLabel"],
                WeekendLabel = strings["Social_WeekendLabel"],
                WeekendDays = strings["Social_WeekendDays"],
                WeekendTitle = strings["Social_WeekendTitle"],
                WaterLabel = strings["Social_Water"],
                VisibilityLabel = strings["Social_Visibility"],
                ThermoclineLabel = strings["Profile_Thermocline_Short"],
                WindLabel = strings["Tile_Wind"],
                WindValue = strings["Wind_Value"],
                VisibilityValue = strings["Social_VisibilityValue"],
                ThermoclineValue = strings["Social_ThermoclineValue"],
                Thermocline = strings["Social_Thermocline"],
                ThermoclineUndetermined = strings["Profile_Undetermined"],
                Mixed = strings["Profile_Mixed"],
                BelowClearer = strings["Social_BelowClearer"],
                Photo = strings["Social_Photo"],
                AllSites = strings["Social_AllSites"],
                Disclaimer = strings["Social_Disclaimer"],
                Sources = strings["Social_Sources"],
                Caption = strings["Social_Caption"],
                CaptionLine = strings["Social_CaptionLine"],
                FeatureLabel = strings["Social_FeatureLabel"],
                FeatureFooter = strings["Social_FeatureFooter"],
                FeatureCaption = strings["Social_FeatureCaption"],
                NewSiteBadge = strings["Social_NewSiteBadge"],
                NewSiteLabel = strings["Social_NewSiteLabel"],
                NewSiteFooter = strings["Social_NewSiteFooter"],
                NewSiteCaption = strings["Social_NewSiteCaption"],
                ChipDepth = strings["Social_ChipDepth"],
                ChipEntryPoints = strings["Social_ChipEntryPoints"],
                ChipSketch = strings["Social_ChipSketch"],
                ChipApproach = strings["Social_ChipApproach"],
                StationNewBadge = strings["Social_StationNewBadge"],
                StationDescribedBadge = strings["Social_StationDescribedBadge"],
                StationFooter = strings["Social_StationFooter"],
                StationNewCaption = strings["Social_StationNewCaption"],
                StationDescribedCaption = strings["Social_StationDescribedCaption"],
                StationGases = strings["Social_StationGases"],
                ChipOutdoor = station["Outdoor"],
                ChipAccess = strings["Social_ChipAccess"],
                ChipMembers = strings["Social_ChipMembers"],
                ChipHours = strings["Social_ChipHours"],
                ChipPrices = strings["Social_ChipPrices"],
                ChipRequirements = strings["Social_ChipRequirements"],
                ChipInstructions = strings["Social_ChipInstructions"],
                Gases = Enum.GetValues<FillingGas>().ToDictionary(gas => gas, gas => station[$"Gas_{gas}"].Value),
                StationOperators = Enum.GetValues<FillingStationOperator>().ToDictionary(o => o, o => station[$"Operator_{o}"].Value),
                SusvLabel = strings["Social_SusvLabel"],
                SusvSite = strings["Social_SusvSite"],
                SusvSites = strings["Social_SusvSites"],
                SusvMoreSites = strings["Social_SusvMoreSites"],
                SusvSource = strings["Social_SusvSource"],
                SusvCaption = strings["Social_SusvCaption"],
                SusvFrom = site["Notice_From"],
                SusvUntil = site["Notice_Until"],
                SusvPeriod = site["Notice_Period"],
                SusvYearly = site["Notice_Yearly"],
                SusvKinds = Enum.GetValues<NoticeKind>().ToDictionary(kind => kind, kind => site[$"Notice_{kind}"].Value),
                SusvTopicBadges = Projects.ToDictionary(topic => topic, topic => site[$"Susv_Feature_{topic}"].Value),
                SusvTopicTexts = Projects.ToDictionary(topic => topic, topic => site[$"Susv_{topic}"].Value),
                Visibility = Enum.GetValues<VisibilityIndicator>()
                    .Where(level => level != VisibilityIndicator.Unknown)
                    .ToDictionary(level => level, level => strings[$"Social_Visibility_{level}"].Value),
                ShortReasons = Enum.GetValues<ReasonCode>()
                    .Select(code => (Code: code, Text: strings[$"Reason_{code}_Short"]))
                    .Where(r => !r.Text.ResourceNotFound)
                    .ToDictionary(r => r.Code, r => r.Text.Value),
            };
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
