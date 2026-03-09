#nullable enable
using Microsoft.EntityFrameworkCore;

static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
    {
        var users = app.MapGroup("/api/users").WithTags("Users");
        
        users.MapGet("", GetUsers).CacheOutput(p => p.SetVaryByQuery("page", "pageSize").Expire(TimeSpan.FromSeconds(AppConstants.UsersCacheExpirationSeconds)));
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
        logger.LogInformation("Fetching users: page={Page}, pageSize={PageSize}", page, pageSize);
        
        var total = await db.Users.CountAsync(ct);
        var users = await db.Users
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => UserResponse.From(u))
            .ToListAsync(ct);
        
        return Results.Ok(new PaginatedResponse<UserResponse>(users, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize)));
    }

    static async Task<IResult> SearchUsers(AppDbContext db, string? name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) 
            return Results.BadRequest(ApiResponse<object?>.Fail("Name parameter required"));
        
        if (name.Length > AppConstants.MaxNameLength)
            return Results.BadRequest(ApiResponse<object?>.Fail($"Name must not exceed {AppConstants.MaxNameLength} characters"));
        
        var users = await db.Users
            .Where(u => u.Name.Contains(name))
            .OrderBy(u => u.Name)
            .Take(AppConstants.SearchResultLimit)
            .Select(u => UserResponse.From(u))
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

    static async Task<IResult> CreateUser(UserDto dto, AppDbContext db, UserValidator validator, CancellationToken ct)
    {
        var user = new User { Name = dto.Name };
        var validation = await validator.ValidateAsync(user, ct);
        if (!validation.IsValid) return Results.ValidationProblem(validation.ToDictionary());
        
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/users/{user.Id}", ApiResponse<UserResponse>.Ok(UserResponse.From(user)));
    }

    static async Task<IResult> UpdateUser(int id, UserDto dto, AppDbContext db, UserValidator validator, CancellationToken ct)
    {
        if (id <= 0) return Results.BadRequest(ApiResponse<object?>.Fail("Invalid user ID"));
        
        var user = await db.Users.FindAsync(new object[] { id }, ct);
        if (user is null) return Results.NotFound(ApiResponse<object?>.Fail("User not found"));
        
        user.Name = dto.Name;
        var validation = await validator.ValidateAsync(user, ct);
        if (!validation.IsValid) return Results.ValidationProblem(validation.ToDictionary());
        
        await db.SaveChangesAsync(ct);
        return Results.Ok(ApiResponse<UserResponse>.Ok(UserResponse.From(user)));
    }

    static async Task<IResult> DeleteUser(int id, AppDbContext db, CancellationToken ct)
    {
        if (id <= 0) return Results.BadRequest(ApiResponse<object?>.Fail("Invalid user ID"));
        
        var user = await db.Users.FindAsync(new object[] { id }, ct);
        if (user is null) return Results.NotFound(ApiResponse<object?>.Fail("User not found"));
        
        db.Users.Remove(user);
        await db.SaveChangesAsync(ct);
        return Results.Ok(ApiResponse<object?>.Ok(null));
    }

    static async Task<IResult> BulkCreateUsers(List<UserDto> dtos, AppDbContext db, UserValidator validator, CancellationToken ct)
    {
        if (dtos.Count == 0)
            return Results.BadRequest(ApiResponse<object?>.Fail("Request must contain at least one user"));
        
        if (dtos.Count > AppConstants.MaxBulkUsers) 
            return Results.BadRequest(ApiResponse<object?>.Fail($"Maximum {AppConstants.MaxBulkUsers} users per request"));
        
        var users = dtos.Select(dto => new User { Name = dto.Name }).ToList();
        var validationTasks = users.Select(u => validator.ValidateAsync(u, ct));
        var validationResults = await Task.WhenAll(validationTasks);
        
        var errors = validationResults
            .Where(r => !r.IsValid)
            .SelectMany(r => r.Errors.Select(e => e.ErrorMessage))
            .ToList();
        
        if (errors.Any()) 
            return Results.BadRequest(ApiResponse<object?>.Fail(string.Join("; ", errors)));
        
        db.Users.AddRange(users);
        await db.SaveChangesAsync(ct);
        
        return Results.Ok(ApiResponse<IEnumerable<UserResponse>>.Ok(users.Select(UserResponse.From)));
    }
}
