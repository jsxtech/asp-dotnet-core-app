using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;

static class UserEndpoints
{
    private const string UsersCacheTag = "users";

    public static void MapUserEndpoints(this WebApplication app)
    {
        var users = app.MapGroup("/api/users").WithTags("Users");
        
        users.MapGet("", GetUsers).CacheOutput(p => p.SetVaryByQuery("page", "pageSize").Expire(TimeSpan.FromSeconds(AppConstants.UsersCacheExpirationSeconds)).Tag(UsersCacheTag));
        users.MapGet("/search", SearchUsers);
        users.MapGet("/{id}", GetUserById);
        users.MapPost("", CreateUser);
        users.MapPut("/{id}", UpdateUser);
        users.MapDelete("/{id}", DeleteUser);
        users.MapPost("/bulk", BulkCreateUsers);
    }

    static async Task<IResult> GetUsers(AppDbContext db, ILogger<Program> logger, int page = 1, int pageSize = AppConstants.DefaultPageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, AppConstants.MaxPageSize);
        logger.LogDebug("Fetching users: page={Page}, pageSize={PageSize}", page, pageSize);
        
        var total = await db.Users.CountAsync(ct);
        var offset = Math.Min((long)(page - 1) * pageSize, total);
        var users = await db.Users.AsNoTracking()
            .OrderByDescending(u => u.CreatedAt)
            .ThenByDescending(u => u.Id)
            .Skip((int)offset)
            .Take(pageSize)
            .Select(u => new UserResponse(u.Id, u.Name, u.CreatedAt, u.UpdatedAt))
            .ToListAsync(ct);
        
        return Results.Ok(ApiResponse<PaginatedResponse<UserResponse>>.Ok(new PaginatedResponse<UserResponse>(users, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize))));
    }

    static async Task<IResult> SearchUsers(AppDbContext db, string? name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) 
            return Results.BadRequest(ApiResponse<object?>.Fail("Name parameter required"));
        
        var trimmedName = name.Trim();
        if (trimmedName.Length > AppConstants.MaxNameLength)
            return Results.BadRequest(ApiResponse<object?>.Fail($"Name must not exceed {AppConstants.MaxNameLength} characters"));
        
        var escapedName = trimmedName.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        var users = await db.Users.AsNoTracking()
            .Where(u => EF.Functions.ILike(u.Name, $"%{escapedName}%", "\\"))
            .OrderBy(u => u.Name)
            .ThenBy(u => u.Id)
            .Take(AppConstants.SearchResultLimit)
            .Select(u => new UserResponse(u.Id, u.Name, u.CreatedAt, u.UpdatedAt))
            .ToListAsync(ct);
        
        return Results.Ok(ApiResponse<IEnumerable<UserResponse>>.Ok(users));
    }

    static async Task<IResult> GetUserById(int id, AppDbContext db, CancellationToken ct)
    {
        if (id <= 0) return Results.BadRequest(ApiResponse<object?>.Fail("Invalid user ID"));
        
        var user = await db.Users.FindAsync(new object[] { id }, ct);
        return user is not null 
            ? Results.Ok(ApiResponse<UserResponse>.Ok(UserResponse.From(user)))
            : Results.NotFound(ApiResponse<object?>.Fail("User not found"));
    }

    static async Task<IResult> CreateUser(UserDto dto, AppDbContext db, UserValidator validator, IOutputCacheStore cache, CancellationToken ct)
    {
        var user = new User { Name = dto.Name?.Trim() ?? string.Empty };
        var validation = await validator.ValidateAsync(user, ct);
        if (!validation.IsValid) return Results.BadRequest(ApiResponse<object?>.Fail(string.Join("; ", validation.Errors.Select(e => e.ErrorMessage))));
        
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        await cache.EvictByTagAsync(UsersCacheTag, CancellationToken.None);
        return Results.Created($"/api/users/{user.Id}", ApiResponse<UserResponse>.Ok(UserResponse.From(user)));
    }

    static async Task<IResult> UpdateUser(int id, UserDto dto, AppDbContext db, UserValidator validator, IOutputCacheStore cache, CancellationToken ct)
    {
        if (id <= 0) return Results.BadRequest(ApiResponse<object?>.Fail("Invalid user ID"));
        
        var user = await db.Users.FindAsync(new object[] { id }, ct);
        if (user is null) return Results.NotFound(ApiResponse<object?>.Fail("User not found"));
        
        user.Name = dto.Name?.Trim() ?? string.Empty;
        var validation = await validator.ValidateAsync(user, ct);
        if (!validation.IsValid) return Results.BadRequest(ApiResponse<object?>.Fail(string.Join("; ", validation.Errors.Select(e => e.ErrorMessage))));
        
        await db.SaveChangesAsync(ct);
        await cache.EvictByTagAsync(UsersCacheTag, CancellationToken.None);
        return Results.Ok(ApiResponse<UserResponse>.Ok(UserResponse.From(user)));
    }

    static async Task<IResult> DeleteUser(int id, AppDbContext db, IOutputCacheStore cache, CancellationToken ct)
    {
        if (id <= 0) return Results.BadRequest(ApiResponse<object?>.Fail("Invalid user ID"));
        
        var user = await db.Users.FindAsync(new object[] { id }, ct);
        if (user is null) return Results.NotFound(ApiResponse<object?>.Fail("User not found"));
        
        db.Users.Remove(user);
        await db.SaveChangesAsync(ct);
        await cache.EvictByTagAsync(UsersCacheTag, CancellationToken.None);
        return Results.NoContent();
    }

    static async Task<IResult> BulkCreateUsers(List<UserDto?>? dtos, AppDbContext db, UserValidator validator, IOutputCacheStore cache, CancellationToken ct)
    {
        if (dtos is null || dtos.Count == 0)
            return Results.BadRequest(ApiResponse<object?>.Fail("Request must contain at least one user"));
        
        if (dtos.Count > AppConstants.MaxBulkUsers) 
            return Results.BadRequest(ApiResponse<object?>.Fail($"Maximum {AppConstants.MaxBulkUsers} users per request"));
        
        var users = dtos.Select(dto => new User { Name = dto?.Name?.Trim() ?? string.Empty }).ToList();
        var validationTasks = users.Select(u => validator.ValidateAsync(u, ct));
        var validationResults = await Task.WhenAll(validationTasks);
        
        var errors = validationResults
            .Select((r, index) => new { r, index })
            .Where(x => !x.r.IsValid)
            .SelectMany(x => x.r.Errors.Select(e => $"User[{x.index}]: {e.ErrorMessage}"))
            .ToList();
        
        if (errors.Count > 0) 
            return Results.BadRequest(ApiResponse<object?>.Fail(string.Join("; ", errors)));
        
        db.Users.AddRange(users);
        await db.SaveChangesAsync(ct);
        await cache.EvictByTagAsync(UsersCacheTag, CancellationToken.None);
        
        return Results.Created("/api/users/bulk", ApiResponse<IEnumerable<UserResponse>>.Ok(users.Select(UserResponse.From)));
    }
}
