using FluentValidation;

namespace EvaluationService.Application.Commands.SubmitEvaluation;

public sealed class SubmitEvaluationValidator : AbstractValidator<SubmitEvaluationCommand>
{
    public SubmitEvaluationValidator()
    {
        RuleFor(x => x.EvaluationId).NotEmpty();
        RuleFor(x => x.Outcome).Must(o => o is "Approved" or "Rejected" or "PendingRevision");
        RuleFor(x => x.Score).InclusiveBetween(0, 100);
        RuleFor(x => x.ApprovedAmount).GreaterThan(0).When(x => x.Outcome == "Approved");
        RuleFor(x => x.Reason).NotEmpty().When(x => x.Outcome == "Rejected");
    }
}
