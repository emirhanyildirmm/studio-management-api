using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Rapor isteğini alır; hesaplamayı ReportService yapar.
[ApiController]
[Route("api/reports")]
public class ReportsController(ReportService service) : ControllerBase
{
    // range: week veya month. date: aralığın içindeki herhangi bir gün; boşsa bugün.
    [HttpGet("getFinanceReport")]
    public ActionResult<FinanceReportDto> GetFinanceReport([FromQuery] string? range, [FromQuery] DateOnly? date)
    {
        return Ok(service.GetFinanceReport(range, date));
    }
}
