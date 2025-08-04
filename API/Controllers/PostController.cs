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
using System.Collections.Generic;

namespace API.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")]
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
        public IActionResult GetAll()
        {
            try
            {
                var posts = _postService.GetAll();
                return Ok(posts);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los clientes: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] PostEntity entity)
        {
            try
            {
                ValidationResult validationResult = await _validator.ValidateAsync(entity);
                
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

                if (!string.IsNullOrEmpty(entity.Body) && entity.Body.Length > 200)
                {
                    entity.Body = entity.Body[..97] + "...";
                }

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

        [HttpPost("Massive")]
        public async Task<IActionResult> CreateBulk([FromBody] List<PostEntity> posts)
        {
            if (posts == null || !posts.Any())
            {
                return BadRequest(new { Message = "La lista de posts no puede estar vacía." });
            }

            var results = new List<object>();
            var hasErrors = false;

            foreach (var post in posts)
            {
                try
                {
                    var validationResult = await _validator.ValidateAsync(post);
                    
                    var customer = _customerService.GetById(post.CustomerId);
                    if (customer == null)
                    {
                        validationResult.Errors.Add(new ValidationFailure("CustomerId", "El usuario asociado no existe."));
                    }

                    if (!validationResult.IsValid)
                    {
                        hasErrors = true;
                        results.Add(new 
                        {
                            PostId = post.PostId,
                            Success = false,
                            Errors = validationResult.Errors.Select(e => new 
                            { 
                                Field = e.PropertyName,
                                Message = e.ErrorMessage 
                            })
                        });
                        continue;
                    }

                    if (!string.IsNullOrEmpty(post.Body) && post.Body.Length > 200)
                    {
                        post.Body = post.Body[..97] + "...";
                    }

                    if (_validator is PostValidator postValidator)
                    {
                        post.Category = postValidator.ProcessCategory(post);
                    }

                    var createdPost = _postService.Create(post);
                    results.Add(new 
                    { 
                        PostId = createdPost.PostId,
                        Success = true,
                        Data = createdPost 
                    });
                }
                catch (Exception ex)
                {
                    hasErrors = true;
                    results.Add(new 
                    { 
                        PostId = post.PostId,
                        Success = false,
                        Error = $"Error al procesar el post: {ex.Message}" 
                    });
                }
            }

            return hasErrors 
                ? StatusCode(207, new { Message = "Algunos posts no se pudieron procesar correctamente.", Results = results })
                : Ok(new { Message = "Todos los posts se crearon correctamente.", Results = results });
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] PostEntity post)
        {
            try
            {
                
                ValidationResult validationResult = await _validator.ValidateAsync(post);
                
                if (!string.IsNullOrEmpty(post.Body) && post.Body.Length > 200)
                {
                    post.Body = post.Body[..97] + "...";
                }

                if (_validator is PostValidator postValidator)
                {
                    post.Category = postValidator.ProcessCategory(post);
                }
                bool changed;
                var updatedPost = _postService.Update(post.PostId, post, out changed);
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
        public IActionResult Delete([FromBody] PostEntity post)
        {
            try
            {
                if (post.PostId <= 0)
                    return BadRequest("ID de publicación no válido");

                var postToDelete = _postService.GetById(post.PostId);
                if (postToDelete == null)
                    return NotFound("Publicación no encontrado");

                var deletedPost = _postService.Delete(postToDelete);
                return Ok(new { Message = "Post eliminado exitosamente." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error al eliminar el post: {ex.Message}" });
            }
        }
    }
}
