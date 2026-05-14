using SharedKernel.Application;

namespace DisbursementService.Application.Queries.GetDisbursement;

public sealed record GetDisbursementQuery(Guid DisbursementId) : IQuery<DisbursementDto>;
