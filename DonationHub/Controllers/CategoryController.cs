using Asp.Versioning;
using DonationHub.Application.Features.Category.CreateCategory;
using DonationHub.Application.Features.Category.DeleteCategory;
using DonationHub.Application.Features.Category.GetCategories;
using DonationHub.Application.Features.Category.GetCategoryById;
using DonationHub.Application.Features.Category.UpdateCategory;
using DonationHub.Application.Patterns;
using DonationHub.Domain.Common;
using DonationHub.ExcecptionHandler;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DonationHub.Controllers
{
    [ApiController]
    [Route("api/v{version:apiVersion}/categories")]
    [ApiVersion("1.0")]
    [Produces("application/json")]
    public class CategoryController : ControllerBase
    {
        private readonly IMediator mediator;
        private readonly IResultErrorHandler resultErrorHandler;

        public CategoryController(IMediator mediator, IResultErrorHandler resultErrorHandler)
        {
            this.mediator = mediator;
            this.resultErrorHandler = resultErrorHandler;
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(ResultValue<CategoryResponseDTO>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Create([FromBody] CreateCategoryRequestDTO request,
                                               CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new CreateCategoryCommand(request), cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return StatusCode(StatusCodes.Status201Created, result);
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(ResultValue<CategoryResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Update([FromRoute] Guid id,
                                                [FromBody] UpdateCategoryRequestDTO request,
                                                CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new UpdateCategoryCommand(id, request), cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return Ok(result);
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(ResultValue<string>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Delete([FromRoute] Guid id,
                                                CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new DeleteCategoryCommand(id), cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return Ok(result);
        }

        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(PaginatedResult<CategoryResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAll([FromQuery] int page = 1,
                                                [FromQuery] int pageSize = 10,
                                                [FromQuery] string? searchTerm = null,
                                                CancellationToken cancellationToken = default)
        {
            var result = await mediator.Send(new GetCategoriesQuery(page, pageSize, searchTerm), cancellationToken);

            if (result.IsSuccess is not true)
                return StatusCode(StatusCodes.Status400BadRequest, result);

            return Ok(result);
        }

        [HttpGet("{id:guid}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ResultValue<CategoryResponseDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetById([FromRoute] Guid id,
                                                 CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new GetCategoryByIdQuery(id), cancellationToken);

            if (result.IsFailure)
                return resultErrorHandler.Handle(HttpContext, result);

            return Ok(result);
        }
    }
}
