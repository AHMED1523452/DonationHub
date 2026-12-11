using Asp.Versioning;
using DonationHub.Application.Features.Donation.CreateDonation;
using DonationHub.Application.Features.Donation.GetDonationById;
using DonationHub.Application.Features.Donation.GetMineDonations;
using DonationHub.Application.Patterns;
using DonationHub.Domain.Common;
using DonationHub.ExcecptionHandler;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DonationHub.Controllers
{
    [ApiController]
    [Route("api/v{version:apiVersion}")]
    [ApiVersion("1.0")]
    [EnableRateLimiting("donations")]
    [Produces("application/json")]
    public class DonationController : ControllerBase
    {
        private readonly IMediator mediator;
        private readonly IResultErrorHandler resultErrorHandler;

        public DonationController(IMediator mediator, IResultErrorHandler resultErrorHandler)
        {
            this.mediator = mediator;
            this.resultErrorHandler = resultErrorHandler;
        }

        [HttpPost("campaigns/{campaignId:guid}/donations")]
        [Authorize]
        [ProducesResponseType(typeof(ResultValue<DonationResponseDTO>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Create([FromRoute] Guid campaignId,
                                                [FromBody] CreateDonationRequestDTO request,
                                                CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new CreateDonationCommand(campaignId,
                                                                       request,
                                                                       GetAcceptLanguage()),
                                             cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return CreatedAtAction(nameof(GetById),
                                   new { id = result.Value.Id },
                                   result);
        }

        [HttpGet("donations/mine")]
        [Authorize]
        [ProducesResponseType(typeof(PaginatedResult<DonationResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetMine([FromQuery] int page = 1,
                                                 [FromQuery] int pageSize = 10,
                                                 CancellationToken cancellationToken = default)
        {
            var result = await mediator.Send(new GetMineDonationsQuery(page,
                                                                       pageSize,
                                                                       GetAcceptLanguage()),
                                             cancellationToken);

            if (result.IsSuccess is not true)
                return StatusCode(StatusCodes.Status400BadRequest, result);

            return Ok(result);
        }

        [HttpGet("donations/{id:guid}")]
        [Authorize]
        [ProducesResponseType(typeof(ResultValue<DonationResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetById([FromRoute] Guid id,
                                                 CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetDonationByIdQuery(id, GetAcceptLanguage()),
                                             cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return Ok(result);
        }

        private string? GetAcceptLanguage()
            => Request.Headers["Accept-Language"].ToString();
    }
}
