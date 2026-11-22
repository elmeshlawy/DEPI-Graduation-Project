namespace SwapIt.BLL.Common
{
    public enum ErrorCode
    {
        None = 0,
        NotFound = 1,
        ValidationError = 2,
        Unauthorized = 3,
        Forbidden = 4,
        Conflict = 5,
        InvalidOperation = 6,
        StorageError = 7,
        DatabaseError = 8,
        SecurityViolation = 9
    }
}
