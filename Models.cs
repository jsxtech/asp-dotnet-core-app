#nullable enable

record UserDto(string Name);

record UserResponse(int Id, string Name, DateTime CreatedAt, DateTime UpdatedAt)
{
    public static UserResponse From(User user) => new(user.Id, user.Name, user.CreatedAt, user.UpdatedAt);
}

record PaginatedResponse<T>(IEnumerable<T> Data, int Page, int PageSize, int Total, int TotalPages);

record ApiResponse<T>(bool Success, T? Data, string? Error)
{
    public static ApiResponse<T> Ok(T data) => new(true, data, null);
    public static ApiResponse<T> Fail(string error) => new(false, default, error);
}

record User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
