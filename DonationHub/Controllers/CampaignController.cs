using Asp.Versioning;
using DonationHub.Application.Features.Campaign.CreateCampaign;
using DonationHub.Application.Features.Campaign.DeleteCampaign;
using DonationHub.Application.Features.Campaign.GetCampaignById;
using DonationHub.Application.Features.Campaign.GetCampaigns;
using DonationHub.Application.Features.Campaign.GetMineCampaigns;
using DonationHub.Application.Features.Campaign.GetSuccessStories;
using DonationHub.Application.Features.Campaign.UpdateCampaign;
using DonationHub.Application.Patterns;
using DonationHub.Domain.Common;
using DonationHub.Domain.Enums;
using DonationHub.ExcecptionHandler;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DonationHub.Controllers
{
    [ApiController]
    [Route("api/v{version:apiVersion}/campaigns")]
    [ApiVersion("1.0")]
    [Produces("application/json")] //. expected response in jso
    public class CampaignController : ControllerBase
    {
        private readonly IMediator mediator;
        private readonly IResultErrorHandler resultErrorHandler;

        public CampaignController(IMediator mediator, IResultErrorHandler resultErrorHandler)
        {
            this.mediator = mediator;
            this.resultErrorHandler = resultErrorHandler;
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(ResultValue<CampaignResponseDTO>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Create([FromBody] CreateCampaignRequestDTO request,
                                                CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new CreateCampaignCommand(request), cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            //. 201 with the Location of the created campaign
            return CreatedAtAction(nameof(GetById),
                                   new { id = result.Value.Id },
                                   result);
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(ResultValue<CampaignResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Update([FromRoute] Guid id,
                                                [FromBody] UpdateCampaignRequestDTO request,
                                                CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new UpdateCampaignCommand(id, request), cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return Ok(result);
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Delete([FromRoute] Guid id,
                                                CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new DeleteCampaignCommand(id), cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            //. soft delete → 204 No Content
            return NoContent();
        }

        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(PaginatedResult<CampaignLocalizedResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAll([FromQuery] int page = 1,
                                                [FromQuery] int pageSize = 10,
                                                [FromQuery] string? searchTerm = null,
                                                CancellationToken cancellationToken = default)
        {
            var result = await mediator.Send(new GetCampaignsQuery(page,
                                                                  pageSize,
                                                                  searchTerm,
                                                                  GetAcceptLanguage()),
                                             cancellationToken);

            if (result.IsSuccess is not true)
                return StatusCode(StatusCodes.Status400BadRequest, result);

            return Ok(result);
        }

        //. the authenticated caller sees only the campaigns he owns
        [HttpGet("mine")]
        [Authorize(Roles = "Admin,CampaignManager")]
        [ProducesResponseType(typeof(PaginatedResult<CampaignLocalizedResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetMine([FromQuery] int page = 1,
                                                 [FromQuery] int pageSize = 10,
                                                 [FromQuery] string? searchTerm = null,
                                                 CancellationToken cancellationToken = default)
        {
            var result = await mediator.Send(new GetMineCampaignsQuery(page,
                                                                       pageSize,
                                                                       searchTerm,
                                                                       GetAcceptLanguage()),
                                             cancellationToken);

            if (result.IsSuccess is not true)
                return StatusCode(StatusCodes.Status400BadRequest, result);

            //. Result Handler (review)
            return Ok(result);
        }

        [HttpGet("success-stories")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(PaginatedResult<CampaignLocalizedResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetSuccessStories([FromQuery] int page = 1,
                                                           [FromQuery] int pageSize = 10,
                                                           [FromQuery] string? searchTerm = null,
                                                           CancellationToken cancellationToken = default)
        {
            var result = await mediator.Send(new GetSuccessStoriesQuery(page,
                                                                        pageSize,
                                                                        searchTerm,
                                                                        GetAcceptLanguage()),
                                             cancellationToken);

            if (result.IsSuccess is not true)
                return StatusCode(StatusCodes.Status400BadRequest, result);

            return Ok(result);
        }

        [HttpGet("{id:guid}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ResultValue<CampaignLocalizedResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetById([FromRoute] Guid id,
                                                 CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetCampaignByIdQuery(id,
                                                  GetAcceptLanguage()),
                                                  cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return Ok(result);
        }

        //.the public reads follow Accept-Language (en is the fallback)
        private string? GetAcceptLanguage()
            => Request.Headers["Accept-Language"].ToString();
    }
}
