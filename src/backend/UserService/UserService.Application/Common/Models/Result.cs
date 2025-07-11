namespace UserService.Application.Common.Models
{
    public class Result
    {
        public bool Succeeded { get; set; }
        public string? Message { get; init; }
        public List<string> Errors { get; init; } = [];

        /// <summary>
        /// Creates a successful result with data and an optional message.
        /// </summary>
        public static Result Success(string message = "Operation succeeded.")
        {
            return new Result(true, message);
        }

        /// <summary>
        /// Creates a failed result with error messages and an optional general message.
        /// </summary>
        public static Result Failure(IEnumerable<string> errors, string message = "Operation failed.")
        {
            return new Result(false, message, errors);
        }

        public static Result Failure(string errors, string message = "Operation failed.")
        {
            return new Result(false, message, [errors]);
        }

        public Result(bool isSucceed, string? message = "Operation succeeded.")
        {
            Succeeded = isSucceed;
            Message = message;
        }

        public Result(bool isSucceed, string? message, IEnumerable<string> errors)
        {
            Succeeded = isSucceed;
            Message = message;
            Errors = [.. errors];
        }

        public Result()
        {

        }
    }

    /// <summary>
    /// Represents the outcome of an operation, indicating success or failure
    /// and providing data, messages, or errors.
    /// </summary>
    /// <typeparam name="T">The type of data returned on success.</typeparam>
    public class Result<T>
    {
        public bool Succeeded { get; init; }
        public T? Data { get; init; }
        public string Message { get; init; }
        public List<string> Errors { get; init; } = [];

        private Result(bool succeeded, T? data = default, string message = "", IEnumerable<string>? errors = null)
        {
            Succeeded = succeeded;
            Data = data;
            Message = message;
            Errors = errors?.ToList() ?? [];
        }

        /// <summary>
        /// Creates a successful result with data and an optional message.
        /// </summary>
        public static Result<T> Success(T data, string message = "Operation succeeded.")
        {
            return new Result<T>(true, data, message);
        }

        /// <summary>
        /// Creates a successful result without data, with an optional message.
        /// Useful for void operations.
        /// </summary>
        public static Result<T> Success(string message = "Operation succeeded.")
        {
            return new Result<T>(true, default, message);
        }

        /// <summary>
        /// Creates a failed result with error messages and an optional general message.
        /// </summary>
        public static Result<T> Failure(IEnumerable<string> errors, string message = "Operation failed.")
        {
            return new Result<T>(false, default, message, errors);
        }

        /// <summary>
        /// Creates a failed result with a single error message and an optional general message.
        /// </summary>
        public static Result<T> Failure(string error, string message = "Operation failed.")
        {
            return new Result<T>(false, default, message, [error]);
        }

        /// <summary>
        /// Creates a "not found" result, often used for queries where the resource does not exist.
        /// </summary>
        public static Result<T> NotFound(string message = "Resource not found.")
        {
            return new Result<T>(false, default, message, [message]);
        }
    }
}