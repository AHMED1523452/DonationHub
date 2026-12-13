using Asp.Versioning;
using DonationHub.Application.Features.Donation.GetDonationById;
using DonationHub.Application.Features.Donation.GetDonations;
using DonationHub.Application.Features.Donation.MarkDonationSucceeded;
using DonationHub.Application.Patterns;
using DonationHub.Domain.Common;
using DonationHub.ExcecptionHandler;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DonationHub.Controllers
{
    //. Admin Role only can deal with this controller 
    [ApiController]
    [Route("api/v{version:apiVersion}/admin/donations")]
    [ApiVersion("1.0")]
    [Produces("application/json")]
    [Authorize(Roles = "Admin")]
    [EnableRateLimiting("donations")]
    public class AdminDonationController : ControllerBase
    {
        private readonly IMediator mediator;
        private readonly IResultErrorHandler resultErrorHandler;

        public AdminDonationController(IMediator mediator, IResultErrorHandler resultErrorHandler)
        {
            this.mediator = mediator;
            this.resultErrorHandler = resultErrorHandler;
        }

        [HttpGet]
        [ApiVersion("2.0")]
        [ApiVersion("1.0")]
        [ProducesResponseType(typeof(PaginatedResult<DonationResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAll([FromQuery] int page = 1,
                                                [FromQuery] int pageSize = 10,
                                                [FromQuery] string? status = null,
                                                [FromQuery] Guid? campaignId = null,
                                                [FromQuery] Guid? donorId = null,
                                                [FromQuery] DateTime? from = null,
                                                [FromQuery] DateTime? to = null,
                                                CancellationToken cancellationToken = default)
        {
            var result = await mediator.Send(new GetDonationsQuery(page,
                                                                   pageSize,
                                                                   status,
                                                                   campaignId,
                                                                   donorId,
                                                                   from,
                                                                   to,
                                                                   GetAcceptLanguage()),
                                             cancellationToken);

            if (result.IsSuccess is not true)
                return StatusCode(StatusCodes.Status400BadRequest, result);

            return Ok(result);
        }

        [HttpPost("{id:guid}/mark-succeeded")]
        [ProducesResponseType(typeof(ResultValue<DonationResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> MarkSucceeded([FromRoute] Guid id,
                                                       CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new MarkDonationSucceededCommand(id, GetAcceptLanguage()),
                                             cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return Ok(result);
        }

        private string? GetAcceptLanguage()
            => Request.Headers["Accept-Language"].ToString();
    }
}
