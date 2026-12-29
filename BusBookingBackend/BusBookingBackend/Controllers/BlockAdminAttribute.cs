using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BusBookingBackend.Controllers;

public class BlockAdminAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.HttpContext.User.IsInRole("Admin"))
            context.Result = new ObjectResult(new { message = "Admins cannot book tickets." })
            { StatusCode = 403 };
    }
}