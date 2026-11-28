using FluentValidation;
using Mediator;
using YourSolution.BuildingBlocks.Application.Exceptions;

namespace YourSolution.BuildingBlocks.Application.Behaviors;

/// <summary>统一在消息进入处理器之前执行 FluentValidation 校验。</summary>
public sealed class ValidationBehavior<TMessage, TResponse>(IEnumerable<IValidator<TMessage>> validators)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : class, IMessage
{
    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        if (validators.Any())
        {
            var context = new ValidationContext<TMessage>(message);
            var results = await Task.WhenAll(
                validators.Select(validator => validator.ValidateAsync(context, cancellationToken)));

            var failures = results
                .SelectMany(result => result.Errors)
                .Where(failure => failure is not null)
                .ToArray();

            if (failures.Length > 0)
            {
                var errors = failures
                    .GroupBy(
                        failure => string.IsNullOrEmpty(failure.PropertyName) ? "request" : failure.PropertyName,
                        StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(
                        group => group.Key,
                        group => group.Select(failure => failure.ErrorMessage).ToArray(),
                        StringComparer.OrdinalIgnoreCase);

                throw new RequestValidationException(errors);
            }
        }

        return await next(message, cancellationToken);
    }
}
