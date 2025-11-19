using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Data.Models;
using TodoApi.Dto;
using TodoApi.Models;

namespace TodoApi.Controllers
{
    /// <summary>
    /// API controller for managing todo items.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [EnableRateLimiting("fixed")]
    [Produces("application/json")]
    public class TodoItemsController(TodoContext context, ILogger<TodoItemsController> logger) : ControllerBase
    {
        /// <summary>
        /// Gets a paginated list of all todo items.
        /// </summary>
        /// <param name="paginationParams">Pagination parameters (page number and page size).</param>
        /// <returns>A paginated response containing todo items.</returns>
        /// <response code="200">Returns the list of todo items with pagination metadata.</response>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResponse<TodoItemDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResponse<TodoItemDto>>> GetTodoItems([FromQuery] PaginationParams paginationParams)
        {
            logger.LogInformation("Retrieving todo items - Page: {PageNumber}, PageSize: {PageSize}", 
                paginationParams.PageNumber, paginationParams.PageSize);
            
            var totalRecords = await context.TodoItems.CountAsync();
            
            var items = await context.TodoItems
                .OrderBy(x => x.Id)
                .Skip((paginationParams.PageNumber - 1) * paginationParams.PageSize)
                .Take(paginationParams.PageSize)
                .Select(x => ItemToDto(x))
                .ToListAsync();
            
            var totalPages = (int)Math.Ceiling(totalRecords / (double)paginationParams.PageSize);
            
            var response = new PagedResponse<TodoItemDto>
            {
                Data = items,
                PageNumber = paginationParams.PageNumber,
                PageSize = paginationParams.PageSize,
                TotalPages = totalPages,
                TotalRecords = totalRecords
            };
            
            // Add pagination metadata to response headers (if Response context is available)
            if (Response != null)
            {
                Response.Headers.Append("X-Pagination-PageNumber", paginationParams.PageNumber.ToString());
                Response.Headers.Append("X-Pagination-PageSize", paginationParams.PageSize.ToString());
                Response.Headers.Append("X-Pagination-TotalPages", totalPages.ToString());
                Response.Headers.Append("X-Pagination-TotalRecords", totalRecords.ToString());
            }
                
            logger.LogInformation("Retrieved {Count} todo items (Page {PageNumber} of {TotalPages})", 
                items.Count, paginationParams.PageNumber, totalPages);
                
            return response;
        }

        /// <summary>
        /// Gets a specific todo item by ID.
        /// </summary>
        /// <param name="id">The ID of the todo item to retrieve.</param>
        /// <returns>The requested todo item.</returns>
        /// <response code="200">Returns the requested todo item.</response>
        /// <response code="404">If the todo item is not found.</response>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(TodoItemDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TodoItemDto>> GetTodoItem(long id)
        {
            logger.LogInformation("Retrieving todo item with ID: {TodoItemId}", id);
            
            var todoItem = await context.TodoItems.FindAsync(id);

            if (todoItem == null)
            {
                logger.LogWarning("Todo item with ID: {TodoItemId} not found", id);
                return NotFound();
            }

            logger.LogInformation("Successfully retrieved todo item with ID: {TodoItemId}", id);
            return ItemToDto(todoItem);
        }

        /// <summary>
        /// Updates an existing todo item.
        /// </summary>
        /// <param name="id">The ID of the todo item to update.</param>
        /// <param name="todoItemDto">The updated todo item data.</param>
        /// <returns>No content on success.</returns>
        /// <response code="204">If the update was successful.</response>
        /// <response code="400">If the ID mismatch or validation fails.</response>
        /// <response code="404">If the todo item is not found.</response>
        [HttpPut("{id:long}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> PutTodoItem(long id, TodoItemDto todoItemDto)
        {
            if (id != todoItemDto.Id)
            {
                logger.LogWarning("ID mismatch: Route ID {RouteId} does not match body ID {BodyId}", id, todoItemDto.Id);
                return BadRequest("ID mismatch between route and body.");
            }

            if (!ModelState.IsValid)
            {
                logger.LogWarning("Invalid model state for updating todo item with ID: {TodoItemId}", id);
                return BadRequest(ModelState);
            }

            logger.LogInformation("Updating todo item with ID: {TodoItemId}", id);
            
            var todoItem = await context.TodoItems.FindAsync(id);
            if (todoItem == null)
            {
                logger.LogWarning("Todo item with ID: {TodoItemId} not found for update", id);
                return NotFound();
            }
            
            todoItem.Name = todoItemDto.Name;
            todoItem.IsComplete = todoItemDto.IsComplete;

            try
            {
                await context.SaveChangesAsync();
                logger.LogInformation("Successfully updated todo item with ID: {TodoItemId}", id);
            }
            catch (DbUpdateConcurrencyException ex) when (!TodoItemExists(id))
            {
                logger.LogError(ex, "Concurrency exception while updating todo item with ID: {TodoItemId}", id);
                return NotFound();
            }

            return NoContent();
        }

        /// <summary>
        /// Creates a new todo item.
        /// </summary>
        /// <param name="todoItemDto">The todo item to create.</param>
        /// <returns>The newly created todo item.</returns>
        /// <response code="201">Returns the newly created todo item.</response>
        /// <response code="400">If the request data is invalid.</response>
        [HttpPost]
        [ProducesResponseType(typeof(TodoItemDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<TodoItemDto>> PostTodoItem(TodoItemDto todoItemDto)
        {
            if (!ModelState.IsValid)
            {
                logger.LogWarning("Invalid model state for creating new todo item");
                return BadRequest(ModelState);
            }

            logger.LogInformation("Creating new todo item with name: {TodoItemName}", todoItemDto.Name);

            var todoItem = new TodoItem
            {
                IsComplete = todoItemDto.IsComplete,
                Name = todoItemDto.Name
            };

            context.TodoItems.Add(todoItem);
            await context.SaveChangesAsync();

            logger.LogInformation("Successfully created todo item with ID: {TodoItemId}", todoItem.Id);

            return CreatedAtAction(
                nameof(GetTodoItem), 
                new { id = todoItem.Id }, 
                ItemToDto(todoItem));
        }

        /// <summary>
        /// Deletes a specific todo item.
        /// </summary>
        /// <param name="id">The ID of the todo item to delete.</param>
        /// <returns>No content on success.</returns>
        /// <response code="204">If the deletion was successful.</response>
        /// <response code="404">If the todo item is not found.</response>
        [HttpDelete("{id:long}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteTodoItem(long id)
        {
            logger.LogInformation("Deleting todo item with ID: {TodoItemId}", id);
            
            var todoItem = await context.TodoItems.FindAsync(id);
            if (todoItem == null)
            {
                logger.LogWarning("Todo item with ID: {TodoItemId} not found for deletion", id);
                return NotFound();
            }

            context.TodoItems.Remove(todoItem);
            await context.SaveChangesAsync();

            logger.LogInformation("Successfully deleted todo item with ID: {TodoItemId}", id);
            return NoContent();
        }

        private bool TodoItemExists(long id)
        {
            return context.TodoItems.Any(e => e.Id == id);
        }

        private static TodoItemDto ItemToDto(TodoItem todoItem) =>
            new()
            {
                Id = todoItem.Id,
                Name = todoItem.Name,
                IsComplete = todoItem.IsComplete
            };
    }
}
