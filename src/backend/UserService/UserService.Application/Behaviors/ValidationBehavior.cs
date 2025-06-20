// Ignore Spelling: validators

using FluentValidation;

using MediatR;

using UserService.Application.Common.Models;

namespace UserService.Application.Behaviors
{
    /// <summary>
    /// MediatR pipeline behavior for validating requests using FluentValidation.
    /// It checks if there are any validators defined for the current request
    /// and collects all validation failures.
    /// </summary>
    /// <typeparam name="TRequest">The type of the request (e.g., a Command or Query).</typeparam>
    /// <typeparam name="TResponse">The type of the response from the handler.</typeparam>
    public class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators) : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        private readonly IEnumerable<IValidator<TRequest>> _validators = validators;

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            if (_validators.Any())
            {
                var context = new ValidationContext<TRequest>(request);
                var validationResults = await Task.WhenAll(_validators.Select(v => v.ValidateAsync(context, cancellationToken)));
                var failures = validationResults
                    .Where(r => r.Errors.Count != 0)
                    .SelectMany(r => r.Errors)
                    .Select(f => f.ErrorMessage)
                    .ToList();

                if (failures.Count != 0)
                {
                    // If the response type is a Result<T>, we can return a Failure result.
                    // Otherwise, we might throw an exception (e.g., ValidationException).
                    if (typeof(TResponse).IsGenericType && typeof(TResponse).GetGenericTypeDefinition() == typeof(Result<>))
                    {
                        var failureResult = typeof(Result<>)
                            .MakeGenericType(typeof(TResponse).GetGenericArguments()[0])
                            .GetMethod(nameof(Result<object>.Failure), [typeof(IEnumerable<string>), typeof(string)])
                            ?.Invoke(null, [failures, "Validation failed for the request."]);

                        if (failureResult != null)
                        {
                            return (TResponse)failureResult;
                        }
                    }
                    // Fall back to throwing an exception if the response type is not Result<T> or if reflection fails
                    throw new ValidationException(failures.First(), failures.Skip(1).ToArray()); // FluentValidation's ValidationException
                }
            }
            return await next(cancellationToken);
        }
    }
}
