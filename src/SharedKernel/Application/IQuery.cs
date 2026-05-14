using MediatR;

namespace SharedKernel.Application;

public interface IQuery<TResponse> : IRequest<Result<TResponse>>;
