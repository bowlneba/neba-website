using Neba.Api.Contracts.Series.CreatePointsListOverride;
using Neba.Api.Contracts.Series.CreateSeries;
using Neba.Api.Contracts.Series.CreateStageOverride;
using Neba.Api.Contracts.Series.EditPayouts;
using Neba.Api.Contracts.Series.EditPrizeFund;
using Neba.Api.Contracts.Series.EditSeries;
using Neba.Api.Contracts.Series.EditSeriesLogo;
using Neba.Api.Contracts.Series.GetPrizeFund;
using Neba.Api.Contracts.Series.GetSeries;
using Neba.Api.Contracts.Series.GetSeriesAdvancement;
using Neba.Api.Contracts.Series.GetSeriesAdvancers;
using Neba.Api.Contracts.Series.ListSeries;
using Neba.Api.Contracts.Series.ListSeriesFinales;
using Neba.Api.Contracts.Series.ListStageResults;
using Neba.Api.Contracts.Series.ListStageSquads;
using Neba.Api.Contracts.Series.MakeFinaleOfficial;
using Neba.Api.Contracts.Series.MakePointsListOfficial;
using Neba.Api.Contracts.Series.MakeStageOfficial;
using Neba.Api.Contracts.Series.PickStageSquad;
using Neba.Api.Contracts.Series.RecomputePointsList;
using Neba.Api.Contracts.Series.RecomputeSeriesAdvancement;
using Neba.Api.Contracts.Series.ReplaceFinalist;
using Neba.Api.Contracts.Series.SetFinaleOrder;
using Neba.Api.Contracts.Uploads;

using Refit;

namespace Neba.Api.Contracts.Series;

/// <summary>
/// Defines the Series API contract.
/// </summary>
public interface ISeriesApi
{
    /// <summary>Lists every Series, newest season first.</summary>
    [Get("/series")]
    Task<IApiResponse<CollectionResponse<SeriesSummaryResponse>>> ListSeriesAsync(CancellationToken cancellationToken = default);

    /// <summary>Lists the Finale of every Series that has one, soonest first. Used by the tournament list.</summary>
    [Get("/series/finales")]
    Task<IApiResponse<CollectionResponse<SeriesFinaleSummaryResponse>>> ListSeriesFinalesAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets a Series and its tournament schedule.</summary>
    [Get("/series/{seriesId}")]
    Task<IApiResponse<SeriesDetailResponse>> GetSeriesAsync(string seriesId, CancellationToken cancellationToken = default);

    /// <summary>Creates a Series. Requires Series.CreateSeries.</summary>
    [Post("/series")]
    Task<IApiResponse<CreatedSeriesResponse>> CreateSeriesAsync(CreateSeriesRequest request, CancellationToken cancellationToken = default);

