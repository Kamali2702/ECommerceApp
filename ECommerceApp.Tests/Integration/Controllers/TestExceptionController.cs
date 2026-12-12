using Microsoft.AspNetCore.Mvc;

namespace ECommerceApp.Tests.Integration.Controllers;

[ApiController]
[Route("api/test-exceptions")]
public sealed class TestExceptionController : ControllerBase
{
    [HttpGet("throw")]
    public IActionResult ThrowException()
    {
        throw new InvalidOperationException(
            "Sensitive internal exception detail.");
    }
}

