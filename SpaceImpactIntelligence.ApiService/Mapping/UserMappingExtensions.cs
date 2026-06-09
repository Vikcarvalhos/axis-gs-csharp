using SpaceImpactIntelligence.ApiService.DTOs;
using SpaceImpactIntelligence.ApiService.Models;

namespace SpaceImpactIntelligence.ApiService.Mapping;

/// <summary>
/// Mapping helpers for converting <see cref="User"/> entities into <see cref="UserDto"/>
/// projections. The DTO intentionally omits the password hash so it is never exposed
/// through API responses.
/// </summary>
public static class UserMappingExtensions
{
    /// <summary>
    /// Maps a <see cref="User"/> entity to a <see cref="UserDto"/>, copying only the
    /// non-sensitive fields (Id, Name, Email, Role). The PasswordHash is never copied.
    /// </summary>
    public static UserDto ToDto(this User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        return new UserDto(user.Id, user.Name, user.Email, user.Role);
    }

    /// <summary>
    /// Maps a sequence of <see cref="User"/> entities to <see cref="UserDto"/> projections.
    /// </summary>
    public static IEnumerable<UserDto> ToDtoList(this IEnumerable<User> users)
    {
        ArgumentNullException.ThrowIfNull(users);

        return users.Select(user => user.ToDto());
    }
}
