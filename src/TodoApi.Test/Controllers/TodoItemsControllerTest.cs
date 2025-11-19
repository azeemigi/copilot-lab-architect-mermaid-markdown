using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using TodoApi.Controllers;
using TodoApi.Data;
using TodoApi.Data.Models;
using TodoApi.Dto;
using TodoApi.Models;

namespace TodoApi.Test.Controllers
{
    [TestClass]
    public class TodoItemsControllerTest
    {
        private TodoContext _context = null!;
        private TodoItemsController _controller = null!;
        private List<TodoItem> _todoItems = null!;

        [TestInitialize]
        public void Setup()
        {
            var options = new DbContextOptionsBuilder<TodoContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new TodoContext(options);

            _todoItems =
            [
                new TodoItem { Id = 1, Name = "Test Item 1", IsComplete = false },
                new TodoItem { Id = 2, Name = "Test Item 2", IsComplete = true }
            ];

            _context.TodoItems.AddRange(_todoItems);
            _context.SaveChanges();

            var logger = NullLogger<TodoItemsController>.Instance;
            _controller = new TodoItemsController(_context, logger);
        }
        
        [TestMethod]
        public async Task GetTodoItems_ReturnsAllItems()
        {
            var paginationParams = new PaginationParams { PageNumber = 1, PageSize = 10 };
            var result = await _controller.GetTodoItems(paginationParams);
            
            var response = result.Value;
            Assert.IsNotNull(response);
            Assert.AreEqual(2, response.Data.Count());
            Assert.AreEqual(2, response.TotalRecords);
        }

        [TestMethod]
        public async Task GetTodoItem_ValidId_ReturnsItem()
        {
            var result = await _controller.GetTodoItem(1);
            
            var item = result.Value;
            Assert.IsNotNull(item);
            Assert.AreEqual(1, item.Id);
            Assert.AreEqual("Test Item 1", item.Name);
        }

        [TestMethod]
        public async Task GetTodoItem_InvalidId_ReturnsNotFound()
        {
            var result = await _controller.GetTodoItem(99);
            Assert.IsInstanceOfType(result.Result, typeof(NotFoundResult));
        }

        [TestMethod]
        public async Task PutTodoItem_ValidId_ReturnsNoContent()
        {
            var todoItemDto = new TodoItemDto { Id = 1, Name = "Updated Item", IsComplete = true };

            var result = await _controller.PutTodoItem(1, todoItemDto);

            Assert.IsInstanceOfType(result, typeof(NoContentResult));
            Assert.AreEqual("Updated Item", _todoItems.First(t => t.Id == 1).Name);
            Assert.IsTrue(_todoItems.First(t => t.Id == 1).IsComplete);
        }

        [TestMethod]
        public async Task PutTodoItem_InvalidId_ReturnsBadRequest()
        {
            var todoItemDto = new TodoItemDto { Id = 2, Name = "Updated Item", IsComplete = true };

            var result = await _controller.PutTodoItem(1, todoItemDto);

            Assert.IsInstanceOfType(result, typeof(BadRequestObjectResult));
        }

        [TestMethod]
        public async Task PutTodoItem_NonExistentItem_ReturnsNotFound()
        {
            var todoItemDto = new TodoItemDto { Id = 3, Name = "Updated Item", IsComplete = true };

            var result = await _controller.PutTodoItem(3, todoItemDto);

            Assert.IsInstanceOfType(result, typeof(NotFoundResult));
        }

        [TestMethod]
        public async Task GetTodoItem_WithSecret_DoesNotExposeSecretField()
        {
            // Arrange: Add an item with a secret
            var itemWithSecret = new TodoItem 
            { 
                Id = 3, 
                Name = "Secret Item", 
                IsComplete = false,
                Secret = "This should never be exposed!"
            };
            _context.TodoItems.Add(itemWithSecret);
            await _context.SaveChangesAsync();

            // Act: Get the item through the API
            var result = await _controller.GetTodoItem(3);
            var dto = result.Value;

            // Assert: Verify DTO doesn't have Secret property
            Assert.IsNotNull(dto);
            var dtoType = dto.GetType();
            var secretProperty = dtoType.GetProperty("Secret");
            Assert.IsNull(secretProperty, "TodoItemDto should not have a Secret property");

            // Additional verification: Serialize to JSON and ensure Secret is not present
            var json = JsonSerializer.Serialize(dto);
            Assert.IsFalse(json.Contains("secret", StringComparison.OrdinalIgnoreCase) && json.Contains("This should never be exposed!"), "Serialized DTO should not contain Secret field with its value");
            Assert.IsFalse(json.Contains("This should never be exposed!"), "Serialized DTO should not contain secret value");
        }
    }
}