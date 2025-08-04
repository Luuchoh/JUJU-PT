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
    /// <summary>
    /// Controller for managing blog post operations
    /// </summary>
    [ApiController]
    [Route("api/v1/[controller]")]
    public class PostController : ControllerBase
    {
        private readonly BaseService<PostEntity> _postService;
        private readonly BaseService<CustomerEntity> _customerService;
        private readonly IValidator<PostEntity> _validator;
        
        /// <summary>
        /// Initializes a new instance of the PostController
        /// </summary>
        /// <param name="postService">Service for post operations</param>
        /// <param name="customerService">Service for customer operations</param>
        /// <param name="validator">Validator for post entities</param>
        public PostController(
            BaseService<PostEntity> postService, 
            BaseService<CustomerEntity> customerService,
            IValidator<PostEntity> validator)
        {
            _postService = postService;
            _customerService = customerService;
            _validator = validator;
        }

        /// <summary>
        /// Retrieves all posts
        /// </summary>
        /// <returns>List of all posts</returns>
        /// <response code="200">Returns the list of posts</response>
        /// <response code="500">If there was an error retrieving posts</response>
        [HttpGet]
        [ProducesResponseType(200)]
        [ProducesResponseType(500)]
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

        /// <summary>
        /// Creates a new post
        /// </summary>
        /// <param name="entity">Post data to create</param>
        /// <returns>Created post data</returns>
        /// <response code="200">Returns the newly created post</response>
        /// <response code="400">If post data is invalid</response>
        [HttpPost]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> Create([FromBody] PostEntity entity)
        {
            try
            {
                // Validate the post data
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

                // Truncate body if it exceeds 200 characters
                if (!string.IsNullOrEmpty(entity.Body) && entity.Body.Length > 200)
                {
                    entity.Body = entity.Body[..97] + "...";
                }

                // Process category based on post type if using PostValidator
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

        /// <summary>
        /// Creates multiple posts in a single request
        /// </summary>
        /// <param name="posts">List of posts to create</param>
        /// <returns>Results of the bulk creation</returns>
        /// <response code="200">If all posts were created successfully</response>
        /// <response code="207">If some posts failed to process</response>
        /// <response code="400">If the request is empty</response>
        [HttpPost("Massive")]
        [ProducesResponseType(200)]
        [ProducesResponseType(207)]
        [ProducesResponseType(400)]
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
                    
                    // Check if the customer exists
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

                    // Truncate body if it exceeds 200 characters
                    if (!string.IsNullOrEmpty(post.Body) && post.Body.Length > 200)
                    {
                        post.Body = post.Body[..97] + "...";
                    }

                    // Process category based on post type if using PostValidator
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

        /// <summary>
        /// Updates an existing post
        /// </summary>
        /// <param name="post">Post data to update</param>
        /// <returns>Updated post data</returns>
        /// <response code="200">If the post was updated successfully</response>
        /// <response code="400">If post data is invalid</response>
        /// <response code="500">If there was an error updating the post</response>
        [HttpPut]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> Update([FromBody] PostEntity post)
        {
            try
            {
                // Validate the post data
                ValidationResult validationResult = await _validator.ValidateAsync(post);
                
                // Truncate body if it exceeds 200 characters
                if (!string.IsNullOrEmpty(post.Body) && post.Body.Length > 200)
                {
                    post.Body = post.Body[..97] + "...";
                }

                // Process category based on post type if using PostValidator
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

        /// <summary>
        /// Deletes a post
        /// </summary>
        /// <param name="post">Post to delete (only PostId is required)</param>
        /// <returns>Result of the delete operation</returns>
        /// <response code="200">If the post was deleted successfully</response>
        /// <response code="400">If post ID is invalid</response>
        /// <response code="404">If post was not found</response>
        [HttpDelete]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public IActionResult Delete([FromBody] PostEntity post)
        {
            try
            {
                if (post.PostId <= 0)
                    return BadRequest("ID de publicación no válido");

                var postToDelete = _postService.GetById(post.PostId);
                if (postToDelete == null)
                    return NotFound("Publicación no encontrado");

                _postService.Delete(postToDelete);
                return Ok(new { Message = "Post eliminado exitosamente." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error al eliminar el post: {ex.Message}" });
            }
        }
    }
}
