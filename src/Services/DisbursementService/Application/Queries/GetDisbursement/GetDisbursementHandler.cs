using DisbursementService.Application.Abstractions;
using MediatR;
using SharedKernel.Application;

namespace DisbursementService.Application.Queries.GetDisbursement;

public sealed class GetDisbursementHandler(IDisbursementReadRepository readRepository)
    : IRequestHandler<GetDisbursementQuery, Result<DisbursementDto>>
{
    public async Task<Result<DisbursementDto>> Handle(GetDisbursementQuery request, CancellationToken cancellationToken)
    {
        var dto = await readRepository.FindDtoByIdAsync(request.DisbursementId, cancellationToken);

        if (dto is null)
            return Result.Failure<DisbursementDto>($"Disbursement {request.DisbursementId} not found.");

        return Result.Success(dto);
    }
}
