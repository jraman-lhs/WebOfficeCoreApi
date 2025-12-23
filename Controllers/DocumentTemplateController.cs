using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Controllers
{
    [Authorize(Roles = "Admin,HR")]
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentTemplateController : ControllerBase
    {
        private readonly IDocTemplateService _service;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public DocumentTemplateController(IDocTemplateService service, ApplicationDbContext context, IWebHostEnvironment env)
        {
            _service = service;
            _context = context;
            _env = env;
        }

        // POST: api/templates
        [HttpPost]
        public async Task<IActionResult> SaveTemplate([FromBody] DocumentTemplateMasterDTO template)
        {
            var saved = await _service.SaveTemplateAsync(template);
            return Ok(saved);
        }

        // GET: api/templates/latest
        [HttpGet("latest")]
        public async Task<IActionResult> GetLatestTemplate()
        {
            var template = await _service.GetLatestTemplateAsync();
            if (template == null) return NotFound();
            return Ok(template);
        }

        // GET: api/templates/generate/{employeeId}
        [HttpGet("generate/{employeeId}")]
        public async Task<IActionResult> GenerateDocument(int employeeId)
        {
            var document = await _service.GenerateDocumentForEmployeeAsync(employeeId);
            if (document == null) return NotFound();
            return Ok(document);
        }
    }
}
