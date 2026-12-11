using Asp.Versioning;
using DonationHub.Application.Features.Auth.AuthMe;
using DonationHub.Application.Features.Auth.CreateAdminOrStaff;
using DonationHub.Application.Features.Auth.Login;
using DonationHub.Application.Features.Auth.Logout;
using DonationHub.Application.Features.Auth.RefreshToken;
using DonationHub.Application.Features.Auth.Register;
using DonationHub.Domain.Common;
using DonationHub.ExcecptionHandler;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DonationHub.Controllers
{
    [ApiController]
    [Route("api/v{version:apiVersion}/auth")]
    [ApiVersion("1.0")]
    [Produces("application/json")]
    public class AuthController : ControllerBase
    {
        private readonly IMediator mediator;
        private readonly IResultErrorHandler resultErrorHandler;

        public AuthController(IMediator mediator, IResultErrorHandler resultErrorHandler)
        {
            this.mediator = mediator;
            this.resultErrorHandler = resultErrorHandler;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        [ProducesResponseType(typeof(ResultValue<RegisterResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDTO request,
                                                  CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new RegisterCommand(request), cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return Ok(result);
        }

        [HttpPost("create-admin-or-staff")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(ResultValue<CreateAdminOrStaffResponseDTO>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateAdminOrStaff([FromBody] CreateAdminOrStaffCommand command,
                                                            CancellationToken cancellationToken)
        {
            var result = await mediator.Send(command, cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return StatusCode(StatusCodes.Status201Created, result);
        }

        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        [ProducesResponseType(typeof(ResultValue<LoginResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Login([FromBody] LoginRequestDTO request,
                                               CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new LoginCommand(request), cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return Ok(result);
        }

        [HttpPost("logout")]
        [Authorize]
        [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Logout(LogoutRequestDTO requestDTO,CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new LogoutCommand(requestDTO), cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return Ok(result);
        }

        [HttpPost("refresh-token")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        [ProducesResponseType(typeof(ResultValue<RefreshTokenRequestDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDTO request,
                                                     CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new RefreshTokenCommand(request), cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return Ok(result);
        }

        [HttpGet("me")]
        [Authorize]
        [ProducesResponseType(typeof(ResultValue<UserProfileResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Me(CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new AuthMeQuery(), cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return Ok(result);
        }
    }
}
