// TaskServiceTests.cs
using AutoMapper;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.Business.DTOs;
using TaskManagement.Business.Services;
using TaskManagement.DataAccessLayer.Entities;
using TaskManagement.DataAccessLayer.Interfaces;
using Xunit;

namespace TaskManagement.Business.Tests.Services
{
    public class TaskServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<ITaskItemRepository> _mockTaskRepository;
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly IMapper _mapper;
        private readonly Mock<ILogger<TaskService>> _mockLogger;
        private readonly TaskService _taskService;

        public TaskServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockTaskRepository = new Mock<ITaskItemRepository>();
            _mockUserRepository = new Mock<IUserRepository>();

            _mockUnitOfWork.Setup(u => u.Tasks).Returns(_mockTaskRepository.Object);
            _mockUnitOfWork.Setup(u => u.Users).Returns(_mockUserRepository.Object);

            var config = new MapperConfiguration(cfg =>
            {
                cfg.CreateMap<TaskItem, TaskDto>();
                cfg.CreateMap<CreateTaskDto, TaskItem>();
                cfg.CreateMap<UpdateTaskDto, TaskItem>();
            });
            _mapper = config.CreateMapper();

            _mockLogger = new Mock<ILogger<TaskService>>();
            _taskService = new TaskService(_mockUnitOfWork.Object, _mapper, _mockLogger.Object);
        }

        [Fact]
        public async Task GetTasksAsync_ShouldReturnTasks_WhenUserIsAdmin()
        {
            // Arrange
            var userId = 1;
            var isAdmin = true;
            var testTasks = new List<TaskItem>
            {
                TestHelpers.CreateTestTask(1, 1),
                TestHelpers.CreateTestTask(2, 2)
            };

            _mockTaskRepository.Setup(r => r.GetAllWithDetailsAsync(userId, isAdmin))
                .ReturnsAsync(testTasks);

            // Act
            var result = await _taskService.GetTasksAsync(userId, isAdmin);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count());
        }

        [Fact]
        public async Task GetTaskByIdAsync_ShouldReturnTask_WhenUserIsAdmin()
        {
            // Arrange
            var taskId = 1;
            var userId = 1;
            var isAdmin = true;
            var testTask = TestHelpers.CreateTestTask(taskId, 2);

            _mockTaskRepository.Setup(r => r.GetTaskItemWithDetailsAsync(taskId))
                .ReturnsAsync(testTask);

            // Act
            var result = await _taskService.GetTaskByIdAsync(taskId, userId, isAdmin);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(taskId, result.Id);
        }

        [Fact]
        public async Task GetTaskByIdAsync_ShouldReturnNull_WhenUserNotAuthorized()
        {
            // Arrange
            var taskId = 1;
            var userId = 3; // Not creator or assigned
            var isAdmin = false;
            var testTask = TestHelpers.CreateTestTask(taskId, 1, 2); // Created by 1, assigned to 2

            _mockTaskRepository.Setup(r => r.GetTaskItemWithDetailsAsync(taskId))
                .ReturnsAsync(testTask);

            // Act
            var result = await _taskService.GetTaskByIdAsync(taskId, userId, isAdmin);

            // Assert
            Assert.Null(result);
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains($"User {userId} is not authorized to view task {taskId}")),
                    null,
                    It.IsAny<Func<It.IsAnyType, Exception, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task CreateTaskAsync_ShouldCreateTask_WhenValidData()
        {
            // Arrange
            var userId = 1;
            var createTaskDto = new CreateTaskDto
            {
                Name = "New Task",
                Description = "Task Description",
                TypeId = 1,
                StatusId = 1,
                PriorityId = 1,
                AssignedTo = 2,
                DueDate = DateTime.UtcNow.AddDays(7)
            };

            _mockTaskRepository.Setup(r => r.AddAsync(It.IsAny<TaskItem>()))
                .Returns(Task.CompletedTask);
            _mockTaskRepository.Setup(r => r.GetTaskItemWithDetailsAsync(It.IsAny<int>()))
                .ReturnsAsync(TestHelpers.CreateTestTask(1, userId, 2));
            _mockUnitOfWork.Setup(u => u.CompleteAsync())
                .ReturnsAsync(1);

            // Act
            var result = await _taskService.CreateTaskAsync(createTaskDto, userId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(userId, result.CreatedBy);
            _mockTaskRepository.Verify(r => r.AddAsync(It.IsAny<TaskItem>()), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task UpdateTaskAsync_ShouldUpdateTask_WhenUserIsCreator()
        {
            // Arrange
            var taskId = 1;
            var userId = 1;
            var isAdmin = false;
            var existingTask = TestHelpers.CreateTestTask(taskId, userId);
            var updateTaskDto = new UpdateTaskDto
            {
                Name = "Updated Task",
                Description = "Updated Description",
                TypeId = 2,
                StatusId = 2,
                PriorityId = 2,
                AssignedTo = 3,
                DueDate = DateTime.UtcNow.AddDays(14)
            };

            _mockTaskRepository.Setup(r => r.GetByIdAsync(taskId))
                .ReturnsAsync(existingTask);
            _mockTaskRepository.Setup(r => r.GetTaskItemWithDetailsAsync(taskId))
                .ReturnsAsync(existingTask);
            _mockUnitOfWork.Setup(u => u.CompleteAsync())
                .ReturnsAsync(1);

            // Act
            var result = await _taskService.UpdateTaskAsync(taskId, updateTaskDto, userId, isAdmin);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(updateTaskDto.Name, existingTask.Name);
            Assert.Equal(userId, existingTask.ModifiedBy);
            Assert.NotNull(existingTask.ModifiedOn);
        }

        [Fact]
        public async Task DeleteTaskAsync_ShouldSoftDeleteTask_WhenUserIsAdmin()
        {
            // Arrange
            var taskId = 1;
            var userId = 1;
            var isAdmin = true;
            var existingTask = TestHelpers.CreateTestTask(taskId, 2); // Created by different user

            _mockTaskRepository.Setup(r => r.GetByIdAsync(taskId))
                .ReturnsAsync(existingTask);
            _mockUnitOfWork.Setup(u => u.CompleteAsync())
                .ReturnsAsync(1);

            // Act
            var result = await _taskService.DeleteTaskAsync(taskId, userId, isAdmin);

            // Assert
            Assert.True(result);
            Assert.Equal(4, existingTask.StatusId); // Assuming 4 is "Deleted"
            Assert.Equal(userId, existingTask.ModifiedBy);
        }
    }
}