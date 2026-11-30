using EgitimPortali.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EgitimPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminLogController : Controller
    {
        private readonly IActivityLogService _logService;

        public AdminLogController(IActivityLogService logService)
        {
            _logService = logService;
        }

        public async Task<IActionResult> Index(string? module, string? actionType, string? search)
        {
            var logs = await _logService.GetLogsAsync(module, actionType, search);

            ViewBag.SelectedModule = module ?? "";
            ViewBag.SelectedActionType = actionType ?? "";
            ViewBag.Search = search ?? "";

            return View(logs);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAjax(int id)
        {
            await _logService.DeleteAsync(id);
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> ClearAllAjax()
        {
            await _logService.ClearAllAsync();
            return Json(new { success = true });
        }
    }
}