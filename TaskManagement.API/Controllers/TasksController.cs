
// TasksController.cs
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskManagement.Business.DTOs;
using TaskManagement.Business.Services;

namespace TaskManagement.API.Controllers
{

    [Route("api/[controller]")]
    [ApiController]
    public class TaskController : ControllerBase
    {
        private readonly ITaskService _taskService;
        private readonly IMapper _mapper;
        private readonly ILogger<TaskController> _logger;

        public TaskController(
            ITaskService taskService,
            IMapper mapper,
            ILogger<TaskController> logger)
        {
            _taskService = taskService;
            _mapper = mapper;
            _logger = logger;
        }

        private int GetUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        }

        private bool IsAdmin()
        {
            return User.IsInRole("Admin");
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<TaskDto>>> GetTasks(
            [FromQuery] string search = null,
            [FromQuery] int? typeId = null,
            [FromQuery] int? statusId = null,
            [FromQuery] int? priorityId = null)
        {
            try
            {
                var filter = new TaskFilterDto
                {
                    Search = search,
                    TypeId = typeId,
                    StatusId = statusId,
                    PriorityId = priorityId
                };

                var tasks = await _taskService.GetTasksAsync(
                    GetUserId(),
                    IsAdmin());

                return Ok(tasks);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tasks");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TaskDto>> GetTask(int id)
        {
            try
            {
                var task = await _taskService.GetTaskByIdAsync(
                    id,
                    GetUserId(),
                    IsAdmin());

                if (task == null)
                    return NotFound(new { message = $"Task with id {id} not found or unauthorized" });

                return Ok(task);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting task with id {id}");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpPost]
        public async Task<ActionResult<TaskDto>> CreateTask(CreateTaskDto createTaskDto)
        {
            try
            {
                var taskDto = await _taskService.CreateTaskAsync(
                    createTaskDto,
                    GetUserId());

                return CreatedAtAction(
                    nameof(GetTask),
                    new { id = taskDto.Id },
                    taskDto);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating task");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<TaskDto>> UpdateTask(int id, UpdateTaskDto updateTaskDto)
        {
            try
            {
                var taskDto = await _taskService.UpdateTaskAsync(
                    id,
                    updateTaskDto,
                    GetUserId(),
                    IsAdmin());

                if (taskDto == null)
                    return NotFound(new { message = $"Task with id {id} not found or unauthorized" });

                return Ok(taskDto);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating task with id {id}");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTask(int id)
        {
            try
            {
                var result = await _taskService.DeleteTaskAsync(
                    id,
                    GetUserId(),
                    IsAdmin());

                if (!result)
                    return NotFound(new { message = $"Task with id {id} not found or unauthorized" });

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting task with id {id}");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }
    }
}



