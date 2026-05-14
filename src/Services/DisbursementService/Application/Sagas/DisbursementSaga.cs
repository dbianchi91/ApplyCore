using DisbursementService.Contracts;
using EvaluationService.Contracts;
using MassTransit;

namespace DisbursementService.Application.Sagas;

public sealed class DisbursementSaga : MassTransitStateMachine<DisbursementSagaState>
{
    public State EligibilityVerification { get; private set; } = null!;
    public State LegalApproval { get; private set; } = null!;
    public State PaymentEmission { get; private set; } = null!;
    public State Compensating { get; private set; } = null!;

    public Event<EvaluationCompletedIntegrationEvent> EvaluationApproved { get; private set; } = null!;
    public Event<EligibilityVerified> EligibilityVerified { get; private set; } = null!;
    public Event<EligibilityFailed> EligibilityFailed { get; private set; } = null!;
    public Event<LegalApprovalGranted> LegalApprovalGranted { get; private set; } = null!;
    public Event<LegalApprovalDenied> LegalApprovalDenied { get; private set; } = null!;
    public Event<PaymentEmitted> PaymentEmitted { get; private set; } = null!;
    public Event<PaymentFailed> PaymentFailed { get; private set; } = null!;

    public DisbursementSaga()
    {
        InstanceState(x => x.CurrentState);

        Event(() => EvaluationApproved, x =>
            x.CorrelateById(ctx => ctx.Message.ApplicationId));

        Event(() => EligibilityVerified, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => EligibilityFailed, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => LegalApprovalGranted, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => LegalApprovalDenied, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => PaymentEmitted, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => PaymentFailed, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));

        Initially(
            When(EvaluationApproved)
                .Then(ctx =>
                {
                    ctx.Saga.ApplicationId = ctx.Message.ApplicationId;
                    ctx.Saga.ApprovedAmount = ctx.Message.ApprovedAmount ?? 0m;
                    ctx.Saga.StartedAt = DateTimeOffset.UtcNow;
                })
                .PublishAsync(ctx => ctx.Init<IVerifyEligibilityCommand>(new
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    ctx.Saga.ApplicationId,
                    ctx.Saga.ApprovedAmount
                }))
                .TransitionTo(EligibilityVerification));

        During(EligibilityVerification,
            When(EligibilityVerified)
                .PublishAsync(ctx => ctx.Init<IRequestLegalApprovalCommand>(new
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    ctx.Saga.ApplicationId
                }))
                .TransitionTo(LegalApproval),
            When(EligibilityFailed)
                .Then(ctx => ctx.Saga.FailureReason = ctx.Message.Reason)
                .TransitionTo(Compensating)
                .Then(ctx => CompensateAsync(ctx)));

        During(LegalApproval,
            When(LegalApprovalGranted)
                .PublishAsync(ctx => ctx.Init<IEmitPaymentCommand>(new
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    ctx.Saga.ApplicationId,
                    Amount = ctx.Saga.ApprovedAmount,
                    TrancheNumber = 1
                }))
                .TransitionTo(PaymentEmission),
            When(LegalApprovalDenied)
                .Then(ctx => ctx.Saga.FailureReason = ctx.Message.Reason)
                .TransitionTo(Compensating)
                .Then(ctx => CompensateAsync(ctx)));

        During(PaymentEmission,
            When(PaymentEmitted)
                .Then(ctx => ctx.Saga.CompletedAt = DateTimeOffset.UtcNow)
                .ThenAsync(ctx => ctx.Publish(new DisbursementCompletedIntegrationEvent(
                    ctx.Saga.CorrelationId, ctx.Saga.ApplicationId, ctx.Saga.CompletedAt!.Value)))
                .Finalize(),
            When(PaymentFailed)
                .Then(ctx => ctx.Saga.FailureReason = ctx.Message.Reason)
                .TransitionTo(Compensating)
                .Then(ctx => CompensateAsync(ctx)));

        SetCompletedWhenFinalized();
    }

    private static void CompensateAsync(BehaviorContext<DisbursementSagaState> ctx)
    {
        ctx.Publish(new DisbursementFailedIntegrationEvent(
            ctx.Saga.CorrelationId, ctx.Saga.ApplicationId,
            ctx.Saga.FailureReason ?? "Unknown", DateTimeOffset.UtcNow));
    }
}
