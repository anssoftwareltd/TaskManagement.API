// TestHelpers.cs
using AutoMapper;
using Microsoft.Extensions.Logging;
using Moq;
using System.Security.Cryptography;
using System.Text;
using TaskManagement.Business.DTOs;
using TaskManagement.DataAccessLayer.Entities;
using TaskManagement.DataAccessLayer.Interfaces;

namespace TaskManagement.Business.Tests
{
    public static class TestHelpers
    {
        public static Mock<ILogger<T>> CreateMockLogger<T>() where T : class
        {
            var mockLogger = new Mock<ILogger<T>>();
            return mockLogger;
        }

        public static Mock<IUnitOfWork> CreateMockUnitOfWork()
        {
            return new Mock<IUnitOfWork>();
        }

        public static IMapper CreateTestMapper()
        {
            var config = new MapperConfiguration(cfg =>
            {
                cfg.CreateMap<User, UserDto>();
                cfg.CreateMap<CreateUserDto, User>();
                cfg.CreateMap<UpdateUserDto, User>();
                cfg.CreateMap<RegisterDto, User>();
                cfg.CreateMap<TaskItem, TaskDto>();
                cfg.CreateMap<CreateTaskDto, TaskItem>();
                cfg.CreateMap<UpdateTaskDto, TaskItem>();
            });

            return config.CreateMapper();
        }

        public static User CreateTestUser(int id = 1)
        {
            using var hmac = new HMACSHA512();
            var passwordBytes = Encoding.UTF8.GetBytes("password123");
            var passwordHash = hmac.ComputeHash(passwordBytes);

            return new User
            {
                Id = id,
                FirstName = "John",
                LastName = "Doe",
                Email = $"test{id}@example.com",
                Role = "User",
                PasswordHash = passwordHash,
                PasswordSalt = hmac.Key,
                CreatedDate = DateTime.UtcNow,
                IsActive = true
            };
        }

        public static TaskItem CreateTestTask(int id = 1, int createdBy = 1, int? assignedTo = null)
        {
            return new TaskItem
            {
                Id = id,
                Name = "Test Task",
                Description = "Test Description",
                TypeId = 1,
                StatusId = 1,
                PriorityId = 1,
                CreatedBy = createdBy,
                AssignedTo = assignedTo,
                CreatedOn = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(7)
            };
        }
    }
}