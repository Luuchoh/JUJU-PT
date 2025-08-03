using Business;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using PostEntity = DataAccess.Data.Post;
using CustomerEntity = DataAccess.Data.Customer;
using System;
using System.Threading.Tasks;
using FluentValidation;
using API.Validators;
using FluentValidation.Results;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PostController : ControllerBase
    {
        private readonly BaseService<PostEntity> _postService;
        private readonly BaseService<CustomerEntity> _customerService;
        private readonly IValidator<PostEntity> _validator;
        
        public PostController(
            BaseService<PostEntity> postService, 
            BaseService<CustomerEntity> customerService,
            IValidator<PostEntity> validator)
        {
            _postService = postService;
            _customerService = customerService;
            _validator = validator;
        }

        [HttpGet]
        public IQueryable<PostEntity> GetAll()
        {
            return _postService.GetAll();
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] PostEntity entity)
        {
            try
            {
                // Validate the request
                ValidationResult validationResult = await _validator.ValidateAsync(entity);
                
                // Check if the customer exists
                var customer = _customerService.GetById(entity.CustomerId);
                if (customer == null)
                {
                    validationResult.Errors.Add(new ValidationFailure("CustomerId", "El usuario asociado no existe."));
                }

                if (!validationResult.IsValid)
                {
                    return BadRequest(validationResult.Errors.Select(e => new { 
                        Field = e.PropertyName,
                        Message = e.ErrorMessage 
                    }));
                }

                // Process the body text if needed
                if (!string.IsNullOrEmpty(entity.Body) && entity.Body.Length > 200)
                {
                    entity.Body = entity.Body[..97] + "...";
                }

                // Process category based on type
                if (_validator is PostValidator postValidator)
                {
                    entity.Category = postValidator.ProcessCategory(entity);
                }

                var createdPost = _postService.Create(entity);
                return Ok(createdPost);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error al crear el post: {ex.Message}" });
            }
        }

        [HttpPut]
        public IActionResult Update([FromBody] PostEntity entity)
        {
            try
            {
                bool changed;
                var updatedPost = _postService.Update(entity.PostId, entity, out changed);
                if (!changed)
                {
                    return BadRequest(new { Message = "No se realizaron cambios en el post." });
                }
                return Ok(updatedPost);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error al actualizar el post: {ex.Message}" });
            }
        }

        [HttpDelete]
        public IActionResult Delete([FromBody] PostEntity entity)
        {
            try
            {
                var deletedPost = _postService.Delete(entity);
                if (deletedPost == null)
                {
                    return NotFound(new { Message = "El post no fue encontrado." });
                }
                return Ok(new { Message = "Post eliminado exitosamente." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error al eliminar el post: {ex.Message}" });
            }
        }
    }
}
