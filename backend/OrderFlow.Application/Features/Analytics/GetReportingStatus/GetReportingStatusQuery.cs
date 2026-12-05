using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Interfaces;

namespace OrderFlow.Application.Features.Analytics.GetReportingStatus;

/// <summary>
/// Frescura del almacén analítico. Los reportes son eventualmente consistentes: reflejan
/// los datos operativos hasta el inicio de la última corrida completa del sync.
/// </summary>
public record GetReportingStatusQuery : IRequest<ReportingStatusDto>;

/// <param name="DataAsOf">Inicio de la corrida más antigua entre los streams; null si alguno no corrió.</param>
public record ReportingStatusDto(DateTime? DataAsOf, IReadOnlyList<SyncStreamDto> Streams);

public record SyncStreamDto(string Stream, DateTime? Watermark, DateTime? LastSyncedAt, int LastRowsApplied);

public class GetReportingStatusQueryHandler : IRequestHandler<GetReportingStatusQuery, ReportingStatusDto>
{
    public const int StreamCount = 3;

    private readonly IReportingDbContext _db;

    public GetReportingStatusQueryHandler(IReportingDbContext db)
    {
        _db = db;
    }

    public async Task<ReportingStatusDto> Handle(GetReportingStatusQuery request, CancellationToken cancellationToken)
    {
        var streams = await _db.SyncStates
            .OrderBy(s => s.Stream)
            .Select(s => new SyncStreamDto(s.Stream, s.Watermark, s.LastSyncedAt, s.LastRowsApplied))
            .ToListAsync(cancellationToken);

        var dataAsOf = streams.Count == StreamCount && streams.All(s => s.LastSyncedAt.HasValue)
            ? streams.Min(s => s.LastSyncedAt)
            : null;

        return new ReportingStatusDto(dataAsOf, streams);
    }
}
