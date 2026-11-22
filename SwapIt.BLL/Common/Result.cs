using System.Collections.Generic;

namespace SwapIt.BLL.Common
{
    public class Result
    {
        public bool IsSuccess { get; }
        public ErrorCode ErrorCode { get; }
        public string Message { get; }
        public IDictionary<string, string[]>? Errors { get; }

        protected Result(bool isSuccess, ErrorCode errorCode, string message, IDictionary<string, string[]>? errors = null)
        {
            IsSuccess = isSuccess;
            ErrorCode = errorCode;
            Message = message;
            Errors = errors;
        }

        public static Result Ok() => new(true, ErrorCode.None, string.Empty);

        public static Result Fail(ErrorCode errorCode, string message, IDictionary<string, string[]>? errors = null) =>
            new(false, errorCode, message, errors);

        public static Result<T> Ok<T>(T data) => Result<T>.Ok(data);

        public static Result<T> Fail<T>(ErrorCode errorCode, string message, IDictionary<string, string[]>? errors = null) =>
            Result<T>.Fail(errorCode, message, errors);
    }

    public class Result<T> : Result
    {
        public T? Data { get; }
        public T Value => Data!;

        private Result(bool isSuccess, T? data, ErrorCode errorCode, string message, IDictionary<string, string[]>? errors = null)
            : base(isSuccess, errorCode, message, errors)
        {
            Data = data;
        }

        public static Result<T> Ok(T data) => new(true, data, ErrorCode.None, string.Empty);

        public new static Result<T> Fail(ErrorCode errorCode, string message, IDictionary<string, string[]>? errors = null) =>
            new(false, default, errorCode, message, errors);

        public static implicit operator Result<T>(T data) => Ok(data);
    }
}
