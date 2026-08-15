using AutoMapper;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Auth;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements user authentication workflows.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IPlatformUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IMapper _mapper;

    public AuthService(
        IPlatformUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _mapper = mapper;
    }

    public async Task<ApiResponse<LoginResponse>> LoginAsync(LoginRequest request)
    {
        // 1. Fetch user by email including role
        var user = await _unitOfWork.Users.GetByEmailWithRoleAsync(request.Email);
        if (user == null)
        {
            return ApiResponse<LoginResponse>.FailureResponse(
                new List<string> { "Invalid email or password." },
                "Authentication failed."
            );
        }

        // 2. Verify password hash
        var isPasswordValid = _passwordHasher.VerifyPassword(request.Password, user.PasswordHash, user.Salt);
        if (!isPasswordValid)
        {
            return ApiResponse<LoginResponse>.FailureResponse(
                new List<string> { "Invalid email or password." },
                "Authentication failed."
            );
        }

        // 3. Generate JWT token
        var token = _jwtTokenGenerator.GenerateToken(user);

        // 4. Map user to DTO and return
        var userDto = _mapper.Map<UserDto>(user);
        
        var loginResponse = new LoginResponse
        {
            Token = token,
            User = userDto
        };

        return ApiResponse<LoginResponse>.SuccessResponse(loginResponse, "Login successful.");
    }
}