    /// <summary>Saves a Series' name, full tournament list and Finale. Requires Series.EditSeries.</summary>
    [Put("/series/{seriesId}")]
    Task<IApiResponse> EditSeriesAsync(string seriesId, EditSeriesRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deletes an unlocked Series and its tournaments. Requires Series.DeleteSeries.</summary>
    [Delete("/series/{seriesId}")]
    Task<IApiResponse> DeleteSeriesAsync(string seriesId, CancellationToken cancellationToken = default);

    /// <summary>Stages a logo file. Requires Series.CreateSeries, Series.EditSeries, or Series.EditSeriesLogo.</summary>
    [Multipart]
    [Post("/series/logo")]
    Task<IApiResponse<UploadedFileResponse>> UploadSeriesLogoAsync([AliasAs("file")] StreamPart file, CancellationToken cancellationToken = default);

    /// <summary>Replaces or removes the logo only. Requires Series.EditSeriesLogo. Works while locked.</summary>
    [Put("/series/{seriesId}/logo")]
    Task<IApiResponse> EditSeriesLogoAsync(string seriesId, EditSeriesLogoRequest request, CancellationToken cancellationToken = default);

    /// <summary>Gets each tournament's status, output and markers, with amounts and the Finale's state, and the Version writes must send. Requires Series.EditSeries, Series.MakeStageOfficial or Series.ManageFinale.</summary>
    [Get("/series/{seriesId}/advancement")]
    Task<IApiResponse<SeriesAdvancementResponse>> GetSeriesAdvancementAsync(string seriesId, CancellationToken cancellationToken = default);

    /// <summary>Gets the bowlers who advanced out of each settled tournament, with saved payouts and the Champion. Public.</summary>
    [Get("/series/{seriesId}/advancers")]
    Task<IApiResponse<SeriesAdvancersResponse>> GetSeriesAdvancersAsync(string seriesId, CancellationToken cancellationToken = default);

    /// <summary>Recomputes from a tournament to the end. Requires Series.EditSeries.</summary>
    [Post("/series/{seriesId}/stages/{stageId}/recomputations")]
    Task<IApiResponse> RecomputeSeriesAdvancementAsync(string seriesId, string stageId, RecomputeSeriesAdvancementRequest request, CancellationToken cancellationToken = default);

    /// <summary>Marks a reviewed tournament Official; the Placement tournament saves payouts. Requires Series.MakeStageOfficial.</summary>
    [Put("/series/{seriesId}/stages/{stageId}/official")]
    Task<IApiResponse> MakeStageOfficialAsync(string seriesId, string stageId, MakeStageOfficialRequest request, CancellationToken cancellationToken = default);

    /// <summary>Picks a Survivor tournament's squad. Requires Series.EditSeries.</summary>
    [Put("/series/{seriesId}/stages/{stageId}/squad")]
    Task<IApiResponse> PickStageSquadAsync(string seriesId, string stageId, PickStageSquadRequest request, CancellationToken cancellationToken = default);

    /// <summary>Adds a bowler to a Qualifying tournament or clears a slot. Requires Series.ManageAdvancement.</summary>
    [Post("/series/{seriesId}/stages/{stageId}/overrides")]
    Task<IApiResponse<CreatedStageOverrideResponse>> CreateStageOverrideAsync(string seriesId, string stageId, CreateStageOverrideRequest request, CancellationToken cancellationToken = default);

    /// <summary>Removes an override. Requires Series.ManageAdvancement.</summary>
    [Delete("/series/{seriesId}/stages/{stageId}/overrides/{overrideId}")]
    Task<IApiResponse> RemoveStageOverrideAsync(string seriesId, string stageId, string overrideId, [Query] int version, CancellationToken cancellationToken = default);

    /// <summary>Marks the Bowler of the Year point list Official. Requires Series.MakeStageOfficial.</summary>
    [Put("/series/{seriesId}/points-list/official")]
    Task<IApiResponse> MakePointsListOfficialAsync(string seriesId, MakePointsListOfficialRequest request, CancellationToken cancellationToken = default);

    /// <summary>Recomputes from the Bowler of the Year point list to the end. Requires Series.EditSeries.</summary>
    [Post("/series/{seriesId}/points-list/recomputations")]
    Task<IApiResponse> RecomputePointsListAsync(string seriesId, RecomputePointsListRequest request, CancellationToken cancellationToken = default);

    /// <summary>Adds a bowler to the point list or clears one. Requires Series.ManageAdvancement.</summary>
    [Post("/series/{seriesId}/points-list/overrides")]
    Task<IApiResponse<CreatedPointsListOverrideResponse>> CreatePointsListOverrideAsync(string seriesId, CreatePointsListOverrideRequest request, CancellationToken cancellationToken = default);

    /// <summary>Removes a point list override. Requires Series.ManageAdvancement.</summary>
    [Delete("/series/{seriesId}/points-list/overrides/{overrideId}")]
    Task<IApiResponse> RemovePointsListOverrideAsync(string seriesId, string overrideId, [Query] int version, CancellationToken cancellationToken = default);

    /// <summary>Lists the result rows of the Series tournament, for the add-bowler picker. Requires Series.ManageAdvancement.</summary>
    [Get("/series/{seriesId}/stages/{stageId}/results")]
    Task<IApiResponse<CollectionResponse<StageResultSummaryResponse>>> ListStageResultsAsync(string seriesId, string stageId, CancellationToken cancellationToken = default);

    /// <summary>Lists the squads of the Series tournament, for the squad picker. Requires Series.EditSeries.</summary>
    [Get("/series/{seriesId}/stages/{stageId}/squads")]
    Task<IApiResponse<CollectionResponse<StageSquadSummaryResponse>>> ListStageSquadsAsync(string seriesId, string stageId, CancellationToken cancellationToken = default);

    /// <summary>Gets the prize fund and saved payouts. Requires Series.ManagePayouts.</summary>
    [Get("/series/{seriesId}/prize-fund")]
    Task<IApiResponse<PrizeFundResponse>> GetPrizeFundAsync(string seriesId, CancellationToken cancellationToken = default);

    /// <summary>Replaces the prize fund. Requires Series.ManagePayouts.</summary>
    [Put("/series/{seriesId}/prize-fund")]
    Task<IApiResponse> EditPrizeFundAsync(string seriesId, EditPrizeFundRequest request, CancellationToken cancellationToken = default);

    /// <summary>Corrects saved payouts. Requires Series.ManagePayouts.</summary>
    [Put("/series/{seriesId}/payouts")]
    Task<IApiResponse> EditPayoutsAsync(string seriesId, EditPayoutsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Swaps a finalist with a bowler below the cut. Requires Series.ManageFinale.</summary>
    [Post("/series/{seriesId}/finale/replacements")]
    Task<IApiResponse> ReplaceFinalistAsync(string seriesId, ReplaceFinalistRequest request, CancellationToken cancellationToken = default);

    /// <summary>Saves the Finale finishing order. Requires Series.ManageFinale.</summary>
    [Put("/series/{seriesId}/finale/finishing-order")]
    Task<IApiResponse> SetFinaleOrderAsync(string seriesId, SetFinaleOrderRequest request, CancellationToken cancellationToken = default);

    /// <summary>Marks the Finale Official and saves finalist payouts. Requires Series.MakeStageOfficial.</summary>
    [Put("/series/{seriesId}/finale/official")]
    Task<IApiResponse> MakeFinaleOfficialAsync(string seriesId, MakeFinaleOfficialRequest request, CancellationToken cancellationToken = default);
}