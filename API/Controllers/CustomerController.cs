using Business;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading.Tasks;
using CustomerEntity = DataAccess.Data.Customer;
using PostEntity = DataAccess.Data.Post;

namespace API.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")]
    public class CustomerController : ControllerBase
    {
        private readonly BaseService<CustomerEntity> _customerService;
        private readonly BaseService<PostEntity> _postService;
            
        public CustomerController(BaseService<CustomerEntity> customerService, BaseService<PostEntity> postService)
        {
            _customerService = customerService;
            _postService = postService;
        }

        [HttpGet]
        public IActionResult GetAll()
        {
            try
            {
                var customers = _customerService.GetAll();
                return Ok(customers);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los clientes: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CustomerEntity customer)
        {
            try
            {
                if (customer == null)
                    return BadRequest("El cliente no puede ser nulo");

                // Validar que el nombre no esté vacío
                if (string.IsNullOrWhiteSpace(customer.Name))
                    return BadRequest("El nombre del cliente es requerido");

                // Verificar si ya existe un cliente con el mismo nombre (ignorando mayúsculas/minúsculas)
                bool customerExists = _customerService.GetAll()
                    .Any(c => c.Name.Trim().ToLower() == customer.Name.Trim().ToLower());

                if (customerExists)
                    return Conflict($"Ya existe un cliente con el nombre: {customer.Name}");

                // Asegurarse de que no se intente establecer el ID manualmente
                customer.CustomerId = 0;
                
                var createdCustomer = _customerService.Create(customer);
                return CreatedAtAction(nameof(GetAll), new { id = createdCustomer.CustomerId }, createdCustomer);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al crear el cliente: {ex.Message}");
            }
        }

        [HttpPut("{id}")]
        public IActionResult Update(int id, [FromBody] CustomerEntity customer)
        {
            try
            {
                if (customer == null || id != customer.CustomerId)
                    return BadRequest("Datos del cliente no válidos");

                var updatedCustomer = _customerService.Update(id, customer, out bool changed);
                if (!changed)
                    return NotFound("Cliente no encontrado");

                return Ok(updatedCustomer);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al actualizar el cliente: {ex.Message}");
            }
        }

        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            try
            {
                var customer = _customerService.GetById(id);
                if (customer == null)
                    return NotFound("Cliente no encontrado");

                // Get all posts for this customer and delete them
                var posts = _postService.GetAll().Where(p => p.CustomerId == id).ToList();
                foreach (var post in posts)
                {
                    _postService.Delete(post);
                }
                
                // Save changes after deleting all posts
                _postService.SaveChanges();

                var deletedCustomer = _customerService.Delete(customer);
                return Ok(deletedCustomer);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al eliminar el cliente: {ex.Message}");
            }
        }
    }
}
