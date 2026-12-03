using LogiTrack.API.Contracts;
using LogiTrack.Core.Abstractions;
using LogiTrack.DataAccess.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> users, 
    SignInManager<ApplicationUser> signIn,
    IJwtProvider jwtProvider) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<RegisteredUserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegisteredUserResponse>> Register(RegisterRequest request)
    {
        var email = request.Email.Trim();
        var user = new ApplicationUser { Name = request.Name.Trim(), Email = email, UserName = email };

        IdentityResult result;
        
        try
        {
            result = await users.CreateAsync(user, request.Password);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            // Concurrent registrations can pass Identity's uniqueness check before one insert wins.
            if (await users.FindByEmailAsync(email) is null)
                throw;

            return DuplicateEmail();
        }

        if (result.Succeeded)
            return StatusCode(StatusCodes.Status201Created, new RegisteredUserResponse(user.Id, user.Name, email));

        if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
            return DuplicateEmail();

        foreach (var error in result.Errors)
            ModelState.AddModelError(error.Code, error.Description);

        return ValidationProblem(ModelState);
    }

    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());

        if (user is null || !(await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true)).Succeeded)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "Invalid email or password.");

        var roles = await users.GetRolesAsync(user);
        Response.Headers.CacheControl = "no-store";

        return new LoginResponse(jwtProvider.Generate(user.Id, roles));
    }

    private ObjectResult DuplicateEmail() =>
        Problem(statusCode: StatusCodes.Status409Conflict, detail: "This email is already registered.");
}
